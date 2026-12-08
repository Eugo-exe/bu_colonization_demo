using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Onboarding: a "next step" tracker that follows the Manual's opening (sail west, Land Ho,
/// first landfall, first colony, put colonists to work, trade with Europe) and a world pointer
/// that shows where to click.</summary>
public partial class MapHud
{
    private struct Step
    {
        public string title;
        public string body;
        public Step(string title, string body) { this.title = title; this.body = body; }
    }

    private static readonly Step[] Steps =
    {
        new Step("Find the New World",
            "Your ship waits at sea. Land lies to the <b>west</b> (left).\n<b>Right-click</b> a green hex next to the ship to sail. The number on a hex is its move cost."),
        new Step("Go ashore",
            "Sail until the ship is next to land. Press <b>Tab</b> (or NEXT UNIT) to pick a colonist on board, then <b>right-click</b> a land hex beside the ship."),
        new Step("Found your first colony",
            "Select the <b>Hardy Pioneers</b> on open land and press <b>BUILD COLONY (B)</b>. In forest, <b>CLEAR FOREST (P)</b> first. Each costs 20 tools and finishes when you <b>end the turn</b>. A colony can't touch another settlement."),
        new Step("Put colonists to work",
            "Open your colony: <b>click it</b>, or press <b>Enter</b> while standing in it. Drag a colonist onto a land tile around the colony, then choose what to produce."),
        new Step("Trade with Europe",
            "The King wants <b>Sugar, Tobacco and Cotton</b>. Load goods onto a ship in your colony, sail <b>east</b> to the edge of the map and choose to sail for Europe. Press <b>E</b> to visit your home port."),
    };

    private RectTransform objective;
    private TMP_Text objHeader, objTitle, objBody, objHint;
    private Button objToggle;
    private readonly List<Image> objDots = new List<Image>();
    private readonly bool[] stepDone = new bool[5];
    private int shownStep = -1;
    private bool objCollapsed;
    private float objPop = -10f;

    private RectTransform pointer;
    private Image pointerArrow;
    private TMP_Text pointerText;
    private Image pointerPill;
    private CanvasGroup pointerGroup;

    private void BuildObjective()
    {
        Image card = PolishUI.Card(root, "Next step");
        objective = card.rectTransform;
        objective.anchorMin = objective.anchorMax = new Vector2(0, 1);
        objective.pivot = new Vector2(0, 1);
        objective.anchoredPosition = new Vector2(16, -80);
        objective.sizeDelta = new Vector2(500, 200);
        card.transform.Find("Fill").gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        var layout = card.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(20, 20, 14, 16);
        layout.spacing = 6;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        var fit = card.gameObject.AddComponent<ContentSizeFitter>();
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var header = PolishUI.Rect(objective, "Header");
        header.gameObject.AddComponent<LayoutElement>().preferredHeight = 26;
        objHeader = PolishUI.Text(header, "Label", "", 15, new Color(0.95f, 0.80f, 0.47f, 0.8f));
        objHeader.fontStyle = FontStyles.Bold;
        objHeader.characterSpacing = 4;
        objToggle = PolishUI.Button(header, "Collapse", "-", ToggleObjective, false, 20);
        PolishUI.Pin((RectTransform)objToggle.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(34, 26));

        objTitle = PolishUI.Text(objective, "Title", "", 25, PolishUI.Gold);
        objTitle.fontStyle = FontStyles.Bold;
        objBody = PolishUI.Text(objective, "Body", "", 18, PolishUI.Paper);
        objBody.lineSpacing = 4;
        objHint = PolishUI.Text(objective, "Live hint", "", 17, PolishUI.Wait);
        objHint.fontStyle = FontStyles.Italic;

        var dots = PolishUI.Rect(objective, "Progress");
        dots.gameObject.AddComponent<LayoutElement>().preferredHeight = 12;
        for (int i = 0; i < Steps.Length; i++)
        {
            Image dot = PolishUI.Image(dots, "Dot", PolishUI.Rounded, Color.white);
            dot.rectTransform.anchorMin = new Vector2(i / (float)Steps.Length, 0);
            dot.rectTransform.anchorMax = new Vector2((i + 1) / (float)Steps.Length, 1);
            dot.rectTransform.offsetMin = new Vector2(i == 0 ? 0 : 3, 2);
            dot.rectTransform.offsetMax = new Vector2(i == Steps.Length - 1 ? 0 : -3, -2);
            objDots.Add(dot);
        }
    }

