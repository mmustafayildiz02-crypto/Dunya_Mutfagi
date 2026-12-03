using System.Collections.Generic;
using System.Linq;
using System.Text;
using DunyaMutfagi.Data;
using UnityEditor;
using UnityEngine;

namespace DunyaMutfagi.EditorTools
{
    /// <summary>
    /// Dunya Mutfagi › Denge Simülasyonu: World.asset'teki seviyeleri iki botla oynatıp sonuçları
    /// <see cref="DifficultyCurve"/> hedefleriyle karşılaştırır. "Hamle öner" hedefe uyan hamle sayısını bulur,
    /// "Önerileri uygula" onu seviye dosyasına yazar.
    /// </summary>
    public class BalanceSimulatorWindow : EditorWindow
    {
        class Row
        {
            public LevelData Level;
            public string Country;
            public DifficultyCurve.Target Target;
            public bool Selected = true;
            public int MovesOverride; // 0 = seviyedeki değer
            public BalanceSimulator.Result? Random, Expert;
            public int Moves => MovesOverride > 0 ? MovesOverride : Level.moves;
        }

        const int MinMoves = 5, MaxMoves = 60;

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
            int countryIndex = 0;
            foreach (var country in world.CountriesInOrder())
            {
                int dishIndex = 0;
                foreach (var dish in country.dishes)
                {
                    if (dish.level == null) continue;
                    rows.Add(new Row
                    {
                        Level = dish.level,
                        Country = country.name,
                        Target = DifficultyCurve.For(countryIndex, dishIndex),
                    });
                    dishIndex++;
                }
                countryIndex++;
            }
        }

        void OnGUI()
        {
            EditorGUILayout.HelpBox(
                "Rastgele bot herhangi bir geçerli hamleyi, Uzman bot ipucu sisteminin en iyi hamlesini oynar; gerçek oyuncu " +
                "ikisinin arasındadır. Hedef testere dişidir (DifficultyCurve): ülkenin 3. yemeği zor, yeni ülkenin 1. yemeği " +
                "biraz kolay. Hedef sütunu: Rastgele oran / Uzman kalan hamle. Uzman %" + (DifficultyCurve.ExpertMinWinRate * 100) +
                "'ten az kazanırsa ya da oran hedeften ±" + (DifficultyCurve.RandomTolerance * 100) + " puan saparsa renkli gösterilir.\n" +
                "'Hamle öner' Rastgele oranı hedefe getiren hamleyi bulur; Uzman kalan hamle hedefi tutmuyorsa malzeme " +
                "hedeflerini elle değiştirin. 'Önerileri uygula' seviye dosyalarına yazar.", MessageType.Info);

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
                GUILayout.Label("Hedef", GUILayout.Width(70));
                GUILayout.Label("Rastgele", GUILayout.Width(70));
                GUILayout.Label("Uzman (kalan)", GUILayout.Width(110));
            }

