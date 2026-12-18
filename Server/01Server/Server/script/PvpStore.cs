// PvP 저장소 — file 모드 / mysql(v2 테이블) 모드. 2026-11-29 Claude 작성, 11/30 적용 (docs/drafts/pvp-phase1에서 옮김).
// DB 1단계: PvP는 처음부터 v2(pvp_defense, account)에만 쓴다. 계정 원본은 아직 v1(accountinfojson).
// mysql 쪽은 기존 SqlTask의 "공유 연결 + 전역 lock" 대신 호출마다 새 연결을 연다 (MySqlConnector 풀링).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MySqlConnector;
using Newtonsoft.Json;
using ServerCore;

namespace Server.script
{
    public class PvpOpponent
    {
        public bool IsBot;
        public string Uid;
        public string Name;
        public List<PlayerData> Deck;
        public int Score;
    }

    // 점수는 따로 저장하지 않고 승패로 계산 → 공식을 바꿔도 DB는 그대로. 공격 승패와 방어 승패를 합친 값
    public static class PvpScore
    {
        public static int Of(int win, int lose) => Math.Max(0, 1000 + win * 20 - lose * 10);
        public static int Before(int win, int lose, bool lastWin) => lastWin ? Of(win - 1, lose) : Of(win, lose - 1);
    }

    public interface IPvpStore
    {
        void SaveDefense(string uid, List<PlayerData> deck);
        List<PvpOpponent> FindOpponents(string uid, int count, Random random);   // 나를 뺀 무작위. 모자라면 있는 만큼만
        (List<PlayerData> deck, int score) GetMine(string uid);
        (int win, int lose) AddResult(string uid, string opponentUid, bool win); // 공격한 쪽과 방어한 쪽 전적을 같이 갱신. 봇은 기록 없음
    }

    public static class PvpStores
    {
        static IPvpStore _store;
        public static IPvpStore Current =>
            _store ??= ServerSetting.Instance.DBSaveSetting == DBsavesetting.Mysql ? new SqlPvpStore() : new FilePvpStore();

        // 시연 때 상대가 없으면 안 되므로 서버가 기본으로 가진 봇 덱
        // p04는 아직 만들지 않은 캐릭터라 넣지 않음
        static readonly (int lv, int score, string[] ids)[] Bots =
        {
            (1, 950, new[] { "p01", "p02" }),
            (3, 1000, new[] { "p01", "p03" }),
            (5, 1100, new[] { "p01", "p02", "p03" }),
        };
        // 봇 이름: 형용사 + 명사를 서버가 켜질 때 한 번 골라 둠 (로비와 결과 화면에서 같은 봇은 같은 이름)
        static readonly string[] Adjectives = { "졸린", "용감한", "배고픈", "수상한", "느긋한", "날쌘", "까칠한", "반짝이는", "조용한", "엉뚱한", "씩씩한", "심술궂은" };
        static readonly string[] Nouns = { "고양이", "너구리", "펭귄", "다람쥐", "여우", "수달", "부엉이", "판다", "고슴도치", "햄스터", "늑대", "두더지" };
        static readonly string[] BotNames = PickNames(Bots.Length);
        static string[] PickNames(int count)
        {
            var random = new Random();
            var names = new HashSet<string>();
            while (names.Count < count)
                names.Add(Adjectives[random.Next(Adjectives.Length)] + " " + Nouns[random.Next(Nouns.Length)]);
            return names.ToArray();
        }
        public static PvpOpponent Bot(int index)
        {
            var b = Bots[index];
            var deck = new List<PlayerData>();
            foreach (string id in b.ids)
                deck.Add(new PlayerData { id = id, LV = b.lv, Grade = 1, EXP = 0, skillLV = new[] { 1 }, SpecialLV = 1, characterlock = false });
            return new PvpOpponent { IsBot = true, Uid = "bot" + index, Name = BotNames[index], Deck = deck, Score = b.score };
        }
        public static PvpOpponent RandomBot(Random random) => Bot(random.Next(Bots.Length));
    }

    // ---------------- mysql (v2 테이블) ----------------
    public class SqlPvpStore : IPvpStore
    {
        static string ConnectionString()
        {
            sqlSetting s = ServerSetting.Instance.sqlSetting;
            return new MySqlConnectionStringBuilder
            {
                Server = s.Serverip, Port = (uint)s.port, UserID = s.UserID, Password = s.password, Database = s.Database,
            }.ConnectionString;
        }
        static MySqlConnection Open()
        {
            var conn = new MySqlConnection(ConnectionString());
            conn.Open();
            return conn;
        }

