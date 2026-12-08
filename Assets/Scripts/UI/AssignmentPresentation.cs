using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Live UI over the blank assignment paintings; gameplay remains in the lecture managers.</summary>
[DefaultExecutionOrder(100)]
public partial class AssignmentPresentation : MonoBehaviour
{
    public static bool GuideOpen { get; private set; }
    private GameObject guide;
    private RectTransform pages;
    private ScrollRect scroll;
    private TMP_Text pageTitle;
    private Button guideButton;
    private readonly Color ink = new Color(0.16f, 0.10f, 0.06f);
    private readonly Color gold = new Color(0.92f, 0.77f, 0.45f);
    private readonly Color paper = new Color(0.94f, 0.88f, 0.74f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        GuideOpen = false;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "MainMenu" || scene.name == "SelectNation" || scene.name == "Map01")
        {
            if (!scene.GetRootGameObjects().Any(root => root.GetComponentInChildren<AssignmentPresentation>(true) != null))
                new GameObject("Assignment presentation").AddComponent<AssignmentPresentation>();
        }
    }

    private void Start()
    {
        ApplySceneArtwork();
        if (gameObject.scene.name == "Map01") PopulateBuildings();
        BuildGuide();
    }

    private static Sprite Art(string path) => Resources.Load<Sprite>("Assignment/" + path);

    private static Transform FindNamed(string name) => FindObjectsByType<RectTransform>(FindObjectsInactive.Include)
        .FirstOrDefault(t => t.name == name && t.gameObject.scene == SceneManager.GetActiveScene());

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static RectTransform Box(Transform parent, string name, Vector2 min, Vector2 max, Vector2 lo, Vector2 hi)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = lo;
        rect.offsetMax = hi;
        return rect;
    }

    private static Image Picture(Transform parent, string name, Sprite sprite)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.sprite = sprite;
        image.raycastTarget = false;
        image.preserveAspect = true;
        return image;
    }

    private TMP_Text Label(Transform parent, string value, float size, Color color)
    {
        var text = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        text.transform.SetParent(parent, false);
        text.text = value;
        text.fontSize = size;
        text.color = color;
        text.raycastTarget = false;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.Normal;
        Stretch(text.rectTransform);
        return text;
    }

    private Button Button(Transform parent, string name, string label, Action click)
    {
        var rect = Box(parent, name, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = Art("Panels/button-primary");
        image.color = paper;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.highlightedColor = new Color(1f, 0.87f, 0.59f);
        colors.pressedColor = new Color(0.68f, 0.52f, 0.29f);
        colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.5f);
        button.colors = colors;
        button.onClick.AddListener(() => click());
        TMP_Text text = Label(rect, label, 25, paper);
        text.rectTransform.offsetMin = new Vector2(14, 8);
        text.rectTransform.offsetMax = new Vector2(-14, -8);
        return button;
    }

    private void SetBackground(string name)
    {
        Sprite sprite = Art("Backgrounds/" + name);
        Canvas canvas = FindObjectsByType<Canvas>(FindObjectsInactive.Include)
            .First(c => c.gameObject.scene == gameObject.scene && c.isRootCanvas && c.name != "Field guide canvas");
        // Nation cards also have a child named Background. Never use one as the scene backdrop.
        Transform legacyBackground = canvas.transform.Find("Background");
        if (legacyBackground != null) legacyBackground.gameObject.SetActive(false);
        // MainMenu's lecture background is a world SpriteRenderer, not a UI Image.
        foreach (SpriteRenderer renderer in FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include)
            .Where(r => r.gameObject.scene == gameObject.scene && r.name == "Background"))
        {
            renderer.sprite = sprite;
            renderer.enabled = false;
        }
        Transform existing = canvas.transform.Find("Assignment background");
        Image image = existing == null ? Picture(canvas.transform, "Assignment background", sprite) : existing.GetComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = false;
        image.raycastTarget = false;
        Stretch(image.rectTransform);
        image.transform.SetAsFirstSibling();
    }

    private void StyleMenu()
    {
        SetBackground("departure-splash-background");
        foreach (string name in new[] { "LoadGameButton", "OptionsButton" })
        {
            Transform unused = FindNamed(name);
            if (unused != null) unused.gameObject.SetActive(false);
        }
        Transform menu = FindNamed("MenuPanel");
        if (menu == null) return;
        Transform oldFrame = menu.parent;
        bool inLectureFrame = oldFrame != null && oldFrame.name == "FramePanel";
        if (inLectureFrame) menu.SetParent(oldFrame.parent, false);
        foreach (LayoutGroup layout in menu.GetComponents<LayoutGroup>()) layout.enabled = false;
        foreach (ContentSizeFitter fitter in menu.GetComponents<ContentSizeFitter>()) fitter.enabled = false;
        Image board = menu.GetComponent<Image>();
        if (board != null)
        {
            board.sprite = Art("Panels/menu-board-blank");
            board.color = Color.white;
            board.raycastTarget = false;
        }
        var rect = (RectTransform)menu;
        rect.anchorMin = new Vector2(0.61f, 0.1f);
        rect.anchorMax = new Vector2(0.96f, 0.9f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        Transform title = FindNamed("NameText (TMP)");
        if (title != null)
        {
            title.SetParent(menu, false);
            var tr = (RectTransform)title;
            tr.anchorMin = new Vector2(0.10f, 0.65f);
            tr.anchorMax = new Vector2(0.90f, 0.88f);
            tr.offsetMin = tr.offsetMax = Vector2.zero;
            TMP_Text text = title.GetComponent<TMP_Text>();
            text.text = "COLONIZATION";
            text.color = ink;
            text.alignment = TextAlignmentOptions.Center;
            text.enableAutoSizing = true;
            text.fontSizeMin = 24;
            text.fontSizeMax = 64;
            text.raycastTarget = false;
        }
        Transform existingSubtitle = menu.Find("Voyage subtitle");
        if (existingSubtitle == null)
        {
            RectTransform subtitle = Box(menu, "Voyage subtitle", new Vector2(0.14f, 0.55f), new Vector2(0.86f, 0.63f), Vector2.zero, Vector2.zero);
            Label(subtitle, "CHARTERED HORIZONS", 23, ink);
        }
        foreach (string name in new[] { "NewGameButton", "ExitButton" })
        {
            Transform existing = FindNamed(name);
            if (existing == null) continue;
            existing.SetParent(menu, false);
            RectTransform br = (RectTransform)existing;
            bool start = name == "NewGameButton";
            br.anchorMin = new Vector2(0.13f, start ? 0.40f : 0.20f);
            br.anchorMax = new Vector2(0.87f, start ? 0.53f : 0.33f);
            br.offsetMin = br.offsetMax = Vector2.zero;
            Image image = existing.GetComponent<Image>();
            if (image != null) { image.sprite = Art("Panels/button-primary"); image.color = paper; }
            foreach (TMP_Text text in existing.GetComponentsInChildren<TMP_Text>())
            { text.text = start ? "NEW VOYAGE" : "QUIT"; text.color = paper; }
            if (!start)
            {
                var button = existing.GetComponent<Button>();
                button.onClick = new Button.ButtonClickedEvent();
                button.onClick.AddListener(Quit);
            }
        }
        if (inLectureFrame) oldFrame.gameObject.SetActive(false);
    }

    private static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void StyleDialog(Dialog dialog)
    {
        string portrait = dialog.name.Contains("Naval") ? "naval-officer" :
            dialog.name.Contains("Army") ? "military-officer" :
            dialog.name.Contains("Scout") ? "scout" :
            dialog.name.Contains("Trade") ? "merchant" :
            dialog.name.Contains("Religious") ? "missionary" :
            dialog.name.Contains("Colony") ? "colonist-woman" :
            dialog.name.Contains("King") ? "faction-envoys" : null;
        Sprite character = portrait == "faction-envoys" ? Resources.LoadAll<Sprite>("Assignment/Characters/faction-envoys")
            .FirstOrDefault(s => s.name == "England") : portrait == null ? null : Art("Characters/" + portrait);
        dialog.ApplyAssignmentArtwork(character,
            Art("Panels/dialog-board-blank"), Art("Panels/button-primary"), Art("Panels/button-secondary"));
        // Copy fix for the saved King dialog button ("As you wish., Sire").
        foreach (TMP_Text label in dialog.GetComponentsInChildren<TMP_Text>(true))
            if (label.text.Contains("., ")) label.text = label.text.Replace("., ", ", ");
    }

    private void PopulateBuildings()
    {
        Transform panel = FindNamed("BuildingPanel");
        if (panel == null || panel.childCount > 2) return;
        RectTransform grid = Box(panel, "Assignment buildings", Vector2.zero, Vector2.one, new Vector2(12, 12), new Vector2(-12, -12));
        var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
        layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        layout.constraintCount = 4;
        layout.cellSize = new Vector2(250, 135);
        layout.spacing = new Vector2(12, 16);
        layout.childAlignment = TextAnchor.MiddleCenter;
        foreach (Sprite sprite in Resources.LoadAll<Sprite>("Assignment/Buildings").OrderBy(s => s.name))
        {
            Sprite selected = sprite;
            var button = Button(grid, sprite.name, DisplayName(sprite.name), () => OpenGuide(1));
            var label = button.GetComponentInChildren<TMP_Text>();
            label.fontSize = 18;
            label.rectTransform.anchorMax = new Vector2(1, 0.26f);
            label.rectTransform.offsetMin = new Vector2(4, 2);
            label.rectTransform.offsetMax = new Vector2(-4, -2);
            var image = Picture(button.transform, "Building", selected);
            Stretch(image.rectTransform);
            image.rectTransform.anchorMin = new Vector2(0, 0.26f);
        }
    }

    private void BuildGuide()
    {
        var root = new GameObject("Field guide canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.transform.SetParent(transform, false);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 250;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        guideButton = Button(root.transform, "Open field guide", "FIELD GUIDE  /  F1", () => OpenGuide(0));
        RectTransform launch = (RectTransform)guideButton.transform;
        launch.anchorMin = launch.anchorMax = new Vector2(0, 0);
        launch.pivot = Vector2.zero;
        launch.anchoredPosition = new Vector2(24, 22);
        launch.sizeDelta = new Vector2(280, 60);

        var gr = Box(root.transform, "Field guide", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        guide = gr.gameObject;
        Image dim = guide.AddComponent<Image>();
        dim.color = new Color(0.035f, 0.055f, 0.07f, 0.97f);
        var title = Box(gr, "Title", new Vector2(0.04f, 0.89f), new Vector2(0.72f, 0.97f), Vector2.zero, Vector2.zero);
        pageTitle = Label(title, "THE COLONIST'S FIELD GUIDE", 35, gold);
        pageTitle.alignment = TextAlignmentOptions.Left;
        var close = Button(gr, "Close", "CLOSE  /  ESC", CloseGuide);
        var cr = (RectTransform)close.transform;
        cr.anchorMin = new Vector2(0.8f, 0.90f); cr.anchorMax = new Vector2(0.96f, 0.97f);
        string[] tabs = { "GOODS", "BUILDINGS", "PRODUCTION", "EXPEDITION", "PEOPLE", "TERRAIN" };
        for (int i = 0; i < tabs.Length; i++)
        {
            int tab = i;
            var button = Button(gr, tabs[i], tabs[i], () => ShowPage(tab));
            var rect = (RectTransform)button.transform;
            rect.anchorMin = new Vector2(0.04f + i * 0.154f, 0.79f);
            rect.anchorMax = new Vector2(0.185f + i * 0.154f, 0.86f);
        }
        RectTransform viewport = Box(gr, "Viewport", new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.76f), Vector2.zero, Vector2.zero);
        viewport.gameObject.AddComponent<RectMask2D>();
        var surface = viewport.gameObject.AddComponent<Image>();
        surface.color = new Color(1, 1, 1, 0.025f);
        pages = Box(viewport, "Pages", new Vector2(0, 1), Vector2.one, Vector2.zero, Vector2.zero);
        pages.pivot = new Vector2(0.5f, 1);
        var rows = pages.gameObject.AddComponent<VerticalLayoutGroup>();
        rows.padding = new RectOffset(12, 12, 12, 12);
        rows.spacing = 18;
        rows.childControlHeight = true;
        rows.childForceExpandHeight = false;
        rows.childControlWidth = rows.childForceExpandWidth = true;
        pages.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = pages;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 38;
        guide.SetActive(false);
    }

    private void OpenGuide(int page)
    {
        GuideOpen = true;
        guide.SetActive(true);
        guideButton.gameObject.SetActive(false);
        ShowPage(page);
    }

    private void CloseGuide()
    {
        GuideOpen = false;
        guide.SetActive(false);
        guideButton.gameObject.SetActive(true);
    }

    private void Row(string text, Sprite sprite = null, float height = 125)
    {
        RectTransform row = Box(pages, "Entry", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        row.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
        if (sprite != null)
        {
            Image image = Picture(row, sprite.name, sprite);
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = new Vector2(0.18f, 1);
            image.rectTransform.offsetMin = new Vector2(8, 4);
            image.rectTransform.offsetMax = new Vector2(-12, -4);
        }
        TMP_Text label = Label(row, text, 25, paper);
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.rectTransform.offsetMin = new Vector2(sprite == null ? 12 : 320, 8);
        label.rectTransform.offsetMax = new Vector2(-24, -8);
    }

    private void ShowPage(int tab)
    {
        foreach (Transform child in pages) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
        pageTitle.text = "THE COLONIST'S FIELD GUIDE";
        GameManager gm = GameManager.instance;
        if (tab == 0)
        {
            Row("<b>GOODS & TRADE</b>\nStock and prices below come from the current game. Drag goods between warehouse and ship; Europe buys at Bid and sells at Ask.");
            if (gm != null)
                foreach (ProductData product in gm.ProductData)
                {
                    string detail = "";
                    if (EuropeManager.instance != null && EuropeManager.instance.EuropeStocks[product.id] != null)
                    {
                        EUStock stock = EuropeManager.instance.EuropeStocks[product.id];
                        detail = $"\nEurope: {stock.BidPrice} bid / {stock.AskPrice} ask";
                    }
                    if (gm.CurTown != null && gm.CurTown.Faction == gm.PlayerFaction)
                        detail += $"   |   Selected colony stock: {gm.CurTown.Warehouse[product.id]}";
                    Row("<b>" + product.productName + "</b>" + detail, product.icons[0]);
                }
            else
                foreach (Sprite sprite in Resources.LoadAll<Sprite>("Assignment/Goods").OrderBy(s => s.name))
                    Row(DisplayName(sprite.name), sprite);
            Row("Food and fish are two illustrations of the same Food resource. Hammers represent carpentry in the assignment diagrams.", Art("Goods/hammer"));
        }
        else if (tab == 1)
        {
            Row("<b>SETTLEMENT BUILDINGS</b>\nAssignment building roles. The current prototype implements field labor, warehouses and port trade. These illustrations do not grant unimplemented building bonuses.");
            string[] roles = { "Tools to muskets", "Iron ore to tools", "Lumber to hammers", "Cross production", "Fishing and ship berthing", "Furs to coats", "Bell bonus", "Sugar to rum", "Education", "Horse breeding", "Tobacco to cigars", "Bell production", "Storage expansion", "Cotton to cloth", "Settlement defense", "Overseas trade" };
            var buildings = Resources.LoadAll<Sprite>("Assignment/Buildings").OrderBy(s => s.name).ToArray();
            for (int i = 0; i < buildings.Length; i++) Row("<b>" + DisplayName(buildings[i].name) + "</b>\n" + roles[i], buildings[i], 160);
        }
        else if (tab == 2)
        {
            Row("<b>PRODUCTION CHAINS</b>\nAssign workers to a terrain slot, then choose its yield. Matching specialists double the raw yield once. These diagrams describe the assignment chains; processing rates are not invented.", null, 140);
            foreach (Sprite sprite in Resources.LoadAll<Sprite>("Assignment/Chains").OrderBy(s => s.name))
            {
                RectTransform row = Box(pages, sprite.name, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                row.gameObject.AddComponent<LayoutElement>().preferredHeight = 330;
                Image image = Picture(row, sprite.name, sprite);
                Stretch(image.rectTransform);
            }
        }
        else if (tab == 3)
        {
            Row("<b>EXPEDITION ORDERS</b>\nWASD: pan  |  Wheel / Z / X: zoom  |  Tab: cycle units\nRight click: adjacent move / attack  |  Backspace: end turn", Art("Characters/naval-officer"), 200);
            Row("<b>LANDING & SETTLEMENT</b>\nTab selects a passenger. Right click adjacent land to disembark. P: pioneers clear forest. B: build on cleared land. Each action costs 20 tools. Enter or click your town to open it.", Art("Characters/scout"), 200);
            Row("<b>COLONY & EUROPE</b>\nDrag a colonist onto a terrain slot and choose a resource. E: Europe. Drag cargo to trade. Passengers and goods share ship capacity. Escape: close town, Europe or this guide. G: toggle map grid.", Art("Characters/merchant"), 200);
            Row("<b>ROYAL PORTRAIT STUDY</b>\nPhilip IV of Spain, 1644. This assignment portrait is restricted to the matching faction and year in royal dialogue.", Art("Characters/king-philip-iv-1644"), 220);
        }
        else
        {
            string folder = tab == 4 ? "Occupations" : "TerrainStudies";
            Row(tab == 4 ? "<b>OCCUPATIONS</b>\nThe assignment's specialist illustrations. Recruitment uses the existing Europe training choices." : "<b>TERRAIN STUDIES</b>\nThe assignment's terrain and forest yield references. Live map yields follow the Manual's terrain data.");
            if (tab == 4 && gm != null)
                foreach (LandUnitData occupation in gm.LandUnitData)
                    Row("<b>" + occupation.unitName + "</b>\nMovement " + occupation.movePointMax
                        + "  |  Strength " + occupation.strength + "  |  Vision " + occupation.visualRange, occupation.unitIcon, 170);
            else
                foreach (Sprite sprite in Resources.LoadAll<Sprite>("Assignment/" + folder).OrderBy(s => s.name))
                    Row(DisplayName(sprite.name), sprite, 170);
        }
        Canvas.ForceUpdateCanvases();
        scroll.verticalNormalizedPosition = 1;
    }

    private static string DisplayName(string name) => System.Text.RegularExpressions.Regex.Replace(name, @"^\d+-", "").Replace('-', ' ').ToUpperInvariant();

    private void Update()
    {
        if (guideButton != null && !GuideOpen)
            guideButton.gameObject.SetActive(UIManager.instance == null || !UIManager.instance.IsModalOpen);
        if (Keyboard.current == null) return;
        if (Keyboard.current.f1Key.wasPressedThisFrame)
        {
            if (GuideOpen) CloseGuide(); else OpenGuide(0);
        }
        else if (GuideOpen && Keyboard.current.escapeKey.wasPressedThisFrame) CloseGuide();
    }

    private void OnDestroy() { GuideOpen = false; }
}
