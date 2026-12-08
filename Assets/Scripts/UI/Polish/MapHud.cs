using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Map01 heads-up display and onboarding. It reads the lecture's game state and calls the
/// same public methods as the keyboard shortcuts; it adds no new rules.</summary>
[DefaultExecutionOrder(200)]
public partial class MapHud : MonoBehaviour
{
    private GameManager gm => GameManager.instance;
    private UIManager ui => UIManager.instance;

    /// <summary>The HUD of the running Map01 scene, if any.</summary>
    public static MapHud Active { get; private set; }

    private Canvas canvas;
    private RectTransform root;
    private CanvasGroup rootGroup;
    private bool built;

    // Top bar
    private Image flag;
    private TMP_Text nationText, yearText, turnText, moneyText, statusText;
    private Image statusDot;
    private Button soundButton, europeButton;
    private RectTransform moneyAnchor;
    private float shownMoney;
    private int lastMoney = int.MinValue;
    private int pendingMoneyDelta;

    // Unit card
    private RectTransform unitCard;
    private Image portrait;
    private TMP_Text unitName, unitStatus, unitStats, unitHint;
    private RectTransform pipRow;
    private readonly List<Image> pips = new List<Image>();
    private Button nextButton, clearButton, buildButton, colonyButton;
    private Unit shownUnit;
    private float cardPop = -10f;

    // End turn
    private Button endTurn;
    private TMP_Text endTurnSub;
    private Image endGlow;

    // Banner and toasts
    private RectTransform banner;
    private TMP_Text bannerTitle, bannerSub;
    private CanvasGroup bannerGroup;
    private float bannerStart = -10f;
    private RectTransform toastRoot;
    private readonly List<Toast> toasts = new List<Toast>();
    private readonly List<Floater> floaters = new List<Floater>();

    // Hex tooltip
    private RectTransform tip;
    private TMP_Text tipText;
    private Hex tipHex;
    private float tipHoverStart;
    private readonly List<RaycastResult> uiHits = new List<RaycastResult>();

    // State tracking for feedback
    private bool lastPlayerTurn = true;
    private int lastTownCount;
    private bool lastFoundLand, lastLandfall, lastModal, lastCombat;
    private Unit lastSelected;
    private readonly Dictionary<Unit, UnitStatus> lastStatus = new Dictionary<Unit, UnitStatus>();
    private readonly HashSet<Unit> moving = new HashSet<Unit>();
    private GameObject combatPanel;
    private float nextUnitScan;

    // HUD areas the IMGUI movement overlay leaves clear (IMGUI always draws above uGUI).
    private readonly List<RectTransform> occluders = new List<RectTransform>();
    private static readonly Vector3[] cornerBuffer = new Vector3[4];

    // Right-click feedback
    private Unit pendingUnit;
    private Hex pendingHex;
    private Hex pendingFrom;
    private int pendingFrames = -1;

    private class Toast { public RectTransform rect; public CanvasGroup group; public float born; public float life; }
    private class Floater { public RectTransform rect; public CanvasGroup group; public Vector3 world; public bool worldSpace; public Vector2 start; public float born; public float life; }

    private void Awake() => Active = this;

    private void OnDestroy()
    {
        if (Active == this) Active = null;
    }

    private IEnumerator Start()
    {
        // GameManager builds the map in its own Start; wait until the expedition exists.
        float give = Time.realtimeSinceStartup + 10f;
        while ((gm == null || gm.PlayerFaction == null || gm.AllHexes[0, 0] == null) && Time.realtimeSinceStartup < give)
            yield return null;
        yield return null;
        if (gm == null || gm.PlayerFaction == null) yield break;

        Build();
        AddManagementHints();
        lastPlayerTurn = gm.PlayerTurn;
        lastTownCount = gm.PlayerFaction.Towns.Count;
        lastFoundLand = gm.FoundNewLand;
        lastLandfall = gm.FirstTimeMakeLandfall;
        lastMoney = gm.PlayerFaction.Money;
        shownMoney = lastMoney;
        lastSelected = gm.CurUnit;
        foreach (Dialog dialog in FindObjectsByType<Dialog>(FindObjectsInactive.Include))
            if (dialog.name == "CombatPanel") combatPanel = dialog.gameObject;
        built = true;
    }

    // ------------------------------------------------------------------ build

    private void Build()
    {
        canvas = PolishUI.OverlayCanvas(transform, "Expedition HUD canvas", 0);
        root = PolishUI.Rect(canvas.transform, "HUD root");
        PolishUI.Stretch(root);
        rootGroup = root.gameObject.AddComponent<CanvasGroup>();

        BuildTopBar();
        BuildObjective();
        BuildUnitCard();
        BuildEndTurn();
        BuildControlsStrip();
        BuildBanner();
        BuildTooltip();
        BuildPointer();

        toastRoot = PolishUI.Rect(root, "Toasts");
        PolishUI.Pin(toastRoot, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -84), new Vector2(620, 300));