        // 1단계에서는 계정 원본이 v1이라 v2 account 행이 없을 수 있음 → 이 uid만 v1에서 가져와 맞춤 (FK 충족)
        static void EnsureAccountRow(MySqlConnection conn, MySqlTransaction tx, string uid)
        {
            using var cmd = new MySqlCommand(
                "INSERT INTO account (uid, username) " +
                "SELECT UID, COALESCE(JSON_UNQUOTE(JSON_EXTRACT(accountjson,'$.username')),'') FROM accountinfojson WHERE UID=@uid " +
                "ON DUPLICATE KEY UPDATE username = VALUES(username);", conn, tx);
            cmd.Parameters.AddWithValue("@uid", uid);
            if (cmd.ExecuteNonQuery() == 0)
            {
                // 영향 0행 = v1에도 없는 uid (또는 이미 같은 값). 존재 여부를 따로 확인
                using var check = new MySqlCommand("SELECT COUNT(*) FROM account WHERE uid=@uid;", conn, tx);
                check.Parameters.AddWithValue("@uid", uid);
                if (Convert.ToInt32(check.ExecuteScalar()) == 0)
                    throw new InvalidOperationException("Unknown account: " + uid);
            }
        }

        public void SaveDefense(string uid, List<PlayerData> deck)
        {
            using var conn = Open();
            using var tx = conn.BeginTransaction();
            EnsureAccountRow(conn, tx, uid);
            using var cmd = new MySqlCommand(
                "INSERT INTO pvp_defense (uid, deck) VALUES (@uid, @deck) ON DUPLICATE KEY UPDATE deck = VALUES(deck);", conn, tx);
            cmd.Parameters.AddWithValue("@uid", uid);
            cmd.Parameters.AddWithValue("@deck", JsonConvert.SerializeObject(deck));
            cmd.ExecuteNonQuery();
            tx.Commit();
        }

        public List<PvpOpponent> FindOpponents(string uid, int count, Random random)
        {
            using var conn = Open();
            // 빈 덱('[]', 전적만 있는 행)은 제외
            using var cmd = new MySqlCommand(
                "SELECT p.uid, a.username, p.deck, p.win, p.lose FROM pvp_defense p JOIN account a ON a.uid = p.uid " +
                "WHERE p.uid <> @uid AND JSON_LENGTH(p.deck) > 0 ORDER BY RAND() LIMIT @count;", conn);
            cmd.Parameters.AddWithValue("@uid", uid);
            cmd.Parameters.AddWithValue("@count", count);
            var list = new List<PvpOpponent>();
            using var r = cmd.ExecuteReader();
            while (r.Read())
                list.Add(new PvpOpponent
                {
                    Uid = r.GetString(0),
                    Name = r.GetString(1),
                    Deck = JsonConvert.DeserializeObject<List<PlayerData>>(r.GetString(2)),
                    Score = PvpScore.Of(r.GetInt32(3), r.GetInt32(4)),
                });
            return list;
        }

        public (List<PlayerData> deck, int score) GetMine(string uid)
        {
            using var conn = Open();
            using var cmd = new MySqlCommand("SELECT deck, win, lose FROM pvp_defense WHERE uid=@uid;", conn);
            cmd.Parameters.AddWithValue("@uid", uid);
            using var r = cmd.ExecuteReader();
            if (!r.Read())
                return (new List<PlayerData>(), PvpScore.Of(0, 0));
            return (JsonConvert.DeserializeObject<List<PlayerData>>(r.GetString(0)), PvpScore.Of(r.GetInt32(1), r.GetInt32(2)));
        }

