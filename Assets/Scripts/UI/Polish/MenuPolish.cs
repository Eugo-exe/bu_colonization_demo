using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Front-end polish for MainMenu and SelectNation: clearer copy, idle motion and a visible
/// nation choice. Runs after AssignmentPresentation has laid out the scene.</summary>
[DefaultExecutionOrder(200)]
public class MenuPolish : MonoBehaviour
{
    private RectTransform title;
    private Toggle[] nationCards = new Toggle[0];
    private int[] cardNations = new int[0];
    private Image[] glows = new Image[0];

    private IEnumerator Start()
    {
        yield return null; // let AssignmentPresentation.Start finish its layout first
        string scene = gameObject.scene.name;
        if (scene == "MainMenu") PolishMainMenu();
        else if (scene == "SelectNation") PolishSelectNation();
    }

    private static Transform FindNamed(string name) => FindObjectsByType<RectTransform>(FindObjectsInactive.Include)
        .FirstOrDefault(t => t.name == name && t.gameObject.scene == SceneManager.GetActiveScene());

    private void PolishMainMenu()
    {
        Transform menu = FindNamed("MenuPanel");
        Transform name = FindNamed("NameText (TMP)");
        if (name != null) title = (RectTransform)name;
        Transform subtitle = menu != null ? menu.Find("Voyage subtitle") : null;
        if (subtitle != null)
        {
            TMP_Text text = subtitle.GetComponentInChildren<TMP_Text>(true);
            if (text != null)
            {
                text.text = "A NEW WORLD AWAITS";
                text.characterSpacing = 6f;
                text.color = new Color(0.45f, 0.29f, 0.12f);
            }
        }
        if (menu != null && menu.Find("Menu footer") == null)
        {
            var footer = PolishUI.Rect(menu, "Menu footer");
            PolishUI.Place(footer, new Vector2(0.10f, 0.05f), new Vector2(0.90f, 0.17f), Vector2.zero, Vector2.zero);
            var text = PolishUI.Text(footer, "Text", "Sail west, found colonies and trade with Europe.\n<size=80%>Press <b>F1</b> at any time for the Field Guide.</size>",
                20, new Color(0.30f, 0.20f, 0.10f), TextAlignmentOptions.Center);
            text.enableAutoSizing = true;
            text.fontSizeMin = 14;
            text.fontSizeMax = 20;
        }
    }

    private void PolishSelectNation()
    {
        Transform frame = FindNamed("FramePanel");
        if (frame != null && frame.Find("Choose hint") == null)
        {
            Image pill = PolishUI.Image(frame, "Choose hint", PolishUI.Rounded, new Color(0.05f, 0.08f, 0.09f, 0.78f));
            PolishUI.Place(pill.rectTransform, new Vector2(0.24f, 0.805f), new Vector2(0.76f, 0.848f), Vector2.zero, Vector2.zero);
            var text = PolishUI.Text(pill.transform, "Text", "Choose the crown you will sail for, then press <b>START GAME</b>.",
                24, PolishUI.Paper, TextAlignmentOptions.Center);
            text.enableAutoSizing = true;
            text.fontSizeMin = 14;
            text.fontSizeMax = 24;
            text.rectTransform.offsetMin = new Vector2(16, 2);
            text.rectTransform.offsetMax = new Vector2(-16, -2);
        }
        foreach (Button button in FindObjectsByType<Button>(FindObjectsInactive.Include))
        {
            if (button.gameObject.scene != gameObject.scene) continue;
            if (button.name != "StartGameButton" && button.name != "BackButton") continue;
            foreach (TMP_Text label in button.GetComponentsInChildren<TMP_Text>(true))
                label.text = button.name == "StartGameButton" ? "START GAME" : "BACK";
            // The lecture scene ships BACK with no click handler; it returns to the title screen
            // (Manual, Week 8: MainMenu -> SelectNation). The chosen nation stays in Settings.
            if (button.name == "BackButton" && button.onClick.GetPersistentEventCount() == 0)
                button.onClick.AddListener(() => SceneManager.LoadScene("MainMenu"));
        }

        nationCards = FindObjectsByType<Toggle>(FindObjectsInactive.Include)
            .Where(t => t.gameObject.scene == gameObject.scene)
            .OrderBy(t => t.transform.GetSiblingIndex()).ToArray();
        glows = new Image[nationCards.Length];
        cardNations = new int[nationCards.Length];
        for (int i = 0; i < nationCards.Length; i++)
        {
            Transform existing = nationCards[i].transform.Find("Selection glow");
            Image glow = existing != null ? existing.GetComponent<Image>()
                : PolishUI.Image(nationCards[i].transform, "Selection glow", PolishUI.Rounded, PolishUI.Gold);
            PolishUI.Stretch(glow.rectTransform, -9f);
            glow.transform.SetAsFirstSibling();
            glows[i] = glow;

            TMP_Text label = nationCards[i].GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t => t.name.StartsWith("NationText"));
            cardNations[i] = label != null && System.Enum.TryParse(label.text.Trim(), out Nation nation) ? (int)nation : -1;
        }

        // The lecture scene always starts with England's card ticked, even after returning from the
        // map with another nation chosen. Tick the chosen nation through its own callback once.
        int wanted = Mathf.Clamp(Settings.playerNationId, 0, 4);
        for (int i = 0; i < nationCards.Length; i++)
            if (cardNations[i] == wanted && !nationCards[i].isOn) nationCards[i].isOn = true;
    }

    /// <summary>The cards' ToggleGroup lives on the "Scroll View" that the assignment layout hides, so
    /// the toggles are no longer exclusive. Keep exactly one card ticked: the nation in Settings,
    /// which the cards' own SelectEuropeNation callback sets. Visual state only, no callbacks.</summary>
    private void SyncTickedCard()
    {
        int chosen = Settings.playerNationId;
        for (int i = 0; i < nationCards.Length && i < cardNations.Length; i++)
        {
            if (nationCards[i] == null || cardNations[i] < 0) continue;
            bool on = cardNations[i] == chosen;
            if (nationCards[i].isOn != on) nationCards[i].SetIsOnWithoutNotify(on);
        }
    }

    private void Update()
    {
        if (title != null)
        {
            float s = 1f + Mathf.Sin(Time.unscaledTime * 1.6f) * 0.012f;
            title.localScale = new Vector3(s, s, 1f);
        }
        SyncTickedCard();
        for (int i = 0; i < nationCards.Length && i < glows.Length; i++)
        {
            if (glows[i] == null || nationCards[i] == null) continue;
            bool on = nationCards[i].isOn;
            float pulse = 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 3.2f);
            Color c = PolishUI.Gold;
            c.a = Mathf.Lerp(glows[i].color.a, on ? pulse : 0f, PolishUI.Damp(14f, Time.unscaledDeltaTime));
            glows[i].color = c;
        }
    }
}
