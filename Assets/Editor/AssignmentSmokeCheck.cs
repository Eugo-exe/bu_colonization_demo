using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Opt-in real-scene smoke checks. Run from the menu or a Temp request file.</summary>
[InitializeOnLoad]
public static class AssignmentSmokeCheck
{
    private const string Folder = "Temp/AssignmentVerification/";
    private const string Active = "AssignmentSmokeCheck.Active";
    private static readonly List<string> passed = new List<string>();
    private static readonly List<string> failed = new List<string>();
    private static int stage;
    private static double deadline;
    private static double next;
    private static NavalUnit ship;
    private static LandUnit pioneer;
    private static Hex coast;
    private static Town town;

    [Serializable] private class Report
    {
        public string timestamp;
        public string scope;
        public string[] passed;
        public string[] failed;
    }

    static AssignmentSmokeCheck()
    {
        EditorApplication.update += Update;
        EditorApplication.playModeStateChanged += Changed;
    }

    [MenuItem("Colonization/Verify assignment integration")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().isDirty)
        {
            Debug.LogWarning("Assignment check left the unsaved scene untouched. Save it before running the check.");
            return;
        }
        Directory.CreateDirectory(Folder);
        SessionState.SetString("AssignmentSmokeCheck.ReturnScene", SceneManager.GetActiveScene().path);
        SessionState.SetInt("AssignmentSmokeCheck.OriginalNation", Settings.playerNationId);
        SessionState.SetBool(Active, true);
        EditorSceneManager.OpenScene("Assets/Scenes/Map01.unity");
        EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Focus();
        EditorApplication.isPlaying = true;
    }

    private static void Changed(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(Active, false)) return;
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            passed.Clear(); failed.Clear(); stage = 0;
            deadline = EditorApplication.timeSinceStartup + 110;
            next = EditorApplication.timeSinceStartup + 2;
            Application.runInBackground = true;
            Application.logMessageReceived += Log;
        }
        if (state == PlayModeStateChange.EnteredEditMode)
        {
            SessionState.SetBool(Active, false);
            Settings.playerNationId = SessionState.GetInt("AssignmentSmokeCheck.OriginalNation", 0);
            string previous = SessionState.GetString("AssignmentSmokeCheck.ReturnScene", "");
            if (!string.IsNullOrEmpty(previous) && File.Exists(previous)) EditorSceneManager.OpenScene(previous);
            if (Application.isBatchMode)
            {
                var result = JsonUtility.FromJson<Report>(File.ReadAllText(Folder + "playmode-report.json"));
                EditorApplication.Exit(result.failed.Length == 0 ? 0 : 1);
            }
        }
    }

    private static void Log(string message, string trace, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            failed.Add(type + ": " + message);
    }

    private static void Check(bool condition, string label)
    {
        (condition ? passed : failed).Add(label);
    }

    private static void DismissEvents()
    {
        foreach (Dialog dialog in UnityEngine.Object.FindObjectsByType<Dialog>(FindObjectsInactive.Include))
            dialog.gameObject.SetActive(false);
        foreach (string name in new[] { "NewLandPanel", "LandFirstTimePanel" })
        {
            Transform panel = Find(name);
            if (panel != null) panel.gameObject.SetActive(false);
        }
    }

    private static Transform Find(string name) => UnityEngine.Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include).FirstOrDefault(t => t.name == name);

    private static void Put(Unit unit, Hex hex)
    {
        if (unit.CurHex != null) unit.CurHex.UnitsInHex.Remove(unit);
        unit.SetupPosition(hex);
        unit.transform.position = hex.Pos;
        if (!hex.UnitsInHex.Contains(unit)) hex.UnitsInHex.Add(unit);
    }

    private static void Update()
    {
        if (!SessionState.GetBool(Active, false))
        {
            if (File.Exists(Folder + "run.request") && !EditorApplication.isCompiling && !EditorApplication.isUpdating)
            {
                File.Delete(Folder + "run.request");
                Run();
            }
            return;
        }
        if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup < next) return;
        if (EditorApplication.timeSinceStartup > deadline) { failed.Add("Play Mode scenario timed out"); Finish(); return; }
        try
        {
            var gm = GameManager.instance;
            var ui = UIManager.instance;
            if (stage == 0)
            {
                if (gm == null || gm.PlayerFaction == null || gm.AllHexes[0, 0] == null) return;
                DismissEvents();
                Check(gm.LandUnitData.Length == 27 && gm.LandUnitData.All(d => d != null && d.unitIcon != null), "All 27 occupation sprites load in Map01");
                Check(gm.HexData.All(d => d.terrainSprites.Length == 1 && d.terrainSprites[0] != null), "All 11 assignment terrain sprites load");
                Check(gm.NavalUnitData.All(d => d.shipIcon != null), "All six assignment ship sprites load");
                Check(gm.ProductData[0].icons.Length == 2 && gm.ProductData[0].icons.All(i => i != null), "Food and fish load as variants of resource zero");
                Check(gm.Factions.All(f => f.LeaderSprite != null && f.LeaderSprite.name == f.Nation.ToString()),
                    "All faction representatives match their own faction at runtime");
                Check(UnityEngine.Object.FindObjectsByType<Dialog>(FindObjectsInactive.Include)
                    .Where(d => d.name != "AIMoveDialog" && d.name != "CombatPanel")
                    .All(d => d.GetComponent<RectTransform>().rect.width > 1000),
                    "Dialogue layouts expand beyond the lecture's 100-pixel container");
                Check(gm.CanIssueMapOrders, "Map orders enabled after dismissing startup dialog");
                ship = gm.PlayerFaction.Units.OfType<NavalUnit>().First();
                foreach (Hex ocean in gm.AllHexes)
                {
                    if (ocean.HexType != HexType.Ocean || ocean.HasTown || ocean.UnitsInHex.Any(u => u.Faction != gm.PlayerFaction)) continue;
                    coast = HexCalculator.GetHexAround(gm.AllHexes, ocean).FirstOrDefault(h => h != null
                        && h.HexType != HexType.Ocean && h.HexType != HexType.Mountains && !h.HasTown
                        && h.UnitsInHex.Count == 0 && !gm.CheckIfAroundHexHasTown(h));
                    if (coast == null) continue;
                    Put(ship, ocean);
                    break;
                }
                if (coast == null) throw new InvalidOperationException("No empty coastal test fixture found");
                pioneer = ship.Passengers.FirstOrDefault(p => p.LandUnitType == LandUnitType.HardyPioneers);
                if (pioneer == null)
                {
                    pioneer = gm.GenerateHiddenLandUnit(2);
                    pioneer.BoardingShip(ship);
                }
                Put(pioneer, ship.CurHex);
                pioneer.gameObject.SetActive(true);
                gm.SelectPlayerUnit(pioneer);
                pioneer.MovePoint = 0;
                pioneer.PrepareMoveToHex(coast);
                Check(!pioneer.IsMoving && pioneer.TransportShip == ship && pioneer.UnitStatus == UnitStatus.OnBoard,
                    "Zero-movement passenger remains aboard on rejected landing");
                pioneer.MovePoint = 20;
                CameraController.instance.SnapCamera(ship.transform.position); // MoveCamera now glides
                Physics2D.SyncTransforms();
                var ev = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Right,
                    position = Camera.main.WorldToScreenPoint(coast.Pos) };
                var hits = new List<RaycastResult>();
                EventSystem.current.RaycastAll(ev, hits);
                Check(hits.Any(h => h.gameObject.GetComponent<Hex>() == coast), "Full-hex target is reached through the scene EventSystem");
                var hit = hits.FirstOrDefault(h => h.gameObject.GetComponent<Hex>() == coast || h.gameObject.GetComponentInParent<Unit>() != null);
                if (hit.gameObject != null) ExecuteEvents.ExecuteHierarchy(hit.gameObject, ev, ExecuteEvents.pointerClickHandler);
                Check(pioneer.IsMoving && pioneer.TransportShip == null, "Right-click routing starts landing and releases the transport");
                stage = 1;
                next = EditorApplication.timeSinceStartup + 2;
            }
            else if (stage == 1)
            {
                if (pioneer.IsMoving) return;
                DismissEvents();
                Check(pioneer.CurHex == coast, "Landing completes on the intended adjacent hex");
                coast.ClearForest();
                pioneer.ToolsNum = 100;
                pioneer.BuildSettlement();
                Check(pioneer.UnitStatus == UnitStatus.Building && pioneer.ToolsNum == 80, "Manual settlement order spends 20 tools");
                gm.CheckUnitBuildingSettlement(gm.PlayerFaction, pioneer);
                town = coast.Town;
                Check(town != null && town.Faction == gm.PlayerFaction, "Settlement order creates a player colony");
                gm.SetupCurrentTown(town);
                int icons = ui.AllUnitDrags.Count;
                int food = town.TotalYieldThisTurn[0];
                for (int i = 0; i < 3; i++) gm.SetupCurrentTown(town);
                Check(ui.AllUnitDrags.Count == icons, "Repeated town opens do not duplicate worker icons");
                Check(town.TotalYieldThisTurn[0] == food, "Repeated town opens do not multiply food production");
                Check(!gm.CanIssueMapOrders, "Town panel blocks world orders");
                ui.ToggleTownPanel(false);
                Check(pioneer.gameObject.activeSelf, "Idle worker returns to the map after closing town");
                ui.ToggleEuropePanel(true);
                Check(ui.InEurope && !gm.CanIssueMapOrders, "Europe panel opens and blocks world orders");
                ui.ToggleEuropePanel(false);
                Check(!ui.InEurope, "Europe panel closes cleanly");
                ship.Passengers.Clear(); ship.CargoList.Clear();
                var cargo = new Cargo(14, 80);
                Check(ship.AddCargo(0, cargo) == 0 && ship.CargoList[0].Quantity == 80, "Cargo loading creates an 80-unit stack");
                var more = new Cargo(14, 50);
                Check(ship.AddCargo(0, more) == 30 && ship.CargoList[0].Quantity == 100 && more.Quantity == 50,
                    "Cargo merging caps at 100 and returns the unaccepted 30");
                Check(ship.AddCargo(0, new Cargo(1, 20)) == 20 && ship.CargoList[0].ProductID == 14,
                    "Different goods cannot overwrite an occupied hold");
                for (int i = 1; i < ship.CargoHoldNum; i++) ship.Passengers.Add(pioneer);
                Check(ship.AddCargo(1, new Cargo(1, 20)) == 20, "Passengers reserve capacity against new cargo stacks");
                Find("Open field guide").GetComponent<Button>().onClick.Invoke();
                Check(AssignmentPresentation.GuideOpen && !gm.CanIssueMapOrders, "Field guide opens and blocks map input");
                ScreenCapture.CaptureScreenshot(Path.GetFullPath(Folder + "field-guide.png"));
                stage = 2;
                next = EditorApplication.timeSinceStartup + 1;
            }
            else if (stage == 2)
            {
                Find("Close").GetComponent<Button>().onClick.Invoke();
                Check(!AssignmentPresentation.GuideOpen, "Field guide closes");
                ScreenCapture.CaptureScreenshot(Path.GetFullPath(Folder + "map.png"));
                stage = 20;
                next = EditorApplication.timeSinceStartup + 1;
            }
            else if (stage == 20)
            {
                gm.SetupCurrentTown(town);
                Canvas.ForceUpdateCanvases();
                ScreenCapture.CaptureScreenshot(Path.GetFullPath(Folder + "town.png"));
                stage = 21;
                next = EditorApplication.timeSinceStartup + 2;
            }
            else if (stage == 21)
            {
                ui.ToggleTownPanel(false);
                ui.ToggleEuropePanel(true);
                Canvas.ForceUpdateCanvases();
                ScreenCapture.CaptureScreenshot(Path.GetFullPath(Folder + "europe.png"));
                stage = 22;
                next = EditorApplication.timeSinceStartup + 2;
            }
            else if (stage == 22)
            {
                ui.ToggleEuropePanel(false);
                stage = 3;
            }
            else if (stage == 3)
            {
                SceneManager.LoadScene("MainMenu");
                stage = 4;
                next = EditorApplication.timeSinceStartup + 2;
            }
            else if (stage == 4)
            {
                Check(Find("NewGameButton") != null, "Main menu loads with a live New Voyage button");
                Check(Find("Assignment background") != null && Find("Assignment background").GetComponent<Image>().sprite.name == "departure-splash-background",
                    "Main menu uses the retained assignment harbor painting");
                ScreenCapture.CaptureScreenshot(Path.GetFullPath(Folder + "main-menu.png"));
                stage = 5;
                next = EditorApplication.timeSinceStartup + 1;
            }
            else if (stage == 5)
            {
                Find("NewGameButton").GetComponent<Button>().onClick.Invoke();
                stage = 6;
                next = EditorApplication.timeSinceStartup + 2;
            }
            else if (stage == 6)
            {
                Check(SceneManager.GetActiveScene().name == "SelectNation", "New Voyage loads faction selection through its real button callback");
                var selection = UnityEngine.Object.FindAnyObjectByType<SelectNation>();
                Check(selection != null, "Faction selection controller is present");
                var choices = UnityEngine.Object.FindObjectsByType<Toggle>(FindObjectsInactive.Include);
                Check(choices.Count(t => t.gameObject.activeInHierarchy) == 5, "All five nation choices remain visible after replacing the artwork");
                Toggle france = choices.First(t => t.GetComponentsInChildren<TMP_Text>(true).Any(label => label.text.Trim() == "France"));
                france.isOn = true;
                Check(Settings.playerNationId == 1, "The France portrait card still invokes the real nation-selection callback");
                Check(choices.All(t => t.GetComponentsInChildren<Image>(true).First(i => i.name == "LeaderImage").sprite.name
                    == t.GetComponentsInChildren<TMP_Text>(true).First(label => label.name.StartsWith("NationText")).text.Trim()),
                    "Choosing a nation does not replace another card's portrait");
                ScreenCapture.CaptureScreenshot(Path.GetFullPath(Folder + "nation-selection.png"));
                stage = 7;
                next = EditorApplication.timeSinceStartup + 2;
            }
            else if (stage == 7)
            {
                UnityEngine.Object.FindAnyObjectByType<SelectNation>().ShowKingsCommand();
                Check(Find("Assignment commissioner").GetComponent<Image>().sprite.name == "France",
                    "Commission portrait follows the selected nation");
                ScreenCapture.CaptureScreenshot(Path.GetFullPath(Folder + "commission.png"));
                stage = 8;
                next = EditorApplication.timeSinceStartup + 2;
            }
            else if (stage == 8)
            {
                Finish();
            }
        }
        catch (Exception ex) { failed.Add(ex.ToString()); Finish(); }
    }

    private static void Finish()
    {
        Application.logMessageReceived -= Log;
        Directory.CreateDirectory(Folder);
        var report = new Report { timestamp = DateTime.UtcNow.ToString("O"),
            scope = "Real Unity Play Mode scenes and EventSystem callbacks. Native hardware input is not simulated.",
            passed = passed.ToArray(), failed = failed.ToArray() };
        File.WriteAllText(Folder + "playmode-report.json", JsonUtility.ToJson(report, true));
        Debug.Log($"Assignment smoke check: {passed.Count} passed, {failed.Count} failed. Report: {Folder}playmode-report.json");
        EditorApplication.isPlaying = false;
    }
}