        public (int win, int lose) AddResult(string uid, string opponentUid, bool win)
        {
            using var conn = Open();
            using var tx = conn.BeginTransaction();          // 둘 다 반영되거나 둘 다 취소
            EnsureAccountRow(conn, tx, uid);
            // 서로 동시에 공격해도 교착이 안 생기게 항상 uid 순서로 갱신
            bool meFirst = string.CompareOrdinal(uid, opponentUid) < 0;
            if (!meFirst) AddDefenderResult(conn, tx, uid, opponentUid, !win);
            using (var cmd = new MySqlCommand(
                "INSERT INTO pvp_defense (uid, deck, win, lose) VALUES (@uid, '[]', @w, @l) " +
                "ON DUPLICATE KEY UPDATE win = win + @w, lose = lose + @l;", conn, tx))
            {
                cmd.Parameters.AddWithValue("@uid", uid);
                cmd.Parameters.AddWithValue("@w", win ? 1 : 0);
                cmd.Parameters.AddWithValue("@l", win ? 0 : 1);
                cmd.ExecuteNonQuery();
            }
            if (meFirst) AddDefenderResult(conn, tx, uid, opponentUid, !win);
            using var read = new MySqlCommand("SELECT win, lose FROM pvp_defense WHERE uid=@uid;", conn, tx);
            read.Parameters.AddWithValue("@uid", uid);
            using (var r = read.ExecuteReader())
            {
                r.Read();
                var result = (r.GetInt32(0), r.GetInt32(1));
                r.Close();
                tx.Commit();
                return result;
            }
        }
        // 봇은 행이 없어서 0행 갱신으로 끝남
        static void AddDefenderResult(MySqlConnection conn, MySqlTransaction tx, string uid, string opponentUid, bool defended)
        {
            using var cmd = new MySqlCommand(
                "UPDATE pvp_defense SET win = win + @w, lose = lose + @l WHERE uid=@opp AND uid <> @uid;", conn, tx);
            cmd.Parameters.AddWithValue("@opp", opponentUid);
            cmd.Parameters.AddWithValue("@uid", uid);
            cmd.Parameters.AddWithValue("@w", defended ? 1 : 0);
            cmd.Parameters.AddWithValue("@l", defended ? 0 : 1);
            cmd.ExecuteNonQuery();
        }
    }

    // ---------------- file 모드 ----------------
    public class FilePvpStore : IPvpStore
    {
        class Record { public string Name; public List<PlayerData> Deck = new List<PlayerData>(); public int Win; public int Lose; }
        static readonly object _lock = new object();
        static string Dir => Path.Combine(ServerPaths.AccountDirectory, "pvp");
        static string PathOf(string uid)
        {
            foreach (char c in uid)                      // 클라이언트가 보낸 값이 파일 경로가 되므로 글자·숫자만 허용
                if (!char.IsLetterOrDigit(c)) throw new ArgumentException("Invalid uid");
            return Path.Combine(Dir, uid + ".json");
        }

        static Record Load(string uid)
        {
            string p = PathOf(uid);
            return File.Exists(p) ? JsonConvert.DeserializeObject<Record>(File.ReadAllText(p)) : null;
        }
        static void Save(string uid, Record rec)
        {
            Directory.CreateDirectory(Dir);
            string tmp = PathOf(uid) + ".tmp";
            File.WriteAllText(tmp, JsonConvert.SerializeObject(rec));
            File.Move(tmp, PathOf(uid), true);           // 쓰다 끊겨도 기존 파일이 깨지지 않게 임시 파일 후 교체
        }
        static string NameOf(string uid) => LocalTask.LoadAccount(uid)?.username ?? uid;

        public void SaveDefense(string uid, List<PlayerData> deck)
        {
            lock (_lock)
            {
                Record rec = Load(uid) ?? new Record();
                rec.Name = NameOf(uid);
                rec.Deck = deck;
                Save(uid, rec);
            }
        }

        public List<PvpOpponent> FindOpponents(string uid, int count, Random random)
        {
            lock (_lock)
            {
                var list = new List<PvpOpponent>();
                if (!Directory.Exists(Dir))
                    return list;
                var candidates = new List<string>();
                foreach (string f in Directory.GetFiles(Dir, "*.json"))
                {
                    string other = Path.GetFileNameWithoutExtension(f);
                    if (other != uid)
                        candidates.Add(other);
                }
                // 무작위 순서로 보면서 덱이 비어 있지 않은 상대를 count명까지
                while (candidates.Count > 0 && list.Count < count)
                {
                    int i = random.Next(candidates.Count);
                    string other = candidates[i];
                    candidates.RemoveAt(i);
                    Record rec = Load(other);
                    if (rec?.Deck != null && rec.Deck.Count > 0)
                        list.Add(new PvpOpponent { Uid = other, Name = rec.Name, Deck = rec.Deck, Score = PvpScore.Of(rec.Win, rec.Lose) });
                }
                return list;
            }
        }

        public (List<PlayerData> deck, int score) GetMine(string uid)
        {
            lock (_lock)
            {
                Record rec = Load(uid) ?? new Record();
                return (rec.Deck, PvpScore.Of(rec.Win, rec.Lose));
            }
        }

        public (int win, int lose) AddResult(string uid, string opponentUid, bool win)
        {
            lock (_lock)
            {
                Record rec = Load(uid) ?? new Record { Name = NameOf(uid) };
                Record opp = opponentUid != uid ? Load(opponentUid) : null;      // 봇은 파일이 없어서 null
                if (win) rec.Win++; else rec.Lose++;
                Save(uid, rec);
                if (opp != null)
                {
                    if (win) opp.Lose++; else opp.Win++;
                    Save(opponentUid, opp);
                }
                return (rec.Win, rec.Lose);
            }
        }
    }
}
