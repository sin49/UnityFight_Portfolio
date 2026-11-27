// Read-only verification of the account saved by actual Unity Play; no schema/data changes.
using System;
using System.Linq;
using MySqlConnector;
using Newtonsoft.Json.Linq;
using Server.script;

class ReadSavedAccount
{
    static void Main(string[] args)
    {
        using var connection = ServerSetting.Instance.sqlSetting.conn;
        connection.Open();
        using var command = new MySqlCommand("SELECT accountjson FROM accountinfojson WHERE uid=@uid;", connection);
        command.Parameters.AddWithValue("@uid", args[0]);
        var raw = command.ExecuteScalar() as string;
        if (raw == null) throw new Exception("Test account missing");
        var row = JObject.Parse(raw);
        if ((string)row["username"] != "uitest20") throw new Exception("Unexpected test account name");
        var p01 = row["Characterlist"].First(x => (string)x["id"] == "p01");
        var stage = row["Stagelist"].First(x => (string)x["ID"] == "Main0-0");
        if ((int)p01["EXP"] != 100 || !stage["stagemission"].All(x => (bool)x["Clear"]))
            throw new Exception("Stage clear progress was not persisted");
        Console.WriteLine("PASS direct MariaDB SELECT: Unity battle save persisted");
        Console.WriteLine(new JObject {
            ["uid"] = row["_uid"], ["username"] = row["username"],
            ["account_exp"] = row["_Exp"], ["stamina"] = row["_Stamina"],
            ["characters"] = row["Characterlist"], ["stages"] = row["Stagelist"],
            ["items"] = row["Itemlist"]
        }.ToString());
    }
}
