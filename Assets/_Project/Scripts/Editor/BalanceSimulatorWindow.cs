using System.Collections.Generic;
using System.Linq;
using System.Text;
using DunyaMutfagi.Data;
using UnityEditor;
using UnityEngine;

namespace DunyaMutfagi.EditorTools
{
    /// <summary>
    /// Dunya Mutfagi › Denge Simülasyonu: World.asset'teki seviyeleri iki botla oynatıp kazanma oranlarını gösterir.
    /// Hedef eğri (Rastgele bot): ülkenin 1. yemeği ~%85, 2. ~%75, 3. ~%65.
    /// </summary>
    public class BalanceSimulatorWindow : EditorWindow
    {
        class Row
        {
            public LevelData Level;
            public string Country;
            public bool Selected = true;
            public int MovesOverride; // 0 = seviyedeki değer
            public BalanceSimulator.Result? Random, Expert;
        }

        readonly List<Row> rows = new List<Row>();
        int games = 1000;
        Vector2 scroll;
        string lastReport = "";

        [MenuItem("Dunya Mutfagi/Denge Simülasyonu")]
        static void Open() => GetWindow<BalanceSimulatorWindow>("Denge Simülasyonu");

        void OnEnable() => LoadLevels();

        void LoadLevels()
        {
            rows.Clear();
            var guid = AssetDatabase.FindAssets("t:WorldData").FirstOrDefault();
            if (guid == null) return;
            var world = AssetDatabase.LoadAssetAtPath<WorldData>(AssetDatabase.GUIDToAssetPath(guid));
            foreach (var country in world.CountriesInOrder())
                foreach (var dish in country.dishes)
                    if (dish.level != null)
                        rows.Add(new Row { Level = dish.level, Country = country.name });
        }

        void OnGUI()
        {
            EditorGUILayout.HelpBox(
                "Rastgele bot herhangi bir geçerli hamleyi, Uzman bot ipucu sisteminin en iyi hamlesini oynar; gerçek oyuncu " +
                "ikisinin arasındadır. Hedef eğri (Rastgele): ülkenin 1. yemeği ~%85, 2. ~%75, 3. ~%65. " +
                "'Hamle' sütununa değer yazarak seviyeyi değiştirmeden farklı bir hamle sayısı denenebilir. " +
                "Bin oyun, seviye başına birkaç saniye sürer.", MessageType.Info);

            using (new EditorGUILayout.HorizontalScope())
            {
                games = Mathf.Max(10, EditorGUILayout.IntField("Oyun sayısı", games));
                if (GUILayout.Button("Hepsini seç", GUILayout.Width(90))) rows.ForEach(r => r.Selected = true);
                if (GUILayout.Button("Hiçbiri", GUILayout.Width(60))) rows.ForEach(r => r.Selected = false);
                if (GUILayout.Button("Yenile", GUILayout.Width(60))) LoadLevels();
            }

            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Label("", GUILayout.Width(18));
                GUILayout.Label("Ülke / Yemek", GUILayout.Width(200));
                GUILayout.Label("Hamle", GUILayout.Width(50));
                GUILayout.Label("Hedefler", GUILayout.Width(90));
                GUILayout.Label("Rastgele", GUILayout.Width(70));
                GUILayout.Label("Uzman (kalan)", GUILayout.Width(110));
            }

            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (var r in rows)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    r.Selected = EditorGUILayout.Toggle(r.Selected, GUILayout.Width(18));
                    GUILayout.Label($"{r.Country} / {r.Level.dishName}", GUILayout.Width(200));
                    r.MovesOverride = EditorGUILayout.IntField(r.MovesOverride > 0 ? r.MovesOverride : r.Level.moves, GUILayout.Width(50));
                    if (r.MovesOverride == r.Level.moves) r.MovesOverride = 0;
                    GUILayout.Label(string.Join("/", r.Level.goals.Select(g => g.amount)), GUILayout.Width(90));
                    GUILayout.Label(r.Random.HasValue ? $"%{r.Random.Value.WinRate * 100:F0}" : "-", GUILayout.Width(70));
                    GUILayout.Label(r.Expert.HasValue ? $"%{r.Expert.Value.WinRate * 100:F0} ({r.Expert.Value.AverageMovesLeft:F1})" : "-", GUILayout.Width(110));
                }
            }
            EditorGUILayout.EndScrollView();

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Seçilenleri çalıştır", GUILayout.Height(28))) RunSelected();
                using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(lastReport)))
                    if (GUILayout.Button("Sonuçları kopyala", GUILayout.Height(28), GUILayout.Width(140)))
                        EditorGUIUtility.systemCopyBuffer = lastReport;
            }
        }

        void RunSelected()
        {
            var selected = rows.Where(r => r.Selected).ToList();
            var report = new StringBuilder("| Ülke | Yemek | Hamle | Hedefler | Rastgele | Uzman (kalan hamle) |\n|---|---|---|---|---|---|\n");
            try
            {
                for (int i = 0; i < selected.Count; i++)
                {
                    var r = selected[i];
                    if (EditorUtility.DisplayCancelableProgressBar("Denge Simülasyonu", $"{r.Country} / {r.Level.dishName}", (float)i / selected.Count))
                        break;
                    var sim = new BalanceSimulator(r.Level, r.MovesOverride > 0 ? r.MovesOverride : (int?)null);
                    r.Random = sim.Run(games, expert: false, seed: 1000);
                    r.Expert = sim.Run(Mathf.Max(10, games / 2), expert: true, seed: 5000);
                    int moves = r.MovesOverride > 0 ? r.MovesOverride : r.Level.moves;
                    report.AppendLine($"| {r.Country} | {r.Level.dishName} | {moves} | {string.Join(" / ", r.Level.goals.Select(g => g.amount))} | " +
                                      $"%{r.Random.Value.WinRate * 100:F0} | %{r.Expert.Value.WinRate * 100:F0} ({r.Expert.Value.AverageMovesLeft:F1}) |");
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
            lastReport = report.ToString();
            Debug.Log("Denge simülasyonu (" + games + " oyun):\n" + lastReport);
            Repaint();
        }
    }
}
