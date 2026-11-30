using System;
using System.IO;
using UnityEngine;

namespace DunyaMutfagi.Save
{
    /// <summary>SaveData'yı persistentDataPath altında JSON olarak okur/yazar (yarım kalan yazmalara karşı geçici dosya ile).</summary>
    public static class SaveSystem
    {
        const string FileName = "save.json";

        /// <summary>Testlerde gerçek kayda dokunmamak için geçici klasör (yalnızca DunyaMutfagi.Tests).</summary>
        internal static string DirectoryOverride;

        public static string FilePath => Path.Combine(DirectoryOverride ?? Application.persistentDataPath, FileName);

        public static SaveData Load()
        {
            try
            {
                if (!File.Exists(FilePath)) return null;
                return JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Kayıt okunamadı, yeni kayıt başlatılıyor: {e.Message}");
                return null;
            }
        }

        public static void Save(SaveData data)
        {
            try
            {
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(data, true));
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(tmp, FilePath);
            }
            catch (Exception e)
            {
                Debug.LogError($"Kayıt yazılamadı: {e.Message}");
            }
        }

        public static void Delete()
        {
            if (File.Exists(FilePath)) File.Delete(FilePath);
        }
    }
}
