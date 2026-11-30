using System.Collections;
using System.Collections.Generic;
using DunyaMutfagi.Data;
using DunyaMutfagi.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace DunyaMutfagi.Menu
{
    /// <summary>
    /// Ana menü akışı (GDD 3): Küre → (KEŞFET / kıtaya dokun) → pasaport tarzı ülke listesi →
    /// yemek listesi (kilitli/açık) → Bilgi Kartı → OYNA.
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        [SerializeField] GlobeController globe;
        [SerializeField] MenuListItemUI listItemTemplate;

        [Header("Ana ekran")]
        [SerializeField] GameObject homePanel;
        [SerializeField] Text hintText;
        [SerializeField] Button exploreButton;
        [SerializeField] string defaultHint = "Kıtayı Döndür ve Seç!";

        [Header("Ülkeler (pasaport)")]
        [SerializeField] GameObject countryPanel;
        [SerializeField] Text countryTitle;
        [SerializeField] Transform countryList;
        [SerializeField] GameObject countryEmpty;
        [SerializeField] Button countryBack;

        [Header("Yemekler")]
        [SerializeField] GameObject dishPanel;
        [SerializeField] Text dishTitle;
        [SerializeField] Transform dishList;
        [SerializeField] Button dishBack;

        [Header("Bilgi Kartı")]
        [SerializeField] GameObject infoPanel;
        [SerializeField] Text infoTitle;
        [SerializeField] Text infoCountry;
        [SerializeField] Text infoHistory;
        [SerializeField] Text infoIngredients;
        [SerializeField] Button playButton;
        [SerializeField] Button infoBack;

        /// <summary>Türkçe büyük harf (i → İ, ı → I); cihazın kültür ayarından bağımsız.</summary>
        static string ToUpperTr(string s) => s.Replace('i', 'İ').ToUpperInvariant();

        readonly List<GameObject> spawnedItems = new List<GameObject>();
        int continentIndex = -1, countryIndex = -1;
        LevelData selectedLevel;

        WorldData World => globe.World;

        void Awake()
        {
            listItemTemplate.gameObject.SetActive(false);
            exploreButton.onClick.AddListener(OnExplore);
            countryBack.onClick.AddListener(ShowHome);
            dishBack.onClick.AddListener(() => OpenContinent(continentIndex));
            infoBack.onClick.AddListener(() => OpenCountry(countryIndex));
            playButton.onClick.AddListener(() => { if (selectedLevel != null) GameFlow.LoadGame(selectedLevel); });
        }

        void OnEnable()
        {
            globe.FocusedChanged += OnFocusedChanged;
            globe.ContinentTapped += OnContinentTapped;
        }

        void OnDisable()
        {
            globe.FocusedChanged -= OnFocusedChanged;
            globe.ContinentTapped -= OnContinentTapped;
        }

        void Start()
        {
            homePanel.SetActive(true);
            countryPanel.SetActive(false);
            dishPanel.SetActive(false);
            infoPanel.SetActive(false);
            OnFocusedChanged(globe.Focused);
        }

        void OnFocusedChanged(ContinentView focused)
        {
            hintText.text = focused != null ? $"{World.continents[focused.ContinentIndex].name} — Keşfet!" : defaultHint;
            exploreButton.interactable = focused != null;
        }

        void OnExplore()
        {
            if (globe.Focused != null) OpenContinent(globe.Focused.ContinentIndex);
        }

        void OnContinentTapped(ContinentView continent)
        {
            globe.FocusOn(continent);
            OpenContinent(continent.ContinentIndex);
        }

        void ShowHome()
        {
            ShowOnly(homePanel);
            globe.SetPulledBack(false);
        }

        void OpenContinent(int index)
        {
            continentIndex = index;
            var continent = World.continents[index];
            globe.SetPulledBack(true);
            ShowOnly(countryPanel);
            countryTitle.text = ToUpperTr(continent.name);

            ClearItems();
            countryEmpty.SetActive(continent.countries.Count == 0);
            for (int i = 0; i < continent.countries.Count; i++)
            {
                var country = continent.countries[i];
                int open = country.dishes.FindAll(d => d.level != null).Count;
                int ci = i;
                AddItem(countryList, country.name, $"{open}/{country.dishes.Count} tarif açık", country.flagColor, false, () => OpenCountry(ci));
            }
        }

        void OpenCountry(int index)
        {
            countryIndex = index;
            var country = World.continents[continentIndex].countries[index];
            ShowOnly(dishPanel);
            dishTitle.text = ToUpperTr(country.name);

            ClearItems();
            foreach (var dish in country.dishes)
            {
                bool locked = dish.level == null;
                var d = dish;
                AddItem(dishList, dish.name, locked ? "Yakında" : "Oyna", country.flagColor, locked, () => OpenInfo(d, country));
            }
        }

        void OpenInfo(WorldData.Dish dish, WorldData.Country country)
        {
            selectedLevel = dish.level;
            ShowOnly(infoPanel);
            infoTitle.text = dish.name;
            infoCountry.text = country.name;
            infoHistory.text = selectedLevel.history;
            infoIngredients.text = "Malzemeler: " + string.Join(", ", selectedLevel.keyIngredients);
        }

        void AddItem(Transform parent, string title, string subtitle, Color color, bool locked, System.Action onClick)
        {
            var item = Instantiate(listItemTemplate, parent);
            item.gameObject.SetActive(true);
            item.Setup(title, subtitle, color, locked, onClick);
            spawnedItems.Add(item.gameObject);
        }

        void ClearItems()
        {
            foreach (var go in spawnedItems) Destroy(go);
            spawnedItems.Clear();
        }

        void ShowOnly(GameObject panel)
        {
            foreach (var p in new[] { homePanel, countryPanel, dishPanel, infoPanel })
                p.SetActive(p == panel);
            if (panel != homePanel) StartCoroutine(PopIn(panel.transform));
        }

        static IEnumerator PopIn(Transform t)
        {
            const float duration = 0.2f;
            for (float time = 0; time < duration; time += Time.deltaTime)
            {
                float k = time / duration;
                t.localScale = Vector3.one * (0.85f + 0.15f * k + 0.06f * Mathf.Sin(k * Mathf.PI));
                yield return null;
            }
            t.localScale = Vector3.one;
        }
    }
}