        occluders.Add(objective);
        occluders.Add(unitCard);
        occluders.Add((RectTransform)endTurn.transform);
        occluders.Add(tip);
        occluders.Add(banner);
        occluders.Add(pointerPill.rectTransform);
        // The scene's FIELD GUIDE button sits on the lecture canvas, also under the overlay.
        RectTransform guideButton = FindObjectsByType<RectTransform>(FindObjectsInactive.Include)
            .FirstOrDefault(r => r.name == "Open field guide" && r.gameObject.scene == gameObject.scene);
        if (guideButton != null) occluders.Add(guideButton);
    }

    /// <summary>Screen areas, in IMGUI coordinates (origin top-left), that the movement overlay in
    /// UIManager must leave clear so its grid and highlights never draw over the HUD.</summary>
    public static void CollectOverlayOccluders(List<Rect> rects)
    {
        rects.Clear();
        MapHud hud = Active;
        if (hud == null || !hud.built || hud.rootGroup.alpha < 0.05f) return;
        foreach (RectTransform rect in hud.occluders) AddOccluder(rects, rect);
        foreach (Toast toast in hud.toasts) AddOccluder(rects, toast.rect);
        foreach (Floater floater in hud.floaters) AddOccluder(rects, floater.rect);
    }

    private static readonly List<CanvasGroup> groupBuffer = new List<CanvasGroup>();

    private static void AddOccluder(List<Rect> rects, RectTransform rect)
    {
        if (rect == null || !rect.gameObject.activeInHierarchy) return;
        // Faded-out elements (hidden pointer, finished banner) keep their rects; skip them.
        rect.GetComponentsInParent(false, groupBuffer);
        foreach (CanvasGroup group in groupBuffer)
            if (group.alpha < 0.05f) return;
        Canvas canvas = rect.GetComponentInParent<Canvas>();
        Camera cam = canvas == null || canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.rootCanvas.worldCamera;
        rect.GetWorldCorners(cornerBuffer);
        Vector2 min = RectTransformUtility.WorldToScreenPoint(cam, cornerBuffer[0]);
        Vector2 max = RectTransformUtility.WorldToScreenPoint(cam, cornerBuffer[2]);
        // Whole pixels, so fills clipped around an occluder meet without a seam.
        const float pad = 2f;
        rects.Add(Rect.MinMaxRect(Mathf.Floor(min.x - pad), Mathf.Floor(Screen.height - max.y - pad),
            Mathf.Ceil(max.x + pad), Mathf.Ceil(Screen.height - min.y + pad)));
    }

    private void BuildTopBar()
    {
        Image bar = PolishUI.Image(root, "Top bar", null, new Color(0.04f, 0.06f, 0.07f, 0.88f), true);
        PolishUI.Place(bar.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -64), Vector2.zero);
        occluders.Add(bar.rectTransform);
        Image line = PolishUI.Image(bar.transform, "Gold line", null, new Color(0.95f, 0.80f, 0.47f, 0.7f));
        PolishUI.Place(line.rectTransform, new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, 2));

        flag = PolishUI.Image(bar.transform, "Flag", gm.PlayerFaction.FlagIcon, Color.white);
        flag.preserveAspect = true;
        PolishUI.Pin(flag.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(18, 0), new Vector2(54, 38));
        flag.rectTransform.pivot = new Vector2(0, 0.5f);
        flag.rectTransform.anchoredPosition = new Vector2(18, 0);

        var nation = PolishUI.Rect(bar.transform, "Nation");
        PolishUI.Pin(nation, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(84, 0), new Vector2(330, 56));
        nation.pivot = new Vector2(0, 0.5f);
        nation.anchoredPosition = new Vector2(84, 0);
        nationText = PolishUI.Text(nation, "Name", "", 26, PolishUI.Gold);
        nationText.fontStyle = FontStyles.Bold;
        nationText.rectTransform.offsetMin = new Vector2(0, 22);
        var sub = PolishUI.Text(nation, "Sub", "Expedition to the New World", 15, PolishUI.PaperDim);
        sub.rectTransform.offsetMax = new Vector2(0, -32);
        nationText.text = gm.PlayerFaction.Nation.ToString().ToUpperInvariant();

        // The calendar and status pill sit a little left of centre so the pill keeps clear of the
        // right-anchored treasury on 16:10 screens as well as 16:9.
        var center = PolishUI.Rect(bar.transform, "Calendar");
        PolishUI.Pin(center, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-100, 0), new Vector2(300, 60));
        yearText = PolishUI.Text(center, "Year", "", 30, PolishUI.Paper, TextAlignmentOptions.Center);
        yearText.fontStyle = FontStyles.Bold;
        yearText.rectTransform.offsetMin = new Vector2(0, 18);
        turnText = PolishUI.Text(center, "Turn", "", 15, PolishUI.PaperDim, TextAlignmentOptions.Center);
        turnText.rectTransform.offsetMax = new Vector2(0, -40);

        Image pill = PolishUI.Image(bar.transform, "Status", PolishUI.Rounded, new Color(1, 1, 1, 0.08f));
        PolishUI.Pin(pill.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(178, 0), new Vector2(290, 38));
        statusDot = PolishUI.Image(pill.transform, "Dot", PolishUI.Circle, PolishUI.Good);
        PolishUI.Pin(statusDot.rectTransform, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(22, 0), new Vector2(14, 14));
        statusText = PolishUI.Text(pill.transform, "Text", "", 17, PolishUI.Paper);
        statusText.fontStyle = FontStyles.Bold;
        statusText.textWrappingMode = TextWrappingModes.NoWrap;
        statusText.rectTransform.offsetMin = new Vector2(38, 0);

        soundButton = PolishUI.Button(bar.transform, "Sound toggle", "SOUND ON", () => { if (GameFeel.Instance != null) GameFeel.Instance.ToggleMute(); }, false, 16);
        PolishUI.Pin((RectTransform)soundButton.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-16, 0), new Vector2(132, 40));
        ((RectTransform)soundButton.transform).pivot = new Vector2(1, 0.5f);
        ((RectTransform)soundButton.transform).anchoredPosition = new Vector2(-16, 0);

        europeButton = PolishUI.Button(bar.transform, "Europe shortcut", "EUROPE  <size=75%>(E)</size>", OpenEurope, true, 18);
        PolishUI.Pin((RectTransform)europeButton.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-160, 0), new Vector2(170, 40));
        ((RectTransform)europeButton.transform).pivot = new Vector2(1, 0.5f);
        ((RectTransform)europeButton.transform).anchoredPosition = new Vector2(-160, 0);

        moneyAnchor = PolishUI.Rect(bar.transform, "Treasury");
        PolishUI.Pin(moneyAnchor, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-346, 0), new Vector2(210, 48));
        moneyAnchor.pivot = new Vector2(1, 0.5f);
        moneyAnchor.anchoredPosition = new Vector2(-346, 0);
        Image coin = PolishUI.Image(moneyAnchor, "Coin", PolishUI.Circle, new Color(0.98f, 0.78f, 0.28f));
        PolishUI.Pin(coin.rectTransform, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(18, 0), new Vector2(28, 28));
        Image coinInner = PolishUI.Image(coin.transform, "Rim", PolishUI.Circle, new Color(0.80f, 0.55f, 0.12f));
        PolishUI.Stretch(coinInner.rectTransform, 6);
        moneyText = PolishUI.Text(moneyAnchor, "Amount", "", 28, PolishUI.Gold);
        moneyText.fontStyle = FontStyles.Bold;
        moneyText.textWrappingMode = TextWrappingModes.NoWrap;
        moneyText.rectTransform.offsetMin = new Vector2(42, 0);
    }

    private void BuildUnitCard()
    {
        Image card = PolishUI.Card(root, "Unit card");
        unitCard = card.rectTransform;
        PolishUI.Pin(unitCard, Vector2.zero, Vector2.zero, new Vector2(16, 98), new Vector2(570, 218));
        unitCard.pivot = Vector2.zero;
        unitCard.anchoredPosition = new Vector2(16, 98);

        // 108 px keeps the disc above the full-width hint line (which starts 124 px down).
        Image disc = PolishUI.Image(unitCard, "Portrait disc", PolishUI.Circle, new Color(0.95f, 0.88f, 0.70f, 0.16f));
        PolishUI.Pin(disc.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -12), new Vector2(108, 108));
        disc.rectTransform.pivot = new Vector2(0, 1);
        disc.rectTransform.anchoredPosition = new Vector2(24, -12);
        portrait = PolishUI.Image(disc.transform, "Portrait", null, Color.white);
        portrait.preserveAspect = true;
        PolishUI.Stretch(portrait.rectTransform, 6);

        unitName = Line("Name", 16, 154, 26, PolishUI.Gold);
        unitName.fontStyle = FontStyles.Bold;
        unitStatus = Line("Status", 46, 154, 17, PolishUI.Paper);

        pipRow = PolishUI.Rect(unitCard, "Moves");
        PolishUI.Place(pipRow, new Vector2(0, 1), new Vector2(1, 1), new Vector2(154, -98), new Vector2(-16, -76));
        var movesLabel = PolishUI.Text(pipRow, "Label", "MOVES", 14, PolishUI.PaperDim);
        movesLabel.fontStyle = FontStyles.Bold;

        unitStats = Line("Stats", 100, 154, 16, PolishUI.PaperDim);
        unitHint = Line("Hint", 124, 154, 16, PolishUI.Wait);
        unitHint.fontStyle = FontStyles.Italic;
        unitHint.rectTransform.offsetMin = new Vector2(16, unitHint.rectTransform.offsetMin.y);

        var row = PolishUI.Rect(unitCard, "Actions");
        PolishUI.Place(row, new Vector2(0, 0), new Vector2(1, 0), new Vector2(14, 12), new Vector2(-14, 60));
        var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 8;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = true;
        nextButton = Action(row, "NEXT UNIT", "Tab", NextUnit);
        clearButton = Action(row, "CLEAR FOREST", "P", ClearForest);
        buildButton = Action(row, "BUILD COLONY", "B", BuildColony);
        colonyButton = Action(row, "OPEN COLONY", "Enter", OpenColony);
    }

    private TMP_Text Line(string name, float top, float left, float size, Color color)
    {
        var text = PolishUI.Text(unitCard, name, "", size, color);
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Ellipsis;
        PolishUI.Place(text.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(left, -top - size - 10), new Vector2(-16, -top));
        return text;
    }

    private Button Action(Transform row, string label, string key, System.Action click)
    {
        Button button = PolishUI.Button(row, label, label + "\n<size=70%><color=#D9C9A0>" + key + "</color></size>", click, true, 17);
        TMP_Text text = button.GetComponentInChildren<TMP_Text>();
        text.textWrappingMode = TextWrappingModes.Normal;
        text.lineSpacing = -18;
        return button;
    }

    private void BuildEndTurn()
    {
        endGlow = PolishUI.Image(root, "End turn glow", PolishUI.SoftGlow, new Color(1f, 0.82f, 0.4f, 0f));
        PolishUI.Pin(endGlow.rectTransform, new Vector2(1, 0), new Vector2(0.5f, 0.5f), new Vector2(-166, 62), new Vector2(420, 190));

        endTurn = PolishUI.Button(root, "End turn", "END TURN", EndTurn, true, 32);
        var rect = (RectTransform)endTurn.transform;
        PolishUI.Pin(rect, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-16, 16), new Vector2(300, 92));
        TMP_Text label = endTurn.GetComponentInChildren<TMP_Text>();
        label.fontStyle = FontStyles.Bold;
        label.rectTransform.offsetMin = new Vector2(10, 30);
        endTurnSub = PolishUI.Text(rect, "Sub", "Backspace", 15, PolishUI.PaperDim, TextAlignmentOptions.Center);
        endTurnSub.rectTransform.offsetMax = new Vector2(0, -60);
        endTurnSub.textWrappingMode = TextWrappingModes.NoWrap;
    }

    private void BuildControlsStrip()
    {
        Image pill = PolishUI.Image(root, "Controls", PolishUI.Rounded, new Color(0.04f, 0.06f, 0.07f, 0.72f));
        PolishUI.Pin(pill.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 16), new Vector2(940, 34));
        pill.rectTransform.pivot = new Vector2(0.5f, 0);
        occluders.Add(pill.rectTransform);
        var text = PolishUI.Text(pill.transform, "Text",
            "<b>Left-click</b> select   <b>Right-click</b> move   <b>Tab</b> next unit   <b>Backspace</b> end turn   " +
            "<b>WASD</b> pan   <b>Wheel</b> zoom   <b>G</b> grid   <b>E</b> Europe   <b>F1</b> guide",
            15, PolishUI.PaperDim, TextAlignmentOptions.Center);
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.enableAutoSizing = true;
        text.fontSizeMin = 10;
        text.fontSizeMax = 15;
    }

    private void BuildBanner()
    {
        // Above the screen centre, where the camera puts the selected unit, so it does not cover it.
        Image card = PolishUI.Image(root, "Turn banner", PolishUI.Rounded, new Color(0.04f, 0.06f, 0.07f, 0.86f));
        banner = card.rectTransform;
        PolishUI.Pin(banner, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 215), new Vector2(640, 136));
        bannerGroup = card.gameObject.AddComponent<CanvasGroup>();
        bannerGroup.blocksRaycasts = false;
        bannerGroup.alpha = 0;
        bannerTitle = PolishUI.Text(banner, "Title", "", 54, PolishUI.Gold, TextAlignmentOptions.Center);
        bannerTitle.fontStyle = FontStyles.Bold;
        bannerTitle.characterSpacing = 8;
        bannerTitle.rectTransform.offsetMin = new Vector2(0, 44);
        bannerSub = PolishUI.Text(banner, "Sub", "", 22, PolishUI.Paper, TextAlignmentOptions.Center);
        bannerSub.rectTransform.offsetMax = new Vector2(0, -88);
    }

    private void BuildTooltip()
    {
        Image card = PolishUI.Card(root, "Hex tooltip", false);
        tip = card.rectTransform;
        tip.pivot = new Vector2(0, 1);
        tip.anchorMin = tip.anchorMax = Vector2.zero;
        tip.sizeDelta = new Vector2(320, 100);
        tipText = PolishUI.Text(tip, "Text", "", 17, PolishUI.Paper, TextAlignmentOptions.TopLeft);
        tipText.rectTransform.offsetMin = new Vector2(14, 10);
        tipText.rectTransform.offsetMax = new Vector2(-14, -10);
        tip.gameObject.SetActive(false);
    }

    // ------------------------------------------------------------------ actions

    private void NextUnit()
    {
        if (gm.CanIssueMapOrders) gm.SelectNextPlayerUnit();
    }

    private void ClearForest()
    {
        if (gm.CanIssueMapOrders && gm.CurUnit is LandUnit land) land.ClearingLand();
    }

    private void BuildColony()
    {
        if (gm.CanIssueMapOrders && gm.CurUnit is LandUnit land) land.BuildSettlement();
    }

    private void OpenColony()
    {
        Unit unit = gm.CurUnit;
        if (gm.CanIssueMapOrders && unit != null && unit.CurHex != null && unit.CurHex.HasTown && unit.CurHex.Town != null)
            gm.SetupCurrentTown(unit.CurHex.Town);
    }

    private void OpenEurope()
    {
        if (gm.CanIssueMapOrders) gm.EuropePanel();
    }

    private void EndTurn()
    {
        if (gm.CanIssueMapOrders && gm.PlayerTurn) gm.Endturn();
    }

    // ------------------------------------------------------------------ update

    private void Update()
    {
        if (!built || gm == null || gm.PlayerFaction == null) return;
        bool modal = (ui != null && ui.IsModalOpen) || AssignmentPresentation.GuideOpen;
        rootGroup.alpha = Mathf.MoveTowards(rootGroup.alpha, modal ? 0f : 1f, Time.unscaledDeltaTime * 8f);
        rootGroup.blocksRaycasts = !modal;
        rootGroup.interactable = !modal;

        TrackEvents(modal);
        RefreshTopBar(modal);
        RefreshUnitCard();
        RefreshEndTurn();
        RefreshObjective();
        RefreshPointer();
        RefreshTooltip(modal);
        CheckRightClick();
        AnimateBanner();
        AnimateToasts();
        AnimateFloaters();
        FollowMovingUnit();

        if (Time.unscaledTime >= nextUnitScan)
        {
            nextUnitScan = Time.unscaledTime + 0.5f;
            foreach (Faction faction in gm.Factions)
                foreach (Unit unit in faction.Units)
                    if (unit != null && unit.GetComponent<UnitFeedback>() == null) unit.gameObject.AddComponent<UnitFeedback>();
        }
    }

    private void RefreshTopBar(bool modal)
    {
        yearText.text = "YEAR " + gm.Year;
        turnText.text = "Turn " + gm.GameTurn;
        int money = gm.PlayerFaction.Money;
        // While Europe or a colony covers the HUD the counter waits, so the player sees it roll to
        // the new total when they come back to the map.
        if (!modal)
        {
            shownMoney = Mathf.Lerp(shownMoney, money, PolishUI.Damp(6f, Time.unscaledDeltaTime));
            if (Mathf.Abs(shownMoney - money) < 0.5f) shownMoney = money;
        }
        moneyText.text = Mathf.RoundToInt(shownMoney).ToString("N0");

        bool yours = gm.PlayerTurn;
        statusText.text = yours ? "YOUR TURN" : "OTHER NATIONS MOVING";
        Color dot = yours ? PolishUI.Good : PolishUI.Wait;
        dot.a = yours ? 1f : 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 6f);
        statusDot.color = dot;

        PolishUI.SetLabel(soundButton, GameFeel.Instance != null && GameFeel.Instance.Muted ? "SOUND OFF" : "SOUND ON");
        europeButton.interactable = gm.CanIssueMapOrders;
    }

    private void RefreshEndTurn()
    {
        bool can = gm.PlayerTurn && gm.CanIssueMapOrders;
        endTurn.interactable = can;
        PolishUI.SetLabel(endTurn, gm.PlayerTurn ? "END TURN" : "PLEASE WAIT");
        bool done = gm.PlayerTurn && AllUnitsDone();
        endTurnSub.text = !gm.PlayerTurn ? "Other nations are moving" : done ? "All units have moved  -  Backspace" : "Backspace  -  next: year " + (gm.Year + 1);
        float pulse = done && can ? 0.45f + 0.35f * Mathf.Sin(Time.unscaledTime * 4f) : 0f;
        Color g = endGlow.color;
        g.a = Mathf.Lerp(g.a, pulse, PolishUI.Damp(10f, Time.unscaledDeltaTime));
        endGlow.color = g;
    }

    private bool AllUnitsDone()
    {
        bool any = false;
        foreach (Unit unit in gm.PlayerFaction.Units)
        {
            if (!IsMapUnit(unit)) continue;
            // Passengers wait for their ship at sea, but once it is beside land they can go ashore.
            if (unit.UnitStatus == UnitStatus.OnBoard && !gm.CheckIfHexAroundHasLand(unit.CurHex)) continue;
            any = true;
            if (unit.MovePoint > 0 && unit.UnitStatus != UnitStatus.Clearing && unit.UnitStatus != UnitStatus.Building) return false;
        }
        return any;
    }

    private static bool IsMapUnit(Unit unit)
    {
        return unit != null && unit.CurHex != null && unit.UnitStatus != UnitStatus.Hidden
            && unit.UnitStatus != UnitStatus.WorkInField && unit.UnitStatus != UnitStatus.WorkInTown
            && unit.UnitStatus != UnitStatus.ToBoard
            // Passengers ride hidden aboard their ship; any other unit on the map is active
            // (colonists waiting in Europe keep a stale hex but are switched off).
            && (unit.UnitStatus == UnitStatus.OnBoard || unit.gameObject.activeInHierarchy);
    }

    private void RefreshUnitCard()
    {
        Unit unit = gm.CurUnit;
        // A colonist put to work in a colony stays the current unit in GameManager, but it is no
        // longer on the map and cannot take orders, so the card hides.
        bool show = unit != null && unit.Faction == gm.PlayerFaction && IsMapUnit(unit);
        if (unitCard.gameObject.activeSelf != show) unitCard.gameObject.SetActive(show);
        if (!show) { shownUnit = null; return; }

        if (unit != shownUnit)
        {
            shownUnit = unit;
            cardPop = Time.unscaledTime;
            portrait.sprite = unit.UnitSprite != null ? unit.UnitSprite.sprite : null;
            unitName.text = unit.UnitName;
        }
        float p = (Time.unscaledTime - cardPop) / 0.25f;
        unitCard.localScale = Vector3.one * (p < 1f ? Mathf.LerpUnclamped(0.94f, 1f, PolishUI.EaseOutBack(p)) : 1f);

        LandUnit land = unit as LandUnit;
        NavalUnit ship = unit as NavalUnit;
        Hex hex = unit.CurHex;
        unitStatus.text = StatusLine(unit, land, ship);

        string stats = "Strength " + unit.Strength;
        if (land != null && land.LandUnitType == LandUnitType.HardyPioneers) stats += "   |   Tools " + land.ToolsNum;
        if (ship != null) stats += "   |   Hold " + (ship.Passengers.Count + ship.CargoList.Count) + "/" + ship.CargoHoldNum;
        stats += "   |   " + hex.HexName + (hex.HasForest ? " forest" : "");
        unitStats.text = stats;

        SetPips(unit.MovePoint, unit.MovePointMax);
        unitHint.text = UnitHint(unit, land, ship);

        // Inside a colony neither order can apply, so the two buttons step aside for OPEN COLONY.
        bool pioneer = land != null && land.LandUnitType == LandUnitType.HardyPioneers && land.UnitStatus != UnitStatus.OnBoard
            && hex.HexType != HexType.Ocean && !hex.HasTown;
        bool busy = unit.UnitStatus == UnitStatus.Clearing || unit.UnitStatus == UnitStatus.Building;
        clearButton.gameObject.SetActive(pioneer);
        buildButton.gameObject.SetActive(pioneer);
        clearButton.interactable = pioneer && !busy && hex.HasForest && hex.HexType != HexType.Hills && hex.HexType != HexType.Mountains;
        buildButton.interactable = pioneer && !busy && !hex.HasTown && hex.HexType != HexType.Mountains;
        bool ownTown = hex.HasTown && hex.Town != null && hex.Town.Faction == gm.PlayerFaction;
        colonyButton.gameObject.SetActive(ownTown);
        nextButton.interactable = gm.CanIssueMapOrders;
        colonyButton.interactable = ownTown && gm.CanIssueMapOrders;
        if (!gm.CanIssueMapOrders) { clearButton.interactable = false; buildButton.interactable = false; }
    }

    private string StatusLine(Unit unit, LandUnit land, NavalUnit ship)
    {
        if (ship != null)
        {
            int people = ship.Passengers.Count;
            return "Ship" + (people > 0 ? "  -  " + people + (people == 1 ? " colonist" : " colonists") + " aboard" : "  -  no passengers");
        }
        switch (unit.UnitStatus)
        {
            case UnitStatus.OnBoard: return "Aboard the " + (land != null && land.TransportShip != null ? land.TransportShip.UnitName : "ship");
            case UnitStatus.Clearing: return "Clearing forest  -  done when you end the turn";
            case UnitStatus.Building: return "Building a colony  -  done when you end the turn";
            case UnitStatus.Fortified: return "Fortified";
            default: return unit.CurHex.HasTown ? "In the colony" : "Ready for orders";
        }
    }

    private string UnitHint(Unit unit, LandUnit land, NavalUnit ship)
    {
        if (!gm.PlayerTurn) return "Other nations are moving...";
        if (unit.UnitStatus == UnitStatus.Clearing || unit.UnitStatus == UnitStatus.Building) return "Working. End the turn to finish the job.";
        if (unit.MovePoint <= 0) return "Out of moves. End the turn, or press Tab for another unit.";
        if (ship != null && ship.Passengers.Count > 0 && gm.CheckIfHexAroundHasLand(unit.CurHex))
            return "Land is beside you! Press Tab to pick a colonist.";
        if (land != null && land.UnitStatus == UnitStatus.OnBoard)
            return gm.CheckIfHexAroundHasLand(unit.CurHex) ? "Right-click a land hex next to the ship to go ashore." : "Still at sea. Select the ship and sail to a coast.";
        if (land != null && land.LandUnitType == LandUnitType.HardyPioneers && !unit.CurHex.HasTown)
            return unit.CurHex.HasForest ? "Forest here: clear it (P) before building." : "Open land: build a colony here (B).";
        return "Right-click a green hex to move.";
    }

    private void SetPips(int current, int max)
    {
        max = Mathf.Clamp(max, 0, 12);
        while (pips.Count < max)
        {
            Image pip = PolishUI.Image(pipRow, "Pip", PolishUI.Circle, Color.white);
            PolishUI.Pin(pip.rectTransform, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(84 + pips.Count * 22, 0), new Vector2(15, 15));
            pips.Add(pip);
        }
        for (int i = 0; i < pips.Count; i++)
        {
            pips[i].gameObject.SetActive(i < max);
            pips[i].color = i < current ? PolishUI.Good : new Color(1, 1, 1, 0.18f);
        }
    }

    private void FollowMovingUnit()
    {
        Unit unit = gm.CurUnit;
        if (unit != null && unit.Faction == gm.PlayerFaction && unit.IsMoving && CameraController.instance != null)
            CameraController.instance.MoveCamera(unit.transform.position);
    }

    // ------------------------------------------------------------------ events and feedback

    private void TrackEvents(bool modal)
    {
        Faction player = gm.PlayerFaction;

        int money = player.Money;
        if (lastMoney != int.MinValue && money != lastMoney)
        {
            int delta = money - lastMoney;
            GameFeel.PlaySfx(delta > 0 ? Sfx.Coin : Sfx.Spend);
            pendingMoneyDelta += delta;
        }
        lastMoney = money;
        if (!modal && pendingMoneyDelta != 0)
        {
            // Trades made in Europe show as one net change once the map is back.
            FloatUi(moneyText.rectTransform, (pendingMoneyDelta > 0 ? "+" : "") + pendingMoneyDelta.ToString("N0"), pendingMoneyDelta > 0 ? PolishUI.Good : PolishUI.Bad);
            pendingMoneyDelta = 0;
        }

        if (gm.PlayerTurn != lastPlayerTurn)
        {
            if (!gm.PlayerTurn) GameFeel.PlaySfx(Sfx.TurnEnd);
            else
            {
                GameFeel.PlaySfx(Sfx.TurnStart);
                int ready = player.Units.Count(u => IsMapUnit(u) && u.MovePoint > 0);
                ShowBanner("YEAR " + gm.Year, ready > 0 ? "Your turn  -  " + ready + (ready == 1 ? " unit ready" : " units ready") : "Your turn");
            }
            lastPlayerTurn = gm.PlayerTurn;
        }

        if (player.Towns.Count > lastTownCount)
        {
            Town town = player.Towns[player.Towns.Count - 1];
            GameFeel.PlaySfx(Sfx.Fanfare);
            ShowToast("New colony founded!", PolishUI.Gold);
            if (town != null)
            {
                Float(town.transform.position, "Colony founded!", PolishUI.Gold);
                if (CameraController.instance != null)
                {
                    CameraController.instance.MoveCamera(town.transform.position);
                    CameraController.instance.Shake(0.08f, 0.25f);
                }
            }
        }
        lastTownCount = player.Towns.Count;

        if (gm.FoundNewLand && !lastFoundLand) GameFeel.PlaySfx(Sfx.Discovery);
        if (gm.FirstTimeMakeLandfall && !lastLandfall) GameFeel.PlaySfx(Sfx.Discovery, 1f, 1.12f);
        lastFoundLand = gm.FoundNewLand;
        lastLandfall = gm.FirstTimeMakeLandfall;

        if (gm.CurUnit != lastSelected)
        {
            if (gm.CurUnit != null && gm.PlayerTurn && gm.CurUnit.Faction == player) GameFeel.PlaySfx(Sfx.Select);
            lastSelected = gm.CurUnit;
        }

        if (modal != lastModal)
        {
            if (modal && ui != null && ui.IsModalOpen) GameFeel.PlaySfx(Sfx.Paper);
            lastModal = modal;
        }

        bool combat = combatPanel != null && combatPanel.activeInHierarchy;
        if (combat && !lastCombat && CameraController.instance != null) CameraController.instance.Shake(0.12f, 0.35f);
        lastCombat = combat;

        foreach (Unit unit in player.Units)
        {
            if (unit == null) continue;
            UnitStatus now = unit.UnitStatus;
            if (lastStatus.TryGetValue(unit, out UnitStatus before) && before != now)
            {
                if (now == UnitStatus.Clearing)
                {
                    GameFeel.PlaySfx(Sfx.Chop);
                    Float(unit.transform.position, "-20 tools  -  clearing", PolishUI.Wait);
                }
                else if (now == UnitStatus.Building)
                {
                    GameFeel.PlaySfx(Sfx.Chop, 1f, 0.8f);
                    Float(unit.transform.position, "-20 tools  -  building", PolishUI.Wait);
                }
                else if (before == UnitStatus.Clearing && now == UnitStatus.None)
                {
                    ShowToast("Forest cleared. The land is ready for a colony.", PolishUI.Good);
                    Float(unit.transform.position, "Forest cleared", PolishUI.Good);
                }
            }
            lastStatus[unit] = now;

            bool isMoving = unit.IsMoving;
            if (isMoving && !moving.Contains(unit))
            {
                moving.Add(unit);
                GameFeel.PlaySfx(unit.UnitType == UnitType.Naval ? Sfx.Sail : Sfx.Step, 0.8f);
            }
            else if (!isMoving && moving.Remove(unit))
            {
                if (unit.UnitType == UnitType.Land) GameFeel.PlaySfx(Sfx.Step, 0.6f, 0.85f);
            }
        }
    }

    private void CheckRightClick()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null) return;
        if (mouse.rightButton.wasReleasedThisFrame && gm.CanIssueMapOrders && gm.CurUnit != null
            && gm.CurUnit.Faction == gm.PlayerFaction && !PointerOverUi())
        {
            pendingUnit = gm.CurUnit;
            pendingFrom = gm.CurUnit.CurHex;
            pendingHex = HoveredHex();
            pendingFrames = 2;
        }
        if (pendingFrames < 0) return;
        if (pendingFrames-- > 0) return;
        pendingFrames = -1;

        Unit unit = pendingUnit;
        Hex hex = pendingHex;
        if (unit == null || hex == null || hex == pendingFrom || unit.CurHex != pendingFrom) return;
        if (unit.IsMoving) { GameFeel.PlaySfx(Sfx.Order); return; }
        if (gm.CurUnit != unit || !gm.CanIssueMapOrders) return; // a dialog or selection took over
        if (HexCalculator.CheckIfThisHexHasOtherFactionUnit(hex, gm.PlayerFaction) != null) return; // attack path
        if (hex.HasTown && hex.Town != null && hex.Town.Faction != gm.PlayerFaction) return;
        string reason = MoveFailure(unit, hex);
        if (reason == null) return;
        GameFeel.PlaySfx(Sfx.Error);
        Float(hex.transform.position, reason, PolishUI.Bad);
    }

    private string MoveFailure(Unit unit, Hex hex)
    {
        if (!gm.CheckIfHexIsAdjacent(unit.CurHex, hex)) return "One hex at a time";
        if (unit.MovePoint <= 0) return "No moves left: end the turn";
        if (hex.MoveCost > unit.MovePoint) return "Needs " + hex.MoveCost + " moves (has " + unit.MovePoint + ")";
        if (unit.UnitType == UnitType.Naval && hex.HexType != HexType.Ocean) return "Ships stay at sea";
        if (unit.UnitType == UnitType.Land && hex.HexType == HexType.Ocean) return "Needs a ship with free space";
        return null;
    }

    public void ShowToast(string message, Color accent)
    {
        Image card = PolishUI.Image(toastRoot, "Toast", PolishUI.Rounded, new Color(0.04f, 0.06f, 0.07f, 0.9f));
        Image stripe = PolishUI.Image(card.transform, "Accent", PolishUI.Rounded, accent);
        PolishUI.Place(stripe.rectTransform, new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0), new Vector2(8, 0));
        var text = PolishUI.Text(card.transform, "Text", message, 20, PolishUI.Paper, TextAlignmentOptions.Center);
        text.rectTransform.offsetMin = new Vector2(20, 4);
        text.rectTransform.offsetMax = new Vector2(-14, -4);
        var rect = card.rectTransform;
        PolishUI.Pin(rect, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(600, 50));
        var group = card.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        toasts.Add(new Toast { rect = rect, group = group, born = Time.unscaledTime, life = 3.2f });
        while (toasts.Count > 3) { Destroy(toasts[0].rect.gameObject); toasts.RemoveAt(0); }
    }

    private void AnimateToasts()
    {
        for (int i = toasts.Count - 1; i >= 0; i--)
        {
            Toast toast = toasts[i];
            float age = Time.unscaledTime - toast.born;
            if (age > toast.life || toast.rect == null)
            {
                if (toast.rect != null) Destroy(toast.rect.gameObject);
                toasts.RemoveAt(i);
                continue;
            }
            int slot = toasts.Count - 1 - i;
            float enter = PolishUI.EaseOutBack(age / 0.3f);
            float targetY = -slot * 58f;
            toast.rect.anchoredPosition = new Vector2(0, Mathf.Lerp(toast.rect.anchoredPosition.y, targetY, PolishUI.Damp(12f, Time.unscaledDeltaTime)));
            toast.rect.localScale = Vector3.one * Mathf.LerpUnclamped(0.85f, 1f, enter);
            toast.group.alpha = Mathf.Clamp01(age / 0.15f) * Mathf.Clamp01((toast.life - age) / 0.5f);
        }
    }

    private void ShowBanner(string title, string sub)
    {
        bannerTitle.text = title;
        bannerSub.text = sub;
        bannerStart = Time.unscaledTime;
    }

    private void AnimateBanner()
    {
        float age = Time.unscaledTime - bannerStart;
        const float life = 1.9f;
        if (age > life) { bannerGroup.alpha = 0; return; }
        bannerGroup.alpha = Mathf.Clamp01(age / 0.18f) * Mathf.Clamp01((life - age) / 0.45f);
        banner.localScale = Vector3.one * Mathf.LerpUnclamped(0.8f, 1f, PolishUI.EaseOutBack(age / 0.35f));
    }

    private void Float(Vector3 world, string message, Color color)
    {
        // A dark pill keeps the text legible on any terrain and over unit icons.
        PolishUI.PillText(root, "Float", message, 22, color, out Image pill);
        RectTransform rect = pill.rectTransform;
        rect.anchorMin = rect.anchorMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);
        var group = pill.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        floaters.Add(new Floater { rect = rect, group = group, world = world, worldSpace = true, born = Time.unscaledTime, life = 1.6f });
    }

    private void FloatUi(RectTransform anchor, string message, Color color)
    {
        var text = PolishUI.Text(root, "Float", message, 24, color, TextAlignmentOptions.Center);
        text.fontStyle = FontStyles.Bold;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        PolishUI.Pin(text.rectTransform, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(240, 36));
        Vector3 screen = RectTransformUtility.WorldToScreenPoint(null, anchor.position);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out Vector2 local);
        var group = text.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        floaters.Add(new Floater { rect = text.rectTransform, group = group, start = local + new Vector2(0, -36) + root.rect.size * 0.5f,
            worldSpace = false, born = Time.unscaledTime, life = 1.3f });
    }

    private void AnimateFloaters()
    {
        Camera cam = Camera.main;
        for (int i = floaters.Count - 1; i >= 0; i--)
        {
            Floater f = floaters[i];
            float age = Time.unscaledTime - f.born;
            if (age > f.life || f.rect == null)
            {
                if (f.rect != null) Destroy(f.rect.gameObject);
                floaters.RemoveAt(i);
                continue;
            }
            Vector2 basePos = f.start;
            if (f.worldSpace && cam != null)
            {
                Vector3 screen = cam.WorldToScreenPoint(f.world);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out Vector2 local);
                basePos = local + root.rect.size * 0.5f + new Vector2(0, 46);
            }
            float rise = PolishUI.EaseOutCubic(age / f.life) * (f.worldSpace ? 50f : -30f);
            f.rect.anchoredPosition = basePos + new Vector2(0, rise);
            f.rect.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1f, PolishUI.EaseOutBack(age / 0.25f));
            f.group.alpha = Mathf.Clamp01((f.life - age) / 0.45f);
        }
    }

    // ------------------------------------------------------------------ hex tooltip

    private void RefreshTooltip(bool modal)
    {
        Hex hex = null;
        if (!modal && gm.CanIssueMapOrders && Mouse.current != null && !PointerOverUi()) hex = HoveredHex();
        if (hex != null && !hex.Discovered) hex = null;
        if (hex != tipHex) { tipHex = hex; tipHoverStart = Time.unscaledTime; }
        bool show = hex != null && Time.unscaledTime - tipHoverStart > 0.35f;
        if (tip.gameObject.activeSelf != show) tip.gameObject.SetActive(show);
        if (!show) return;

        tipText.text = TooltipText(hex);
        tipText.ForceMeshUpdate();
        Vector2 size = tipText.GetRenderedValues(false);
        tip.sizeDelta = new Vector2(Mathf.Clamp(size.x + 30, 180, 420), size.y + 24);

        Vector2 mouse = Mouse.current.position.ReadValue();
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root, mouse, null, out Vector2 local);
        Vector2 pos = local + root.rect.size * 0.5f + new Vector2(22, -22);
        pos.x = Mathf.Min(pos.x, root.rect.width - tip.sizeDelta.x - 8);
        pos.y = Mathf.Max(pos.y, tip.sizeDelta.y + 8);
        tip.anchoredPosition = pos;
    }

    private string TooltipText(Hex hex)
    {
        string gold = PolishUI.Hex(PolishUI.Gold), dim = PolishUI.Hex(PolishUI.PaperDim);
        string s = "<b><color=#" + gold + ">" + hex.HexName + "</color></b>" + (hex.HasForest ? "  <color=#" + dim + ">with forest</color>" : "");
        s += "\n<color=#" + dim + ">Move cost</color> " + hex.MoveCost;
        if (hex.HasTown && hex.Town != null)
        {
            Faction owner = hex.Town.Faction;
            s += owner == gm.PlayerFaction ? "\nYour colony  -  click to open" : "\n" + owner.Nation + (owner.IsEuropean ? " colony" : " village");
        }
        Unit other = HexCalculator.CheckIfThisHexHasOtherFactionUnit(hex, gm.PlayerFaction);
        if (other != null && hex.Visible && other.UnitSprite != null && other.UnitSprite.gameObject.activeInHierarchy)
            s += "\n" + other.Faction.Nation + " " + other.UnitName + "  -  " + (other.Faction.AtPeaceWithPlayer ? "at peace" : "<color=#" + PolishUI.Hex(PolishUI.Bad) + ">at war</color>");

        Unit unit = gm.CurUnit;
        if (unit != null && unit.Faction == gm.PlayerFaction && unit.CurHex != null && hex != unit.CurHex
            && gm.CheckIfHexIsAdjacent(unit.CurHex, hex) && !unit.IsMoving)
        {
            if (other != null && other.Faction != gm.PlayerFaction)
                s += "\n<color=#" + PolishUI.Hex(PolishUI.Bad) + ">Right-click to attack</color>";
            else if (unit.CanMoveToHex(hex))
                s += "\n<color=#" + PolishUI.Hex(PolishUI.Good) + ">Right-click to move here</color>";
            else
            {
                string reason = MoveFailure(unit, hex);
                if (reason != null) s += "\n<color=#" + PolishUI.Hex(PolishUI.Bad) + ">" + reason + "</color>";
            }
        }
        return s;
    }

    private bool PointerOverUi()
    {
        if (EventSystem.current == null || Mouse.current == null) return false;
        var data = new PointerEventData(EventSystem.current) { position = Mouse.current.position.ReadValue() };
        uiHits.Clear();
        EventSystem.current.RaycastAll(data, uiHits);
        foreach (RaycastResult hit in uiHits)
            if (hit.module is GraphicRaycaster) return true;
        return false;
    }

    private static Hex HoveredHex()
    {
        Camera cam = Camera.main;
        if (cam == null || Mouse.current == null) return null;
        Vector2 mouse = Mouse.current.position.ReadValue();
        Vector3 world = cam.ScreenToWorldPoint(new Vector3(mouse.x, mouse.y, -cam.transform.position.z));
        foreach (Collider2D collider in Physics2D.OverlapPointAll(world))
        {
            Hex hex = collider.GetComponent<Hex>();
            if (hex != null) return hex;
        }
        return null;
    }

    // ------------------------------------------------------------------ colony and Europe hints

    private void AddManagementHints()
    {
        // Colony: the food readout and the ship's hold both reach into the row above the goods, so
        // the hint sits in the empty right-hand column under the colony map instead.
        Hint("TownPanel", "<b>Put colonists to work:</b> drag a colonist onto a land tile around the colony, then choose what to produce.\n" +
            "<b>Cargo:</b> drag goods between the warehouse row and the ship's hold.\n<b>Esc</b> closes.",
            new Vector2(0.662f, 0.168f), new Vector2(0.972f, 0.345f), true);
        Hint("EuropePanel", "<b>Sell:</b> drag cargo from the hold onto that good.   <b>Buy:</b> drag a good into the hold.   " +
            "<b>Sail:</b> drag a ship onto BOUND FOR COLONY.   Prices read <b>sell / buy</b>.   <b>Esc</b> closes.",
            new Vector2(0.02f, 0.152f), new Vector2(0.98f, 0.178f), false);
    }

    private void Hint(string panelName, string message, Vector2 anchorMin, Vector2 anchorMax, bool wrap)
    {
        RectTransform panel = FindObjectsByType<RectTransform>(FindObjectsInactive.Include)
            .FirstOrDefault(r => r.name == panelName && r.gameObject.scene == SceneManager.GetActiveScene());
        if (panel == null || panel.Find("Polish hint") != null) return;
        Image pill = PolishUI.Image(panel, "Polish hint", PolishUI.Rounded, new Color(0.03f, 0.05f, 0.06f, 0.82f));
        PolishUI.Place(pill.rectTransform, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
        var text = PolishUI.Text(pill.transform, "Text", message, 18, PolishUI.Paper,
            wrap ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center);
        text.enableAutoSizing = true;
        text.fontSizeMin = 11;
        text.fontSizeMax = 18;
        text.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        if (wrap) text.lineSpacing = 6;
        text.rectTransform.offsetMin = new Vector2(wrap ? 18 : 14, wrap ? 8 : 0);
        text.rectTransform.offsetMax = new Vector2(wrap ? -18 : -14, wrap ? -8 : 0);
    }
}