            var warn = new GUIStyle(EditorStyles.label) { normal = { textColor = new Color(1f, 0.45f, 0.3f) } };
            var plain = EditorStyles.label;

            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (var r in rows)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    r.Selected = EditorGUILayout.Toggle(r.Selected, GUILayout.Width(18));
                    GUILayout.Label($"{r.Country} / {r.Level.dishName}", GUILayout.Width(200));
                    r.MovesOverride = EditorGUILayout.IntField(r.Moves, GUILayout.Width(50));
                    if (r.MovesOverride == r.Level.moves) r.MovesOverride = 0;
                    GUILayout.Label(string.Join("/", r.Level.goals.Select(g => g.amount)), GUILayout.Width(90));
                    GUILayout.Label($"%{r.Target.RandomWinRate * 100:F0} / {r.Target.ExpertMovesLeft}", GUILayout.Width(70));
                    GUILayout.Label(r.Random.HasValue ? $"%{r.Random.Value.WinRate * 100:F0}" : "-",
                        r.Random.HasValue && !RandomOnTarget(r) ? warn : plain, GUILayout.Width(70));
                    GUILayout.Label(r.Expert.HasValue ? $"%{r.Expert.Value.WinRate * 100:F0} ({r.Expert.Value.AverageMovesLeft:F1})" : "-",
                        r.Expert.HasValue && !ExpertOnTarget(r) ? warn : plain, GUILayout.Width(110));
                }
            }
            EditorGUILayout.EndScrollView();

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Seçilenleri çalıştır", GUILayout.Height(28))) RunSelected(suggest: false);
                if (GUILayout.Button("Hamle öner", GUILayout.Height(28), GUILayout.Width(110))) RunSelected(suggest: true);
                using (new EditorGUI.DisabledScope(!rows.Any(r => r.Selected && r.MovesOverride > 0)))
                    if (GUILayout.Button("Önerileri uygula", GUILayout.Height(28), GUILayout.Width(130))) ApplySuggestions();
                using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(lastReport)))
                    if (GUILayout.Button("Sonuçları kopyala", GUILayout.Height(28), GUILayout.Width(140)))
                        EditorGUIUtility.systemCopyBuffer = lastReport;
            }
        }

        static bool RandomOnTarget(Row r) =>
            Mathf.Abs(r.Random.Value.WinRate - r.Target.RandomWinRate) <= DifficultyCurve.RandomTolerance + 0.0001f;

        static bool ExpertOnTarget(Row r) =>
            r.Expert.Value.WinRate >= DifficultyCurve.ExpertMinWinRate &&
            Mathf.Abs(r.Expert.Value.AverageMovesLeft - r.Target.ExpertMovesLeft) < 1.5f;

        /// <summary>Rastgele botun oranı hedefe ulaşan en küçük hamle sayısı (ikili arama; oran hamleyle artar).</summary>
        int SuggestMoves(Row r)
        {
            int searchGames = Mathf.Max(100, games / 4);
            float Rate(int m) => new BalanceSimulator(r.Level, m).Run(searchGames, expert: false, seed: 1000).WinRate;

            int lo = MinMoves, hi = MaxMoves;
            if (Rate(hi) < r.Target.RandomWinRate) return hi;
            while (lo < hi)
            {
                int mid = (lo + hi) / 2;
                if (Rate(mid) >= r.Target.RandomWinRate) hi = mid;
                else lo = mid + 1;
            }
            // Bir eksiği hedefe daha yakınsa onu al.
            if (lo > MinMoves &&
                Mathf.Abs(Rate(lo - 1) - r.Target.RandomWinRate) < Mathf.Abs(Rate(lo) - r.Target.RandomWinRate))
                lo--;
            return lo;
        }

        void RunSelected(bool suggest)
        {
            var selected = rows.Where(r => r.Selected).ToList();
            var report = new StringBuilder("| Ülke | Yemek | Hamle | Hedefler | Hedef | Rastgele | Uzman (kalan hamle) |\n|---|---|---|---|---|---|---|\n");
            try
            {
                for (int i = 0; i < selected.Count; i++)
                {
                    var r = selected[i];
                    if (EditorUtility.DisplayCancelableProgressBar("Denge Simülasyonu", $"{r.Country} / {r.Level.dishName}", (float)i / selected.Count))
                        break;
                    if (suggest)
                    {
                        int m = SuggestMoves(r);
                        r.MovesOverride = m == r.Level.moves ? 0 : m;
                    }
                    var sim = new BalanceSimulator(r.Level, r.Moves);
                    r.Random = sim.Run(games, expert: false, seed: 1000);
                    r.Expert = sim.Run(Mathf.Max(10, games / 2), expert: true, seed: 5000);
                    report.AppendLine($"| {r.Country} | {r.Level.dishName} | {r.Moves} | {string.Join(" / ", r.Level.goals.Select(g => g.amount))} | " +
                                      $"%{r.Target.RandomWinRate * 100:F0} / {r.Target.ExpertMovesLeft} | " +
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

        void ApplySuggestions()
        {
            var changed = rows.Where(r => r.Selected && r.MovesOverride > 0).ToList();
            var list = string.Join("\n", changed.Select(r => $"{r.Level.dishName}: {r.Level.moves} → {r.MovesOverride}"));
            if (!EditorUtility.DisplayDialog("Önerileri uygula", "Şu seviyelerin hamle sayısı değişecek:\n\n" + list, "Uygula", "Vazgeç"))
                return;
            foreach (var r in changed)
            {
                Undo.RecordObject(r.Level, "Hamle önerisini uygula");
                r.Level.moves = r.MovesOverride;
                r.MovesOverride = 0;
                EditorUtility.SetDirty(r.Level);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
