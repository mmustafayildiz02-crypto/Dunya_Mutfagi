using DunyaMutfagi.Economy;
using DunyaMutfagi.Save;
using UnityEditor;
using UnityEngine;

namespace DunyaMutfagi.EditorTools
{
    /// <summary>Geliştirme kolaylığı: kayıt dosyasını silme / açma.</summary>
    public static class SaveMenu
    {
        [MenuItem("Dunya Mutfagi/Kaydı Sil")]
        static void DeleteSave()
        {
            if (!EditorUtility.DisplayDialog("Kaydı Sil", "Altın, can ve tamamlanan tarifler sıfırlanacak. Emin misin?", "Sil", "Vazgeç"))
                return;
            PlayerProgress.ResetAll();
            Debug.Log($"Kayıt silindi: {SaveSystem.FilePath}");
        }

        [MenuItem("Dunya Mutfagi/Kayıt Klasörünü Aç")]
        static void OpenSaveFolder() => EditorUtility.RevealInFinder(SaveSystem.FilePath);
    }
}
