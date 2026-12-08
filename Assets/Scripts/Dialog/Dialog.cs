using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Dialog : MonoBehaviour
{
    [SerializeField]
    private TMP_Text notiText;
    public TMP_Text NotiText { get { return notiText; } set { notiText = value; } }

    [SerializeField]
    private TMP_Text yesText;

    [SerializeField]
    private TMP_Text noText;

    [SerializeField]
    private Button btnYes;

    [SerializeField]
    private Button btnNo;

    [SerializeField]
    private Button btnOkay;

    [SerializeField]
    private TMP_Text okayText;

    [SerializeField]
    private Image charImage;

    [Header("Combat Dialog")]

    //Attacker
    [SerializeField]
    private Image attackerFactionImage;

    [SerializeField]
    private Image[] attackerImage;

    [SerializeField]
    private TMP_Text[] attackerNameText;

    [SerializeField]
    private TMP_Text[] attackerStrText;

    //Defender
    [SerializeField]
    private Image defenderFactionImage;

    [SerializeField]
    private Image[] defenderImage;

    [SerializeField]
    private TMP_Text[] defenderNameText;

    [SerializeField]
    private TMP_Text[] defenderStrText;

    private DialogManager dialogMgr;

    public void ApplyAssignmentArtwork(Sprite portrait, Sprite board, Sprite primary, Sprite secondary)
    {
        RectTransform container = transform.parent as RectTransform;
        if (container != null && container.name == "Dialogs") Layout(container, Vector2.zero, Vector2.one);
        Image legacy = GetComponent<Image>();
        if (legacy != null)
        {
            legacy.sprite = board;
            legacy.type = Image.Type.Simple;
            legacy.color = notiText == null ? Color.white : new Color(0.025f, 0.04f, 0.05f, 0.84f);
            legacy.raycastTarget = true;
        }
        if (notiText != null && name != "AIMoveDialog")
        {
            Layout((RectTransform)transform, Vector2.zero, Vector2.one);
            Image surface = Layer("Assignment dialog board");
            surface.sprite = board;
            surface.color = Color.white;
            Layout(surface.rectTransform, new Vector2(0.25f, 0.08f), new Vector2(0.97f, 0.58f));
            surface.transform.SetAsFirstSibling();
            // Lecture dialogs had the entire character baked into their root image.
            if (charImage == null) charImage = Layer("Assignment character");
            Layout(charImage.rectTransform, new Vector2(0.025f, 0.07f), new Vector2(0.40f, 0.96f));
            charImage.transform.SetSiblingIndex(1);
            Layout((RectTransform)notiText.transform.parent, new Vector2(0.405f, 0.26f), new Vector2(0.925f, 0.48f));
            foreach (Image image in notiText.transform.parent.GetComponents<Image>()) image.color = Color.clear;
            Layout(notiText.rectTransform, Vector2.zero, Vector2.one);
            var answer = transform.Find("AnswerPanel");
            if (answer != null)
            {
                Layout((RectTransform)answer, new Vector2(0.405f, 0.13f), new Vector2(0.925f, 0.215f));
                Image image = answer.GetComponent<Image>();
                if (image != null) image.color = Color.clear;
                foreach (LayoutGroup layout in answer.GetComponents<LayoutGroup>()) layout.enabled = false;
            }
            if (btnYes != null) Layout((RectTransform)btnYes.transform, Vector2.zero, new Vector2(0.47f, 1));
            if (btnNo != null) Layout((RectTransform)btnNo.transform, new Vector2(0.51f, 0), Vector2.one);
            if (btnOkay != null) Layout((RectTransform)btnOkay.transform, new Vector2(0.51f, 0), Vector2.one);
        }
        if (charImage != null && portrait != null)
        {
            charImage.sprite = portrait;
            charImage.preserveAspect = true;
            charImage.raycastTarget = false;
        }
        if (notiText != null)
        {
            notiText.color = new Color(0.16f, 0.10f, 0.06f);
            notiText.enableAutoSizing = true;
            notiText.fontSizeMin = 25;
            notiText.fontSizeMax = 34;
            notiText.alignment = TextAlignmentOptions.MidlineLeft;
            notiText.raycastTarget = false;
        }
        foreach (Button button in new[] { btnYes, btnNo, btnOkay })
        {
            if (button == null) continue;
            Image image = button.GetComponent<Image>();
            if (image != null) { image.sprite = button == btnNo ? secondary : primary; image.color = Color.white; }
            foreach (TMP_Text text in button.GetComponentsInChildren<TMP_Text>(true))
            {
                text.color = new Color(0.94f, 0.88f, 0.74f);
                text.enableAutoSizing = true;
                text.fontSizeMin = 18;
                text.fontSizeMax = 27;
                text.raycastTarget = false;
                Layout(text.rectTransform, Vector2.zero, Vector2.one);
                text.rectTransform.offsetMin = new Vector2(14, 7);
                text.rectTransform.offsetMax = new Vector2(-14, -7);
            }
        }
    }

    private Image Layer(string layerName)
    {
        Transform layer = transform.Find(layerName);
        if (layer == null)
        {
            layer = new GameObject(layerName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).transform;
            layer.SetParent(transform, false);
        }
        Image image = layer.GetComponent<Image>();
        image.raycastTarget = false;
        return image;
    }

    private static void Layout(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
    }

    private void OnEnable()
    {
        if (!name.Contains("King") || charImage == null) return;
        var gm = GameManager.instance;
        if (gm == null || gm.PlayerFaction == null) return;
        // Philip IV's 1644 study is not a generic monarch for all nations or years.
        charImage.sprite = gm.PlayerFaction.Nation == Nation.Spain && gm.Year == 1644
            ? Resources.Load<Sprite>("Assignment/Characters/king-philip-iv-1644")
            : gm.PlayerFaction.LeaderSprite;
        charImage.preserveAspect = true;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        dialogMgr = DialogManager.instance;
    }

    // Update is called once per frame
    void LateUpdate()
    {
        if (notiText != null && notiText.text.Contains("<color=yellow>"))
            notiText.text = notiText.text.Replace("<color=yellow>", "<color=#804412>");
    }

    public void DialogGoToEuropeInit(DialogData data)
    {
        if (notiText != null)
            notiText.text = data.question;

        if (yesText != null)
            yesText.text = data.answers[0];

        if (noText != null)
            noText.text = data.answers[1];
    }

    public void DialogCombatAnalysisInit(Unit attacker, Unit defender)
    {
        //Debug.Log(attackerFactionImage);
        attackerFactionImage.sprite = attacker.Faction.ShieldIcon;
        attackerImage[0].sprite = attacker.UnitSprite.sprite;
        attackerNameText[0].text = attacker.UnitName;
        attackerStrText[0].text = attacker.Strength.ToString();

        defenderFactionImage.sprite = defender.Faction.ShieldIcon;
        defenderImage[0].sprite = defender.UnitSprite.sprite;
        defenderNameText[0].text = defender.UnitName;
        defenderStrText[0].text = defender.Strength.ToString();
    }

    public void DialogCombatResultInit(Unit winner, Unit loser)
    {
        if (notiText != null)
            notiText.text =
                ($"<color=yellow>{winner.Faction.Nation} {winner.UnitName}</color> defeats " +
                $"<color=yellow>{loser.Faction.Nation} {loser.UnitName}</color>.");

        if (btnYes != null)
            btnYes.gameObject.SetActive(false);

        if (btnNo != null)
            btnNo.gameObject.SetActive(false);

        if (btnOkay != null)
        {
            btnOkay.gameObject.SetActive(true);
            btnOkay.onClick.RemoveAllListeners();
            btnOkay.onClick.AddListener(() => dialogMgr.ToggleArmyDialog(false));
        }
    }

    public void DialogFactionIntroInit(Faction faction)
    {
        if (charImage != null && faction.LeaderSprite != null)
            charImage.sprite = faction.LeaderSprite;

        if (notiText != null)
        {
            if (faction.IsEuropean)
                notiText.text =
                    ($"Greetings and welcome to <color=yellow>New {faction.Nation}</color>. " +
                    $"We have justly claimed all of this land in the name of King of " +
                    $"<color=yellow>{faction.Nation}</color>. Please do not interfere with us. " +
                    $"We propose a <color=yellow>peace treaty</color>. Do you agree?");
            else
                notiText.text =
                    ($"The <color=yellow>{faction.Nation}</color> tribe welcomes you. " +
                    $"To celebrate our friendship, we generously offer you " +
                    $"the land you now occupy as a gift. Will you accept our treaty " +
                    $"and live with us in peace as brothers?");
        }

        if (btnYes != null)
            btnYes.gameObject.SetActive(true);

        if (btnNo != null)
            btnNo.gameObject.SetActive(true);

        if (btnOkay != null)
            btnOkay.gameObject.SetActive(false);
    }

    public void ShowNotiText(string s)
    {
        notiText.text = s;

        if (btnYes != null)
            btnYes.gameObject.SetActive(false);

        if (btnNo != null)
            btnNo.gameObject.SetActive(false);

        if (btnOkay != null)
            btnOkay.gameObject.SetActive(true);
    }

    public void ThisMeansWar(Faction faction)
    {
        if (notiText != null)
        {
            if (faction.IsEuropean)
                notiText.text =
                    ($"This means you are at war with <color=yellow>{faction.Nation}</color> already. " +
                    $"See you on the battlefield!");
            else
                notiText.text =
                    ($"My tribe, <color=yellow>{faction.Nation}</color> tribe will kill all of you. " +
                    $"Prepare to Die!!!");
        }

        if (btnYes != null)
            btnYes.gameObject.SetActive(false);

        if (btnNo != null)
            btnNo.gameObject.SetActive(false);

        if (btnOkay != null)
        {
            btnOkay.gameObject.SetActive(true);
            btnOkay.onClick.RemoveAllListeners();
            btnOkay.onClick.AddListener(() => dialogMgr.AttackAfterDeclareWar());
        }
    }

    public void ToDeclareWarQuestion(Faction faction)
    {
        if (notiText != null)
        {
            notiText.text =
                ($"We are currently at peace with <color=yellow>{faction.Nation}</color>. " +
                $"Do you really want to attack?");
        }

        if (yesText != null)
            yesText.text = ($"Yes, let's declare WAR on them!!!");

        if (noText != null)
            noText.text = ($"No, call off the attack.");

        if (btnYes != null)
            btnYes.gameObject.SetActive(true);

        if (btnNo != null)
            btnNo.gameObject.SetActive(true);

        if (btnOkay != null)
            btnOkay.gameObject.SetActive(false);
    }

    public void YouHaveDeclaredWarByAttack(Faction faction)
    {
        if (notiText != null)
        {
            notiText.text =
                ($"You are now at war with <color=yellow>{faction.Nation}</color>.");
        }

        if (btnYes != null)
            btnYes.gameObject.SetActive(false);

        if (btnNo != null)
            btnNo.gameObject.SetActive(false);

        if (btnOkay != null)
            btnOkay.gameObject.SetActive(true);
    }

    public void PriceInEuropeChange(string productName, string newPrice)
    {
        if (notiText != null)
        {
            notiText.text = 
                $"<color=yellow>{productName}</color> price in Europe changes to <color=yellow>{newPrice}</color>.";
        }

        if (btnYes != null)
            btnYes.gameObject.SetActive(false);

        if (btnNo != null)
            btnNo.gameObject.SetActive(false);

        if (btnOkay != null)
        {
            btnOkay.gameObject.SetActive(true);
            btnOkay.onClick.RemoveAllListeners();
            btnOkay.onClick.AddListener(() => dialogMgr.ToggleTradeDialog(false));
        }
    }

    public void NotifyAboutImmigrantsWaiting(string unitName)
    {
        if (notiText != null)
        {
            notiText.text =
                $"Due to religious unrest, <color=yellow>{unitName}</color> wants to immigrate to the new world. " +
                $"They are waiting at your home port in Europe. Press <color=yellow>E</color> to see them.";
        }

        if (btnYes != null)
            btnYes.gameObject.SetActive(false);

        if (btnNo != null)
            btnNo.gameObject.SetActive(false);

        if (btnOkay != null)
        {
            btnOkay.gameObject.SetActive(true);
            btnOkay.onClick.RemoveAllListeners();
            btnOkay.onClick.AddListener(() => dialogMgr.ToggleReligiousDialog(false));
        }
    }

    public void NotifyAboutMakingLandFall()
    {
        if (notiText != null)
        {
            notiText.text =
                $"Press <color=yellow>Tab</color> to select a colonist on board, " +
                $"then right-click a land hex next to the ship to make landfall.";
        }

        if (btnYes != null)
            btnYes.gameObject.SetActive(false);

        if (btnNo != null)
            btnNo.gameObject.SetActive(false);

        if (btnOkay != null)
        {
            btnOkay.gameObject.SetActive(true);
        }
    }

    public void NotifyAboutBuildingSettlement()
    {
        if (notiText != null)
        {
            notiText.text =
                $"Select the <color=yellow>Hardy Pioneers</color>, find open land and press <color=yellow>B</color> to build a settlement. " +
                $"In forest, press <color=yellow>P</color> to clear the trees first. Both finish when you end the turn.";
        }

        if (btnYes != null)
            btnYes.gameObject.SetActive(false);

        if (btnNo != null)
            btnNo.gameObject.SetActive(false);

        if (btnOkay != null)
        {
            btnOkay.gameObject.SetActive(true);
            btnOkay.onClick.RemoveAllListeners();
            btnOkay.onClick.AddListener(() => dialogMgr.ToggleColonyDialog(false));
        }
    }
}