    private void ToggleObjective()
    {
        objCollapsed = !objCollapsed;
        PolishUI.SetLabel(objToggle, objCollapsed ? "+" : "-");
        objTitle.gameObject.SetActive(!objCollapsed);
        objBody.gameObject.SetActive(!objCollapsed);
        objHint.gameObject.SetActive(!objCollapsed && objHint.text.Length > 0);
        objective.Find("Progress").gameObject.SetActive(!objCollapsed);
    }

    private void RefreshObjective()
    {
        Faction player = gm.PlayerFaction;
        bool hasTown = player.Towns.Count > 0;
        if (gm.FoundNewLand || gm.FirstTimeMakeLandfall || hasTown) stepDone[0] = true;
        if (gm.FirstTimeMakeLandfall || hasTown) stepDone[1] = true;
        if (hasTown) stepDone[2] = true;
        if (player.Units.Any(u => u != null && u.UnitStatus == UnitStatus.WorkInField)) stepDone[3] = true;
        EuropeManager europe = EuropeManager.instance;
        if (europe != null && (europe.ShipsToEurope.Count > 0 || europe.ShipsInEurope.Count > 0 || europe.ShipsFromEurope.Count > 0))
            stepDone[4] = true;

        int step = System.Array.IndexOf(stepDone, false);
        // A step can finish behind a story panel, a dialog, the colony or Europe screen, or during
        // the other nations' turn. Hold the "Done" toast and the next step until the map is back.
        if (step != shownStep && (shownStep < 0 || gm.CanIssueMapOrders))
        {
            if (shownStep >= 0)
            {
                string finished = shownStep < Steps.Length ? Steps[shownStep].title : "";
                ShowToast("Done: " + finished, PolishUI.Good);
                GameFeel.PlaySfx(Sfx.Select, 1f, 1.25f);
                objPop = Time.unscaledTime;
            }
            shownStep = step;
            if (step < 0)
            {
                objHeader.text = "COMMISSION UNDER WAY";
                objTitle.text = "Grow your colonies";
                objBody.text = "Keep colonists working, ship goods to Europe and watch prices change. Press <b>F1</b> for the Field Guide.";
            }
            else
            {
                objHeader.text = "NEXT STEP  " + (step + 1) + " / " + Steps.Length;
                objTitle.text = Steps[step].title;
                objBody.text = Steps[step].body;
            }
        }

        step = shownStep;
        string hint = step < 0 ? "" : LiveHint(step);
        if (objHint.text != hint) objHint.text = hint;
        bool hintVisible = !objCollapsed && hint.Length > 0;
        if (objHint.gameObject.activeSelf != hintVisible) objHint.gameObject.SetActive(hintVisible);

        for (int i = 0; i < objDots.Count; i++)
        {
            Color c = stepDone[i] ? PolishUI.Good : i == step ? PolishUI.Gold : new Color(1, 1, 1, 0.16f);
            if (i == step) c.a = 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 4f);
            objDots[i].color = c;
        }
        float p = (Time.unscaledTime - objPop) / 0.35f;
        objective.localScale = Vector3.one * (p < 1f ? Mathf.LerpUnclamped(1.06f, 1f, PolishUI.EaseOutCubic(p)) : 1f);
    }

    private string LiveHint(int step)
    {
        if (!gm.PlayerTurn) return "";
        Unit unit = gm.CurUnit;
        Faction player = gm.PlayerFaction;
        switch (step)
        {
            case 0:
                if (unit != null && unit.Faction == player && unit.MovePoint <= 0) return "Out of moves for this year. Press END TURN to sail on.";
                return "";
            case 1:
                NavalUnit coastShip = player.Units.OfType<NavalUnit>()
                    .FirstOrDefault(s => s.CurHex != null && s.Passengers.Count > 0 && gm.CheckIfHexAroundHasLand(s.CurHex));
                if (coastShip == null) return unit != null && unit.MovePoint <= 0 ? "Out of moves. Press END TURN, then keep sailing west." : "Keep sailing west until you reach the coast.";
                if (unit is LandUnit passenger && passenger.UnitStatus == UnitStatus.OnBoard)
                    return passenger.MovePoint > 0 ? "Now right-click a land hex next to the ship." : "This colonist is out of moves. End the turn first.";
                return "The coast is right here! Press Tab to pick a colonist.";
            case 2:
                LandUnit pioneer = player.Units.OfType<LandUnit>().FirstOrDefault(l => l.LandUnitType == LandUnitType.HardyPioneers);
                if (pioneer == null) return "";
                if (pioneer.UnitStatus == UnitStatus.Building) return "Your pioneers are building. Press END TURN to finish the colony.";
                if (pioneer.UnitStatus == UnitStatus.Clearing) return "Clearing the forest. Press END TURN, then BUILD COLONY.";
                if (pioneer.UnitStatus == UnitStatus.OnBoard) return "The pioneers are still aboard. Press Tab to select them and go ashore.";
                if (unit != pioneer) return "Press Tab until the Hardy Pioneers are selected.";
                return "";
            case 3:
                return "Tip: each worked tile adds food or goods every turn.";
            default:
                return "";
        }
    }

    // ------------------------------------------------------------------ world pointer

    private void BuildPointer()
    {
        pointer = PolishUI.Rect(root, "Guide pointer");
        pointer.anchorMin = pointer.anchorMax = Vector2.zero;
        pointer.sizeDelta = new Vector2(220, 120);
        pointerGroup = pointer.gameObject.AddComponent<CanvasGroup>();
        pointerGroup.blocksRaycasts = false;
        pointerGroup.alpha = 0;
        Image shadow = PolishUI.Image(pointer, "Glow", PolishUI.SoftGlow, new Color(0, 0, 0, 0.35f));
        PolishUI.Pin(shadow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(110, 110));
        pointerArrow = PolishUI.Image(pointer, "Arrow", PolishUI.Arrow, PolishUI.Gold);
        PolishUI.Pin(pointerArrow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64, 64));
        pointerText = PolishUI.PillText(pointer, "Label", "", 20, PolishUI.Gold, out pointerPill);
    }

    private void RefreshPointer()
    {
        bool show = TryGetPointer(out Vector3 world, out Vector2 dir, out string label);
        pointerGroup.alpha = Mathf.MoveTowards(pointerGroup.alpha, show ? 1f : 0f, Time.unscaledDeltaTime * 5f);
        if (!show) return;
        Camera cam = Camera.main;
        if (cam == null) return;
        Vector3 screen = cam.WorldToScreenPoint(world);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out Vector2 local);
        Vector2 target = local + root.rect.size * 0.5f;
        float bob = Mathf.Sin(Time.unscaledTime * 5f) * 10f;
        // Sit just before the target, nudging toward it.
        Vector2 arrowPos = target - dir * (58f + bob);
        pointer.anchoredPosition = arrowPos;
        pointerArrow.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        if (pointerText.text != label)
        {
            pointerText.text = label;
            PolishUI.FitPill(pointerPill.rectTransform, pointerText);
        }
        // The label rides above the arrow, leaning toward the target, so it never sits on the unit.
        pointerPill.rectTransform.anchoredPosition = Mathf.Abs(dir.x) > 0.5f ? new Vector2(dir.x * 40f, 50f) : -dir * 56f;
    }

    private bool TryGetPointer(out Vector3 world, out Vector2 dir, out string label)
    {
        world = Vector3.zero; dir = Vector2.right; label = "";
        if (!gm.CanIssueMapOrders || objCollapsed) return false;
        Faction player = gm.PlayerFaction;
        Unit unit = gm.CurUnit;
        switch (shownStep)
        {
            case 0:
                if (unit is NavalUnit ship && ship.Faction == player && !ship.IsMoving && ship.MovePoint > 0)
                {
                    // Aim at the hex to the west itself: that is the one to right-click.
                    Hex west = ship.CurHex != null ? HexCalculator.FindHexByDir(ship.CurHex, HexDirection.Left, gm.AllHexes) : null;
                    world = west != null ? west.transform.position : ship.transform.position + new Vector3(-gm.HexCellSize.x, 0, 0);
                    dir = Vector2.left;
                    label = "SAIL WEST";
                    return true;
                }
                return false;
            case 1:
                NavalUnit coastShip = player.Units.OfType<NavalUnit>()
                    .FirstOrDefault(s => s.CurHex != null && !s.IsMoving && s.Passengers.Count > 0 && gm.CheckIfHexAroundHasLand(s.CurHex));
                if (coastShip == null) return false;
                Hex shore = HexCalculator.GetHexAround(gm.AllHexes, coastShip.CurHex)
                    .Where(h => h != null && h.HexType != HexType.Ocean && h.Discovered)
                    .OrderBy(h => h.MoveCost).FirstOrDefault();
                if (shore == null) return false;
                bool passengerReady = unit is LandUnit l && l.UnitStatus == UnitStatus.OnBoard && l.TransportShip == coastShip;
                world = shore.transform.position;
                dir = Vector2.down;
                label = passengerReady ? "RIGHT-CLICK TO LAND" : "PRESS TAB, THEN LAND HERE";
                return true;
            case 3:
                Town town = player.Towns.FirstOrDefault();
                if (town == null) return false;
                world = town.transform.position;
                dir = Vector2.down;
                label = "CLICK TO OPEN COLONY";
                return true;
            default:
                return false;
        }
    }
}
