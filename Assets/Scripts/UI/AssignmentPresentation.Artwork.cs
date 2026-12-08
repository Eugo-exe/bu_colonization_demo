using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public partial class AssignmentPresentation
{
    // Used by the authoring command as well as Play Mode. Reapplying must not duplicate layers.
    public void ApplySceneArtwork()
    {
        foreach (CanvasScaler scaler in FindObjectsByType<CanvasScaler>(FindObjectsInactive.Include)
            .Where(c => c.gameObject.scene == gameObject.scene))
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }
        string scene = gameObject.scene.name;
        if (scene == "MainMenu") StyleMenu();
        if (scene == "SelectNation") StyleNationSelection();
        if (scene == "Map01")
        {
            foreach (Dialog dialog in FindObjectsByType<Dialog>(FindObjectsInactive.Include)
                .Where(d => d.gameObject.scene == gameObject.scene)) StyleDialog(dialog);
            foreach (string name in new[] { "EuropePanel", "TownPanel" })
            {
                Transform panel = FindNamed(name);
                if (panel == null) continue;
                Image image = panel.GetComponent<Image>();
                image.sprite = Art("Backgrounds/" + (name == "EuropePanel" ? "europe-harbor-background" : "frontier-background"));
                image.type = Image.Type.Simple;
                image.color = Color.white;
                image.preserveAspect = false;
                Image shade = ChildPainting(panel, "Assignment management shade", null);
                shade.color = new Color(0.025f, 0.045f, 0.055f, 0.37f);
                shade.transform.SetAsFirstSibling();
            }
            ThemeManagementPanels();
            LayoutManagementContents();
            foreach (string name in new[] { "NewLandPanel", "LandFirstTimePanel" })
            {
                Transform panel = FindNamed(name);
                if (panel != null) StyleStoryPanel(panel, "frontier-background");
            }
        }
        ThemeButtons();
    }

    private void StyleNationSelection()
    {
        SetBackground("departure-splash-background");
        foreach (string name in new[] { "LeftPanel", "RightPanel" })
        {
            Transform ornament = FindNamed(name);
            if (ornament != null) ornament.gameObject.SetActive(false);
        }
        Transform frame = FindNamed("FramePanel");
        Place((RectTransform)frame, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f));
        frame.GetComponent<Image>().color = Color.clear;
        Transform cards = FindNamed("ChooseNationPanel");
        Place((RectTransform)cards, new Vector2(0.015f, 0.20f), new Vector2(0.985f, 0.80f));
        cards.GetComponent<Image>().color = Color.clear;
        var toggles = frame.GetComponentsInChildren<Toggle>(true).OrderBy(t => t.transform.GetSiblingIndex()).ToArray();
        var portraits = Resources.LoadAll<Sprite>("Assignment/Characters/faction-envoys").ToDictionary(s => s.name);
        for (int i = 0; i < toggles.Length; i++)
        {
            Toggle toggle = toggles[i];
            TMP_Text name = toggle.GetComponentsInChildren<TMP_Text>(true).First(t => t.name.StartsWith("NationText"));
            string nation = name.text.Trim();
            toggle.transform.SetParent(cards, false);
            Place((RectTransform)toggle.transform, new Vector2(i * 0.2f + 0.008f, 0), new Vector2((i + 1) * 0.2f - 0.008f, 1));
            Image background = toggle.transform.Find("Background").GetComponent<Image>();
            background.sprite = Art("Panels/menu-board-blank");
            background.type = Image.Type.Simple;
            Place(background.rectTransform, Vector2.zero, Vector2.one);
            Image selected = background.transform.Find("Checkmark").GetComponent<Image>();
            selected.sprite = Art("Panels/button-primary");
            selected.color = new Color(1f, 0.87f, 0.53f, 0.32f);
            Place(selected.rectTransform, Vector2.zero, Vector2.one);
            foreach (Image image in toggle.GetComponentsInChildren<Image>(true))
            {
                if (image.name == "LeaderImage")
                {
                    image.sprite = portraits[nation];
                    image.preserveAspect = true;
                    image.raycastTarget = false;
                    Place(image.rectTransform, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.68f));
                }
                if (image.name == "FlagImage")
                {
                    image.preserveAspect = true;
                    image.raycastTarget = false;
                    Place(image.rectTransform, new Vector2(0.30f, 0.70f), new Vector2(0.70f, 0.84f));
                }
            }
            Place(name.rectTransform, new Vector2(0.04f, 0.85f), new Vector2(0.96f, 0.97f));
            name.fontSize = 32;
            name.enableAutoSizing = true;
            name.fontSizeMin = 22;
            name.fontSizeMax = 32;
        }
        Transform scrollView = cards.Find("Scroll View");
        if (scrollView != null) scrollView.gameObject.SetActive(false);
        foreach (string name in new[] { "LeaderPanel", "NationAttributesPanel" })
        {
            Transform panel = frame.Find(name);
            if (panel != null) panel.gameObject.SetActive(false);
        }
        Transform header = frame.Find("TitlePanel");
        if (header != null)
        {
            Place((RectTransform)header, new Vector2(0.06f, 0.85f), new Vector2(0.94f, 0.98f));
            header.GetComponent<Image>().sprite = Art("Panels/button-primary");
            foreach (TMP_Text text in header.GetComponentsInChildren<TMP_Text>(true))
            { text.text = "CHOOSE YOUR EXPEDITION"; text.color = paper; text.fontSize = 40; }
        }
        Transform chooseTitle = FindNamed("ChooseText (TMP)");
        if (chooseTitle != null) chooseTitle.gameObject.SetActive(false);
        Transform footer = FindNamed("DownPanel");
        Place((RectTransform)footer, new Vector2(0.08f, 0.09f), new Vector2(0.92f, 0.17f));
        footer.GetComponent<Image>().color = Color.clear;
        Place((RectTransform)FindNamed("BackButton"), new Vector2(0, 0.12f), new Vector2(0.2f, 0.88f));
        Place((RectTransform)FindNamed("StartGameButton"), new Vector2(0.72f, 0.12f), new Vector2(1, 0.88f));
        foreach (TMP_Text text in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include)
            .Where(t => t.gameObject.scene == gameObject.scene))
        {
            if (text.name.StartsWith("NationText"))
            {
                text.color = paper;
                text.alignment = TextAlignmentOptions.Center;
            }
            else if (text.transform.parent.name != "TitlePanel") text.color = ink;
            text.raycastTarget = false;
        }
        var portrait = FindNamed("LeaderImage");
        if (portrait != null) portrait.GetComponent<Image>().preserveAspect = true;
        foreach (string name in new[] { "KingsCommandPanel", "PrepareToLeavePanel", "LeftThePortPanel" })
        {
            Transform panel = FindNamed(name);
            if (panel != null) StyleStoryPanel(panel, name == "LeftThePortPanel" ? "departure-splash-background" : "europe-harbor-background");
        }
        RefreshSelectionCommission(Mathf.Clamp(Settings.playerNationId, 0, 4));
    }

    private void StyleStoryPanel(Transform panel, string painting)
    {
        RectTransform container = panel.parent as RectTransform;
        if (container != null && container.GetComponent<Canvas>() == null && container.rect.width <= 200)
            Place(container, Vector2.zero, Vector2.one);
        Place((RectTransform)panel, Vector2.zero, Vector2.one);
        Image root = panel.GetComponent<Image>();
        if (root != null)
        {
            root.sprite = Art("Backgrounds/" + painting);
            root.color = Color.white;
            root.type = Image.Type.Simple;
            root.preserveAspect = false;
        }
        foreach (Image image in panel.GetComponentsInChildren<Image>(true))
        {
            if (image == root || image.GetComponent<Button>() != null) continue;
            if (image.name == "Image")
            {
                image.sprite = Art("Backgrounds/" + painting);
                image.gameObject.SetActive(false);
            }
        }
        Transform existing = panel.Find("Assignment story board");
        Image board = existing == null ? Picture(panel, "Assignment story board", Art("Panels/menu-board-blank")) : existing.GetComponent<Image>();
        Place(board.rectTransform, new Vector2(0.55f, 0.14f), new Vector2(0.95f, 0.87f));
        board.preserveAspect = false;
        board.transform.SetAsFirstSibling();
        bool newLand = panel.name == "NewLandPanel", landfall = panel.name == "LandFirstTimePanel";
        string title = panel.name == "KingsCommandPanel" ? "A NEW COMMISSION" : panel.name == "PrepareToLeavePanel" ? "PREPARE TO DEPART"
            : panel.name == "LeftThePortPanel" ? "THE VOYAGE BEGINS" : newLand ? "LAND HO!" : landfall ? "THE NEW WORLD" : "LAND ON THE HORIZON";
        // The two Manual event lines ("Sir, we have found a new land!" / "Land on the new world for the
        // first time!") lead the body; the second sentence tells the player what to do next.
        string body = panel.name == "KingsCommandPanel" ? "You have been entrusted with an expedition. Explore, establish settlements and bring goods home through trade."
            : panel.name == "PrepareToLeavePanel" ? "Your ship and passengers are ready at the home port. Chart a course, find a coast and choose where your colony will begin."
            : panel.name == "LeftThePortPanel" ? "Leave the home port and sail west into the unknown. Find a coast and choose where your first colony will stand."
            : newLand ? "Sir, we have found a new land!\n<size=80%>Select a colonist with Tab, then right-click a land hex next to the ship to go ashore.</size>"
            : landfall ? "Land on the New World for the first time!\n<size=80%>Next: move the Hardy Pioneers onto open land and build a colony (B).</size>"
            : "A new coast is within reach. Select a passenger with Tab, then right click an adjacent land hex to make landfall.";
        StoryText(panel, "Assignment story title", title, new Vector2(0.595f, 0.63f), new Vector2(0.905f, 0.77f), 40);
        StoryText(panel, "Assignment story body", body, new Vector2(0.595f, 0.34f), new Vector2(0.905f, 0.61f), 29);
        // The lecture's original centred caption sat on top of the painting; the board now carries it.
        // Story panels are styled while still hidden, so the button lookup must include inactive
        // objects or the button's own label is switched off too.
        foreach (TMP_Text caption in panel.GetComponentsInChildren<TMP_Text>(true))
            if (caption.name == "Text (TMP)" && caption.GetComponentInParent<UnityEngine.UI.Button>(true) == null) caption.gameObject.SetActive(false);
        string action = newLand ? "LAND HO!" : landfall ? "HURRAH!" : panel.name == "LeftThePortPanel" ? "SET SAIL" : "CONTINUE";
        foreach (UnityEngine.UI.Button button in panel.GetComponentsInChildren<UnityEngine.UI.Button>(true))
        {
            Place((RectTransform)button.transform, new Vector2(0.615f, 0.23f), new Vector2(0.89f, 0.31f));
            foreach (TMP_Text text in button.GetComponentsInChildren<TMP_Text>(true)) text.text = action;
        }
    }

    private void StoryText(Transform parent, string name, string value, Vector2 min, Vector2 max, float size)
    {
        Transform existing = parent.Find(name);
        TMP_Text text = existing == null ? Label(parent, value, size, ink) : existing.GetComponent<TMP_Text>();
        text.name = name;
        text.text = value;
        text.color = ink;
        text.enableAutoSizing = true;
        text.fontSizeMin = 22;
        text.fontSizeMax = size;
        Place(text.rectTransform, min, max);
    }

    public void RefreshSelectionCommission(int index)
    {
        Transform panel = FindNamed("KingsCommandPanel");
        if (panel == null) return;
        string nation = ((Nation)index).ToString();
        Transform existing = panel.Find("Assignment commissioner");
        Image portrait = existing == null ? Picture(panel, "Assignment commissioner", null) : existing.GetComponent<Image>();
        portrait.sprite = Resources.LoadAll<Sprite>("Assignment/Characters/faction-envoys").First(s => s.name == nation);
        portrait.preserveAspect = true;
        Place(portrait.rectTransform, new Vector2(0.07f, 0.12f), new Vector2(0.54f, 0.86f));
        var title = panel.Find("Assignment story title");
        if (title != null) title.GetComponent<TMP_Text>().text = nation.ToUpperInvariant() + "\nA NEW COMMISSION";
    }

    private static void Place(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min; rect.anchorMax = max;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
    }

    private Image ChildPainting(Transform parent, string name, Sprite sprite)
    {
        Transform existing = parent.Find(name);
        Image image = existing == null ? Picture(parent, name, sprite) : existing.GetComponent<Image>();
        image.sprite = sprite;
        image.type = Image.Type.Simple;
        image.preserveAspect = false;
        image.raycastTarget = false;
        Stretch(image.rectTransform);
        return image;
    }

    private void ThemeManagementPanels()
    {
        string[] boards = { "PurchasePanel", "TrainPanel", "OrderPanel", "ProfessionalPanel", "CombatPanel", "AIMoveDialog" };
        foreach (Image image in FindObjectsByType<Image>(FindObjectsInactive.Include)
            .Where(i => i.gameObject.scene == gameObject.scene))
        {
            if (image.GetComponent<Button>() != null) continue;
            if (boards.Contains(image.name))
            {
                image.sprite = Art("Panels/menu-board-blank");
                image.type = Image.Type.Simple;
                image.color = Color.white;
            }
            else if (image.name.EndsWith("Panel") && image.color.a > 0.1f && image.sprite != null
                && (image.sprite.name == "Background" || image.sprite.name == "UISprite"))
            {
                image.sprite = null;
                image.color = new Color(0.10f, 0.16f, 0.16f, 0.9f);
            }
        }
    }

    private void ThemeButtons()
    {
        foreach (UnityEngine.UI.Button button in FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Include)
            .Where(b => b.gameObject.scene == gameObject.scene))
        {
            Image image = button.GetComponent<Image>();
            if (image == null) continue;
            // Nation cards, unit purchase cards and resource choices retain their actual illustrations.
            bool portraitCard = image.sprite != null && image.sprite.texture != null
                && image.sprite.name != "UISprite" && image.sprite.name != "Background"
                && !image.sprite.name.StartsWith("btn_") && !image.sprite.name.StartsWith("button-");
            if (portraitCard && button.name != "StartGameButton" && button.name != "BackButton") continue;
            image.sprite = Art("Panels/" + (button.name.Contains("Exit") || button.name.Contains("Back") || button.name.Contains("NoButton")
                ? "button-secondary" : "button-primary"));
            image.color = Color.white;
            image.type = Image.Type.Simple;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.88f, 0.64f);
            colors.selectedColor = new Color(1f, 0.92f, 0.76f);
            colors.pressedColor = new Color(0.68f, 0.56f, 0.37f);
            colors.disabledColor = new Color(0.65f, 0.65f, 0.65f, 0.65f);
            button.colors = colors;
            foreach (TMP_Text label in button.GetComponentsInChildren<TMP_Text>(true))
            {
                label.color = paper;
                label.raycastTarget = false;
            }
        }
    }

    private void LayoutManagementContents()
    {
        foreach (string name in new[] { "EuropePanel", "TownPanel" })
        {
            Transform root = FindNamed(name);
            if (root == null) continue;
            Transform stock = root.Find("ProductPanel");
            if (stock != null)
            {
                Place((RectTransform)stock, new Vector2(0.02f, 0.025f), new Vector2(0.98f, 0.15f));
                foreach (LayoutGroup group in stock.GetComponents<LayoutGroup>()) group.enabled = false;
                StockSlot[] slots = stock.GetComponentsInChildren<StockSlot>(true).OrderBy(s => s.transform.GetSiblingIndex()).ToArray();
                for (int i = 0; i < slots.Length; i++)
                {
                    Place((RectTransform)slots[i].transform, new Vector2(i / 16f, 0), new Vector2((i + 1) / 16f, 1));
                    Image surface = slots[i].GetComponent<Image>();
                    if (surface != null)
                    {
                        surface.sprite = Art("Panels/button-primary");
                        surface.color = Color.white;
                        surface.type = Image.Type.Simple;
                    }
                    foreach (Image image in slots[i].GetComponentsInChildren<Image>(true))
                        if (image.transform != slots[i].transform && image.name == "Image")
                        {
                            Place(image.rectTransform, new Vector2(0.18f, 0.39f), new Vector2(0.82f, 0.94f));
                            image.preserveAspect = true;
                        }
                    foreach (TMP_Text text in slots[i].GetComponentsInChildren<TMP_Text>(true))
                    {
                        Place(text.rectTransform, new Vector2(0.02f, 0.04f), new Vector2(0.98f, 0.38f));
                        text.color = paper;
                        text.enableAutoSizing = true;
                        text.fontSizeMin = 17;
                        text.fontSizeMax = 27;
                        text.alignment = TextAlignmentOptions.Center;
                    }
                }
            }
            Transform units = root.Find("UnitPanel");
            if (units != null)
            {
                Place((RectTransform)units, new Vector2(0.02f, 0.18f), new Vector2(0.98f, name == "EuropePanel" ? 0.49f : 0.33f));
                if (name == "EuropePanel")
                {
                    Heading(units.Find("InboundPanel"), "BOUND FOR EUROPE");
                    Heading(units.Find("PortPanel"), "HOME PORT / CARGO");
                    Heading(units.Find("OutboundPanel"), "BOUND FOR COLONY");
                    Heading(units.Find("UnitPanel"), "WAITING COLONISTS");
                }
                else
                {
                    Heading(units.Find("OutsidePanel"), "AVAILABLE COLONISTS");
                    Heading(units.Find("PortPanel"), "COLONY PORT / CARGO");
                }
            }
            if (name == "EuropePanel")
            {
                Transform recruit = root.GetComponentsInChildren<UnityEngine.UI.Button>(true)
                    .FirstOrDefault(b => b.name == "RecruitButton")?.transform;
                if (recruit != null)
                    Place((RectTransform)recruit.parent, new Vector2(0.85f, 0.53f), new Vector2(0.98f, 0.77f));
            }
            Transform title = root.Find("Assignment screen title");
            TMP_Text textTitle = title == null ? Label(root, "", 32, paper) : title.GetComponent<TMP_Text>();
            textTitle.name = "Assignment screen title";
            textTitle.text = name == "EuropePanel" ? "EUROPE  /  HOME PORT" : "SETTLEMENT  /  COLONY MANAGEMENT";
            textTitle.alignment = TextAlignmentOptions.MidlineLeft;
            Place(textTitle.rectTransform, new Vector2(0.04f, 0.955f), new Vector2(0.65f, 0.995f));
        }
    }

    private void Heading(Transform parent, string value)
    {
        if (parent == null) return;
        Transform existing = parent.Find("Assignment heading");
        TMP_Text text = existing == null ? Label(parent, value, 24, gold) : existing.GetComponent<TMP_Text>();
        text.name = "Assignment heading";
        text.text = value;
        text.alignment = TextAlignmentOptions.Top;
        text.enableAutoSizing = true;
        text.fontSizeMin = 17;
        text.fontSizeMax = 24;
        var item = text.GetComponent<LayoutElement>();
        if (item == null) item = text.gameObject.AddComponent<LayoutElement>();
        item.ignoreLayout = true;
        Place(text.rectTransform, new Vector2(0.04f, 0.83f), new Vector2(0.96f, 0.98f));
    }
}
