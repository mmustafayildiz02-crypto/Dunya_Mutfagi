using TMPro;
using System.Collections;
using System.Collections.Generic;
using DunyaMutfagi.Data;
using DunyaMutfagi.Economy;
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
        [Tooltip("Ülke bitince sıradaki ülkeye uçuş (boş bırakılırsa uçmadan doğrudan açılır).")]
        [SerializeField] PlaneFlight planeFlight;
        [SerializeField] string nextStopHint = "Sıradaki durak: {0}!";

        [Header("Ana ekran")]
        [SerializeField] GameObject homePanel;
        [SerializeField] TMP_Text hintText;
        [SerializeField] Button exploreButton;
        [SerializeField] string defaultHint = "Kıtayı Döndür ve Seç!";

        [Header("Ülkeler (pasaport)")]
        [SerializeField] GameObject countryPanel;
        [SerializeField] TMP_Text countryTitle;
        [SerializeField] Transform countryList;
        [SerializeField] GameObject countryEmpty;
        [SerializeField] Button countryBack;

        [Header("Yemekler")]
        [SerializeField] GameObject dishPanel;
        [SerializeField] TMP_Text dishTitle;
        [SerializeField] Transform dishList;
        [SerializeField] Button dishBack;

        [Header("Bilgi Kartı")]
        [SerializeField] GameObject infoPanel;
        [SerializeField] TMP_Text infoTitle;
        [SerializeField] TMP_Text infoCountry;
        [SerializeField] TMP_Text infoHistory;
        [SerializeField] TMP_Text infoIngredients;
        [SerializeField] Button playButton;
        [SerializeField] Button infoBack;
        [SerializeField] BoosterPickerUI boosterPicker;
        [SerializeField] TMP_Text playWarning;

        [Header("Mağaza ve sekmeler")]
        [SerializeField] ShopPanelUI shop;
        [SerializeField] Button shopTab;
        [SerializeField] Button globeTab;

        /// <summary>Türkçe büyük harf (i → İ, ı → I); cihazın kültür ayarından bağımsız.</summary>
        static string ToUpperTr(string s) => s.Replace('i', 'İ').ToUpperInvariant();

        readonly List<GameObject> spawnedItems = new List<GameObject>();
        int continentIndex = -1, countryIndex = -1;
        LevelData selectedLevel;
        bool journeyRunning;

        WorldData World => globe.World;

        void Awake()
        {
            listItemTemplate.gameObject.SetActive(false);
            exploreButton.onClick.AddListener(OnExplore);
            countryBack.onClick.AddListener(ShowHome);
            dishBack.onClick.AddListener(() => OpenContinent(continentIndex));
            infoBack.onClick.AddListener(() => OpenCountry(countryIndex));
            playButton.onClick.AddListener(OnPlay);
            shopTab.onClick.AddListener(shop.Open);
            globeTab.onClick.AddListener(shop.Close);
        }

        void OnPlay()
        {
            if (selectedLevel == null) return;
            if (PlayerProgress.Hearts <= 0)
            {
                playWarning.text = "Canın kalmadı! Mağazadan doldurabilir ya da bekleyebilirsin.";
                shop.Open();
                return;
            }
            if (!boosterPicker.TryPurchase())
            {
                playWarning.text = "Seçtiğin güçlendiriciler için altının yetmiyor.";
                return;
            }
            GameFlow.LoadGame(selectedLevel, boosterPicker.Selected);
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
            if (GameFlow.ConsumeContinueRequest()) StartCoroutine(ContinueJourney());
        }

        /// <summary>
        /// Sonuç panelindeki "Devam" ile gelindi: son ülkede bitmemiş tarif varsa listesi açılır;
        /// ülke bittiyse sıradaki ülkeye uçulur ve onun listesi açılır (bkz. JourneyPlanner).
        /// </summary>
        IEnumerator ContinueJourney()
        {
            var plan = JourneyPlanner.Decide(World, GameFlow.SelectedLevel, PlayerProgress.IsCompleted);
            if (plan.kind == JourneyPlanner.Kind.Home) yield break;

            if (plan.kind == JourneyPlanner.Kind.FlyToCountry && planeFlight != null)
            {
                journeyRunning = true;
                globe.Scripted = true;
                hintText.text = string.Format(nextStopHint, plan.to.Get(World).name);
                exploreButton.interactable = false;
                yield return planeFlight.Fly(plan.from.Get(World), plan.to.Get(World));
                yield return new WaitForSeconds(0.25f);
                globe.Scripted = false;
                journeyRunning = false;
            }

            OpenCountryOnGlobe(plan.to);
        }

        void OpenCountryOnGlobe(CountryRef where)
        {
            continentIndex = where.continent;
            globe.FocusOnDirection(WorldData.LatLonToDirection(where.Get(World).latLon));
            globe.SetPulledBack(true);
            OpenCountry(where.country);
        }

        void OnFocusedChanged(ContinentView focused)
        {
            if (journeyRunning) return;
            hintText.text = focused != null ? $"{World.continents[focused.ContinentIndex].name} — Keşfet!" : defaultHint;
            exploreButton.interactable = focused != null;
        }

        void OnExplore()
        {
            if (globe.Focused != null) OpenContinent(globe.Focused.ContinentIndex);
        }

        void OnContinentTapped(ContinentView continent)
        {
            if (journeyRunning) return;
            globe.FocusOn(continent);
            OpenContinent(continent.ContinentIndex);
        }

        void ShowHome()
        {
            ShowOnly(homePanel);
            globe.SetPulledBack(false);
            if (planeFlight != null) planeFlight.HideRoute();
            OnFocusedChanged(globe.Focused);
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
                int done = country.dishes.FindAll(d => PlayerProgress.IsCompleted(d.level)).Count;
                int ci = i;
                bool locked = !PlayerProgress.IsCountryUnlocked(World, country);
                string status = locked
                    ? $"Önce {World.PreviousCountry(country)?.name} mutfağını tamamla"
                    : $"{done}/{country.dishes.Count} tarif tamamlandı";
                AddItem(countryList, country.name, status, country.flagColor, locked, () => OpenCountry(ci));
            }
        }

        void OpenCountry(int index)
        {
            countryIndex = index;
            var country = World.continents[continentIndex].countries[index];
            ShowOnly(dishPanel);
            dishTitle.text = ToUpperTr(country.name);

            ClearItems();
            for (int i = 0; i < country.dishes.Count; i++)
            {
                var d = country.dishes[i];
                string status;
                bool locked;
                if (d.level == null) { status = "Yakında"; locked = true; }
                else if (!PlayerProgress.IsDishUnlocked(country, i)) { status = "Önceki tarifi tamamla"; locked = true; }
                else { status = PlayerProgress.IsCompleted(d.level) ? "Tamamlandı ✓  Tekrar oyna" : "Oyna"; locked = false; }
                AddItem(dishList, d.name, status, country.flagColor, locked, () => OpenInfo(d, country));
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
            playWarning.text = "";
            boosterPicker.ResetSelection();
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
