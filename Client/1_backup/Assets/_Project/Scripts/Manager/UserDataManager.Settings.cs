// 설정 파일 (ini, Win32 WritePrivateProfileString)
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
        #region ini
        [DllImport("kernel32", CharSet = CharSet.Unicode)]
        static extern long WritePrivateProfileString(
        string Section, string Key, string Value, string FilePath);
        [DllImport("kernel32", CharSet = CharSet.Unicode)]
        static extern int GetPrivateProfileString(
     string Section, string Key, string Default, StringBuilder RetVal, int Size, string FilePath);
      
        #region setting
        public void CreateSetting(SettingData s)
        {

            WritePrivateProfileString("Sound", "BackGround", s.BGMVolume.ToString(), Streaming_Directory + "\\config.ini") ;
            WritePrivateProfileString("Sound", "SoundEffect", s.SEVolume.ToString(), Streaming_Directory + "\\config.ini");
        }
        public SettingData loadSetting()
        {
            string filepath = Streaming_Directory + "\\config.ini";
            if (File.Exists(filepath))
            {
                SettingData data = new SettingData();
                var value =new StringBuilder(255);
                GetPrivateProfileString("Sound", "BackGround", "100", value, 255, filepath);
                data.BGMVolume = int.Parse(value.ToString());
                GetPrivateProfileString("Sound", "SoundEffect", "100", value, 255, filepath);
                data.SEVolume = int.Parse(value.ToString());
                return data;
            }
            else
            {
                SettingData s = new SettingData() { BGMVolume = 100, SEVolume = 100 };
                CreateSetting(s);
                return s;
            }
               
        }
        public void ReWriteSetting(string section,string key,string value)
        {
            string filepath = Streaming_Directory + "\\config.ini";
            WritePrivateProfileString(section, key, value, filepath);
        }
        #endregion
        #endregion
    }
}
