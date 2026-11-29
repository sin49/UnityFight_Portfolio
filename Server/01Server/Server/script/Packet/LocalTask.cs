// file 저장 모드: 계정 JSON 파일 읽기·쓰기 (PacketHandler.cs에서 분리)
// 2026-11-29: 기능별로 파일을 나눔. 코드 내용은 그대로 옮김
using System;
using System.Collections.Generic;

using ServerCore;
using Newtonsoft.Json;

using System.IO;

using MySqlConnector;
using System.Data;

using Server.script;

public class LocalTask
{
    static int sliceSpcialChacharacter(char c)
    {
        if ((c > 47 && c < 58) || (c > 64 && c < 91) || c > 96)
            return c;
        else
            return 0;
    }
    static string setuid()
    {
        string uid = "";
        Random r = new Random();
        int random1 = r.Next(10, 13);
        for (int i = 0; i < random1; i++)
        {
            int random2 = 48;
            while (true)
            {
                random2 = r.Next(48, 123);
                if (sliceSpcialChacharacter((char)random2) != 0)
                    break;
            }
            uid += (char)random2;
        }
        return uid;
    }
    public static string createuid()
    {
        // Existing UID input expects 12 characters. Preserve old accounts as-is.
        string uid;
        do { uid = Guid.NewGuid().ToString("N").Substring(0, 12); }
        while (File.Exists(Path.Combine(getDBDirectory, uid + ".json")));
        return uid;
    }
    #region account
    static string getDBDirectory
    {
        get { return ServerPaths.AccountDirectory; }
    }
    public static void saveaccount(UserAccountData account)
    {
        string FilePath = getDBDirectory + $"\\{account._uid}.json";

        string json = JsonConvert.SerializeObject(account, Formatting.Indented);

        System.IO.File.WriteAllText(FilePath, json);
        Console.WriteLine($"{FilePath}의 경로로 {account._uid}.json 저장");
    }
    public static UserAccountData LoadAccount(string UID)
    {
        try
        {
            UserAccountData data;

            string FilePath = getDBDirectory + $"\\{UID}.json";
            if (!File.Exists(FilePath))
            {
                Console.WriteLine($"계정을 찿을 수 없음");
                return null;
            }
            using (StreamReader r = new StreamReader(FilePath))
            {
                string json = r.ReadToEnd();
                data = JsonConvert.DeserializeObject<UserAccountData>(json);
            }

            return data;

        }
        catch
        {
            Console.WriteLine($"계정 불려오기 실패");
            return null;
        }
    }
    public static UserAccountData LoadAccountTemplet()
    {
        string FilePath = getDBDirectory + "\\DataTemplet\\AccountTemplet.json";
        UserAccountData data;
        using (StreamReader r = new StreamReader(FilePath))
        {
            string json = r.ReadToEnd();
            data = JsonConvert.DeserializeObject<UserAccountData>(json);
        }

        return data;
    }
    #endregion

}