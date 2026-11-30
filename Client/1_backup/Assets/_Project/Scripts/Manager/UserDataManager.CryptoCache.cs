// 암호화와 접속 캐시 (StreamingAssets/*.Enctypt)
// 2026-11-30: UserDataManager를 하는 일별로 파일을 나눔 (partial). 코드 내용은 그대로 옮김
using System;
using System.Security.Cryptography;
using System.IO;
using System.Text;
using System.Runtime.InteropServices;

using UnityEngine;

namespace DataExecute
{
    public partial class UserDataManager
    {
        #region Encrypt
        public Rfc2898DeriveBytes createkey(string password)
        {
            byte[] KeyByte = Encoding.UTF8.GetBytes(password);
            byte[] saltByte = SHA512.Create().ComputeHash(KeyByte);
            Rfc2898DeriveBytes key = new Rfc2898DeriveBytes(KeyByte, saltByte, 1000);
            return key;
        }
        public Rfc2898DeriveBytes CreateVector(string vector)
        {
            byte[] vectorByte = Encoding.UTF8.GetBytes(vector);
            byte[] saltByte = SHA512.Create().ComputeHash(vectorByte);
            Rfc2898DeriveBytes key = new Rfc2898DeriveBytes(vectorByte, saltByte, 10000);
            return key;
        }
        public byte[] Encrypt(byte[] origin, string password)
        {
            RijndaelManaged aes = new RijndaelManaged();
            Rfc2898DeriveBytes key = createkey(password);
            Rfc2898DeriveBytes vector = CreateVector("rla9rb9x0oghk9dl1x9ld");

            aes.BlockSize = 128;
            aes.KeySize = 256;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;
            aes.Key = key.GetBytes(32);
            aes.IV = vector.GetBytes(16);

            ICryptoTransform encryptor = aes.CreateEncryptor(aes.Key, aes.IV);

            using (MemoryStream ms = new MemoryStream())
            {
                using (CryptoStream cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write))
                {
                    cs.Write(origin, 0, origin.Length);
                }
                return ms.ToArray();
            }
        }
        public byte[] Decrypt(byte[] origin, string password)
        {
            RijndaelManaged aes = new RijndaelManaged();
            Rfc2898DeriveBytes key = createkey(password);
            Rfc2898DeriveBytes vector = CreateVector("rla9rb9x0oghk9dl1x9ld");
            aes.BlockSize = 128;
            aes.KeySize = 256;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;
            aes.Key = key.GetBytes(32);
            aes.IV = vector.GetBytes(16);
            ICryptoTransform decryptor = aes.CreateDecryptor(aes.Key, aes.IV);

            using (MemoryStream ms = new MemoryStream())
            {
                using (CryptoStream cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Write))
                {
                    cs.Write(origin, 0, origin.Length);
                }
                return ms.ToArray();
            }
        }
        byte[] StringToByte(string value)
        {
            Byte[] buffer = Encoding.UTF8.GetBytes(value);

            return buffer;
        }
        string ByteToString(byte[] value)
        {
            string str = Encoding.Default.GetString(value);
            return str;
        }
        public void saveEncryptFile(byte[] b, string filepath,string filename)
        {
            string path = filepath + $"\\{filename}.txt";
            string encryptfile = "";
            for (int n = 0; n < b.Length; n++)
            {
                encryptfile += (char)b[n];
            }
            createFile(path, encryptfile);
            DevLog.Log("연결 캐시 생성");
            changefileexception(filepath, filename, "txt", "Enctypt");
        }
        public byte[] LoadEncryptFile(string filepath, string filename)
        {
            changefileexception(filepath, filename, "Enctypt", "txt");

            string path = filepath + $"\\{filename}.txt";
            var a = ReadFile(path);
            byte[] result = new byte[a.Length];
            for (int n = 0; n < result.Length; n++)
            {
                result[n] = (byte)a[n];
            }
            changefileexception(filepath, filename, "txt", "Enctypt");
            return result;
        }
        void changefileexception(string filepath,string filename,string currentexception,string changeexception)
        {
            string path = filepath + $"\\{filename}.{currentexception}";
            string changePath = filepath + $"\\{filename}.{changeexception}";
            File.Copy(path, changePath, true);
            File.Delete(path);
        }
        #endregion
        #region connectorCache

        public void MakeConnectionCache(string UID_,string Version)
        {
            ConnectionCache cache = new ConnectionCache()
            {
                Name = System.Net.Dns.GetHostName(),
                IP = System.Net.Dns.GetHostEntry(System.Net.Dns.GetHostName()).ToString()
                ,LaunchingVersion= Version,
                UID = UID_,
                LastestConnection= DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")

            };

            string s = ObjectTojson(cache);
            var encrypt = Encrypt(StringToByte(s), "420241");
            string filepath = Streaming_Directory;
            saveEncryptFile(encrypt, filepath, "ConnectCache");
            
        }
        public ConnectionCache loadConnectionCache()
        {
            try
            {
                string filepath = Streaming_Directory;
                var encryptbyte = LoadEncryptFile(filepath, "ConnectCache");
                var dectyptbyte = Decrypt(encryptbyte, "420241");
                string s = ByteToString(dectyptbyte);
                return JsonToObject<ConnectionCache>(s);
            }
            catch
            {
                return null;
            }
        }

        #endregion
    }
}
