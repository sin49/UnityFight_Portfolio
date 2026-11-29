-- 기존(v1) 테이블 → v2 테이블로 복사. v1은 읽기만 하고 바꾸지 않는다.
-- 전환 기간 동안 여러 번 다시 실행해도 같은 결과: 계정은 갱신(upsert), v1에서 파생되는 하위 테이블은 다시 채움.
-- pvp_defense처럼 v2에만 있는 데이터는 건드리지 않음.
-- (서버가 v2에 직접 쓰기 시작하면(README 2단계) 더 이상 실행하지 않는다)
-- 2026-11-29, Claude 작성.

USE `01database`;
START TRANSACTION;

-- v1에서 사라진 계정만 지움 (CASCADE로 그 계정의 하위 행도 정리)
-- 계정 행 자체는 지우지 않고 갱신 → v2에만 있는 데이터(pvp_defense 등)는 보존됨
DELETE FROM `account` WHERE uid NOT IN (SELECT UID FROM `accountinfojson`);
-- v1에서 그대로 파생되는 하위 테이블은 비우고 다시 채움
DELETE FROM `account_character`;
DELETE FROM `account_item`;
DELETE FROM `account_stage`;
DELETE FROM `account_daily_shop`;
DELETE FROM `shop_item`;

INSERT INTO `account` (uid, username, account_lv, exp, max_exp, stamina, max_stamina, stamina_timer,
                       star_character, max_stage_clear, tutorial_clear1, tutorial_clear2, last_connect)
SELECT a.UID,
       COALESCE(JSON_UNQUOTE(JSON_EXTRACT(a.accountjson, '$.username')), ''),
       COALESCE(JSON_EXTRACT(a.accountjson, '$._accountlv'), 1),
       COALESCE(JSON_EXTRACT(a.accountjson, '$._Exp'), 0),
       COALESCE(JSON_EXTRACT(a.accountjson, '$._Max_Exp'), 100),
       COALESCE(JSON_EXTRACT(a.accountjson, '$._Stamina'), 0),
       COALESCE(JSON_EXTRACT(a.accountjson, '$._MaxStamina'), 30),
       COALESCE(JSON_EXTRACT(a.accountjson, '$._StaminaTimer'), 0),
       NULLIF(JSON_UNQUOTE(JSON_EXTRACT(a.accountjson, '$.StarChracter')), ''),
       NULLIF(JSON_UNQUOTE(JSON_EXTRACT(a.accountjson, '$.MaxStageClearData')), ''),
       JSON_EXTRACT(a.accountjson, '$.TutorialClear1') = TRUE,
       JSON_EXTRACT(a.accountjson, '$.TutorialClear2') = TRUE,
       STR_TO_DATE(JSON_UNQUOTE(JSON_EXTRACT(a.accountjson, '$.LastestConnect')), '%Y%m%d%H%i%s')
FROM `accountinfojson` a
ON DUPLICATE KEY UPDATE
  username = VALUES(username), account_lv = VALUES(account_lv), exp = VALUES(exp), max_exp = VALUES(max_exp),
  stamina = VALUES(stamina), max_stamina = VALUES(max_stamina), stamina_timer = VALUES(stamina_timer),
  star_character = VALUES(star_character), max_stage_clear = VALUES(max_stage_clear),
  tutorial_clear1 = VALUES(tutorial_clear1), tutorial_clear2 = VALUES(tutorial_clear2), last_connect = VALUES(last_connect);

INSERT INTO `account_character` (uid, character_id, lv, exp, grade, special_lv, skill_lv, locked)
SELECT a.UID, c.id, c.lv, c.exp, c.grade, c.special_lv,
       COALESCE(JSON_EXTRACT(a.accountjson, CONCAT('$.Characterlist[', c.n - 1, '].skillLV')), '[1]'),
       c.locked = 'true'
FROM `accountinfojson` a,
     JSON_TABLE(a.accountjson, '$.Characterlist[*]' COLUMNS (
         id         VARCHAR(16) PATH '$.id',
         lv         INT         PATH '$.LV'        DEFAULT '1' ON EMPTY,
         exp        INT         PATH '$.EXP'       DEFAULT '0' ON EMPTY,
         grade      TINYINT     PATH '$.Grade'     DEFAULT '1' ON EMPTY,
         special_lv INT         PATH '$.SpecialLV' DEFAULT '1' ON EMPTY,
         n          FOR ORDINALITY,   -- 배열 값(skillLV)은 JSON_TABLE이 꺼내지 못해 위치로 다시 추출
         locked     VARCHAR(5)  PATH '$.characterlock'
     )) c
WHERE c.id IS NOT NULL;

INSERT INTO `account_item` (uid, item_id, amount)
SELECT a.UID, i.item_id, SUM(GREATEST(i.amount, 0))   -- 같은 아이템이 여러 칸이면 합침
FROM `accountinfojson` a,
     JSON_TABLE(a.accountjson, '$.Itemlist[*]' COLUMNS (
         item_id VARCHAR(16) PATH '$.Itemid',
         amount  BIGINT      PATH '$.Amount' DEFAULT '0' ON EMPTY
     )) i
WHERE i.item_id IS NOT NULL
GROUP BY a.UID, i.item_id;

-- 스테이지 1행 × 미션 N행으로 펼친 뒤(NESTED PATH) 스테이지별로 모아 비트로 합침
-- (상관 서브쿼리 안에서 JSON_TABLE을 쓰면 MariaDB가 첫 행 값을 재사용해 잘못된 결과가 나왔음)
INSERT INTO `account_stage` (uid, stage_id, unlocked, mission_mask)
SELECT a.UID, s.stage_id, MAX(s.stagelock = 'false'),
       COALESCE(SUM(IF(s.clear = 'true', 1 << s.mission, 0)), 0)
FROM `accountinfojson` a,
     JSON_TABLE(a.accountjson, '$.Stagelist[*]' COLUMNS (
         stage_id  VARCHAR(32) PATH '$.ID',
         stagelock VARCHAR(5)  PATH '$.stagelock',
         NESTED PATH '$.stagemission[*]' COLUMNS (
             clear   VARCHAR(5) PATH '$.Clear',
             mission INT        PATH '$.mission'
         )
     )) s
WHERE s.stage_id IS NOT NULL
GROUP BY a.UID, s.stage_id;

INSERT INTO `shop_item` (item_id, amount, cost_item_id, price, weight)
SELECT itemid, Amount, needitemID, price, weight FROM `dailyshopdb` ORDER BY PrimaryID;

-- 기존 개인 상점은 초기화된 적이 없어 날짜를 알 수 없음 → 아주 옛날 날짜로 넣어 다음 접속 때 새로 뽑히게 함
INSERT INTO `account_daily_shop` (uid, shop_date, reroll_count, items)
SELECT d.UID, DATE '2000-01-01',
       COALESCE(JSON_EXTRACT(d.ShopListjson, '$.rerollCount'), 0),
       COALESCE(JSON_EXTRACT(d.ShopListjson, '$.shoplist'), '[]')
FROM `accountdailyshopdb` d
JOIN `account` a ON a.uid = d.UID;    -- 계정 없는 상점 행(테스트 잔재)은 옮기지 않음

COMMIT;
