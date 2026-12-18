using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;
using TMPro;

public class HowToPlayController : MonoBehaviour
{
    [System.Serializable]
    public class LevelInstruction
    {
        public string levelTitle;
        [TextArea(5, 12)]
        public string instructions;
    }

    [Header("Video Scene Settings")]
    public string videoSceneName = "Level1Introduction";
    public GameObject instructionVideoObject; // Optional: RawImage if using RenderTexture
    public GameObject missionPanelObject;     // Drag MissionPanel here in Inspector
    public GameObject guardianAngelObject;    // Drag GuardianAngel here in Inspector

    [Header("Hide EVERYTHING Else During Video")]
    public GameObject[] objectsToHideDuringVideo; // Drag LagoonBackground, UI, decorations, etc. here!

    [Header("Level Instructions (Add Level 2, 3, etc. in Inspector later!)")]
    public LevelInstruction[] levels = new LevelInstruction[]
    {
        new LevelInstruction
        {
            levelTitle = "LEVEL 1",
            instructions =
                "<b><color=#FFD54F>MISSION: CLEAN & SORT THE LAGOON</color></b>\n\n" +
                "<color=#4FC3F7><b>1. COLLECT RUBBISH</b></color>\n" +
                "Move your boat around the lagoon and press <b>E</b> near floating waste to collect it and earn <b><color=#FFD54F>+5 Coins</color></b>.\n\n" +
                "<color=#4FC3F7><b>2. SORT INTO THE RIGHT BIN</b></color>\n" +
                "  •  <color=#64B5F6><b>PLASTIC BIN</b></color> — Bottles & Bags\n" +
                "  •  <color=#FF8A80><b>METAL BIN</b></color> — Tins & Cans\n" +
                "  •  <color=#81C784><b>GENERAL BIN</b></color> — Paper Cups & Waste\n\n" +
                "<color=#4FC3F7><b>3. SCORING & RULES</b></color>\n" +
                "  •  Correct Bin: <b><color=#81C784>+5 Marks</color></b>   |   Wrong Bin: <b><color=#FF5252>-5 Marks</color></b>\n" +
                "  •  Lives & Time: <b>3 Hearts</b> & <b>4 Minutes</b>\n" +
                "  •  Hitting a hazard loses 1 heart and <b><color=#FF5252>-5 Marks</color></b>"
        }
    };

    private GameObject panel;
    private TMP_Text titleText;
    private TMP_Text bodyText;
    private Transform tabsContainer;
    private readonly List<Image> tabImages = new List<Image>();

    private readonly Color activeTabColor = new Color(0.18f, 0.65f, 0.34f, 1f);
    private readonly Color inactiveTabColor = new Color(0.10f, 0.25f, 0.35f, 1f);

    void Awake()
    {
        BuildInstructionsUI();
        panel.SetActive(false);
    }

    public void OpenHowToPlay()
    {
        if (panel != null)
        {
            panel.SetActive(true);
            ShowLevel(0);
        }
    }

    public void CloseHowToPlay()
    {
        if (panel != null)
            panel.SetActive(false);
    }

    public void WatchVideo()
    {
        // 1. Always close the How to Play panel first
        CloseHowToPlay();

        // 2. Check if we are already in the video scene
        VideoPlayer vp = FindFirstObjectByType<VideoPlayer>();
        if (vp != null)
        {
            // Hide MissionPanel
            if (missionPanelObject != null)
                missionPanelObject.SetActive(false);

            // Hide GuardianAngel
            if (guardianAngelObject != null)
                guardianAngelObject.SetActive(false);

            // Hide ALL other extra objects you added to the list
            if (objectsToHideDuringVideo != null)
            {
                foreach (GameObject obj in objectsToHideDuringVideo)
                {
                    if (obj != null)
                        obj.SetActive(false);
                }
            }

            // Force InstructionVideo ON if assigned
            if (instructionVideoObject != null)
            {
                instructionVideoObject.SetActive(true);
                RawImage raw = instructionVideoObject.GetComponent<RawImage>();
                if (raw != null)
                {
                    raw.enabled = true;
                    raw.color = Color.white;
                }
            }

            // Force video to play
            vp.gameObject.SetActive(true);
            vp.enabled = true;
            vp.Stop();
            vp.Play();
        }
        else if (!string.IsNullOrEmpty(videoSceneName))
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(videoSceneName);
        }
    }

    public void ShowLevel(int index)
    {
        if (levels == null || index < 0 || index >= levels.Length)
            return;

        titleText.text = $"HOW TO PLAY  —  {levels[index].levelTitle}";
        bodyText.text = levels[index].instructions;

        for (int i = 0; i < tabImages.Count; i++)
        {
            if (tabImages[i] != null)
                tabImages[i].color = (i == index) ? activeTabColor : inactiveTabColor;
        }
    }

    void BuildInstructionsUI()
    {
        GameObject canvasObj = new GameObject("HowToPlayCanvas");
        canvasObj.transform.SetParent(transform, false);

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 80;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasObj.AddComponent<GraphicRaycaster>();

        panel = CreateUI("HowToPlayPanel", canvasObj.transform);
        panel.AddComponent<Image>().color = new Color(0.01f, 0.05f, 0.09f, 0.78f);
        SetAnchors(panel.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);

        GameObject outerBorder = CreateUI("CardBorder", panel.transform);
        outerBorder.AddComponent<Image>().color = new Color(0.18f, 0.78f, 0.76f, 0.85f);
        SetAnchors(outerBorder.GetComponent<RectTransform>(), new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.92f));

        GameObject card = CreateUI("Card", outerBorder.transform);
        card.AddComponent<Image>().color = new Color(0.05f, 0.13f, 0.21f, 0.98f);
        card.AddComponent<RectMask2D>();
        SetAnchors(card.GetComponent<RectTransform>(), new Vector2(0.004f, 0.006f), new Vector2(0.996f, 0.994f));

        GameObject accent = CreateUI("TopAccent", card.transform);
        accent.AddComponent<Image>().color = new Color(1f, 0.84f, 0.32f, 1f);
        SetAnchors(accent.GetComponent<RectTransform>(), new Vector2(0f, 0.982f), new Vector2(1f, 1f));

        titleText = CreateTMP("TitleText", card.transform, "HOW TO PLAY  —  LEVEL 1", 34, FontStyles.Bold, new Color(1f, 0.84f, 0.32f), true, 16, 36);
        SetAnchors(titleText.rectTransform, new Vector2(0.04f, 0.86f), new Vector2(0.96f, 0.96f));
        titleText.alignment = TextAlignmentOptions.Center;

        GameObject tabsObj = CreateUI("TabsContainer", card.transform);
        tabsContainer = tabsObj.transform;
        SetAnchors(tabsObj.GetComponent<RectTransform>(), new Vector2(0.04f, 0.77f), new Vector2(0.96f, 0.85f));
        HorizontalLayoutGroup hlg = tabsObj.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 14f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;

        tabImages.Clear();
        for (int i = 0; i < levels.Length; i++)
        {
            int idx = i;
            GameObject tabBtnObj = CreateUI($"Tab_{i + 1}", tabsContainer);
            Image tabImg = tabBtnObj.AddComponent<Image>();
            tabImg.color = (i == 0) ? activeTabColor : inactiveTabColor;
            tabImages.Add(tabImg);

            LayoutElement le = tabBtnObj.AddComponent<LayoutElement>();
            le.minWidth = 160f;
            le.preferredWidth = 200f;

            Button tabBtn = tabBtnObj.AddComponent<Button>();
            tabBtn.onClick.AddListener(() => ShowLevel(idx));

            TMP_Text tabLabel = CreateTMP("Label", tabBtnObj.transform, levels[i].levelTitle, 20, FontStyles.Bold, Color.white, true, 12, 22);
            SetAnchors(tabLabel.rectTransform, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f));
            tabLabel.alignment = TextAlignmentOptions.Center;
        }

        // LEFT PANEL: Mission & Instructions
        GameObject leftBox = CreateUI("InstructionsBox", card.transform);
        leftBox.AddComponent<Image>().color = new Color(0.03f, 0.09f, 0.15f, 0.90f);
        leftBox.AddComponent<RectMask2D>();
        SetAnchors(leftBox.GetComponent<RectTransform>(), new Vector2(0.04f, 0.18f), new Vector2(0.59f, 0.74f));

        bodyText = CreateTMP("InstructionsBody", leftBox.transform, "", 22, FontStyles.Normal, new Color(0.92f, 0.96f, 0.98f), true, 11, 24);
        SetAnchors(bodyText.rectTransform, new Vector2(0.05f, 0.06f), new Vector2(0.95f, 0.94f));
        bodyText.alignment = TextAlignmentOptions.TopLeft;
        bodyText.lineSpacing = 8f;

        // RIGHT PANEL: Keyboard Controls (W, A, S, D with Arrows + E + F)
        GameObject rightBox = CreateUI("ControlsSidePanel", card.transform);
        rightBox.AddComponent<Image>().color = new Color(0.03f, 0.09f, 0.15f, 0.90f);
        rightBox.AddComponent<RectMask2D>();
        SetAnchors(rightBox.GetComponent<RectTransform>(), new Vector2(0.62f, 0.18f), new Vector2(0.96f, 0.74f));

        TMP_Text ctrlHeader = CreateTMP("ControlsHeader", rightBox.transform, "CONTROLS", 24, FontStyles.Bold, new Color(1f, 0.84f, 0.32f), true, 12, 26);
        SetAnchors(ctrlHeader.rectTransform, new Vector2(0.06f, 0.86f), new Vector2(0.94f, 0.96f));
        ctrlHeader.alignment = TextAlignmentOptions.Center;

        CreateKeyCap(rightBox.transform, "W", "▲", new Vector2(0.39f, 0.64f), new Vector2(0.61f, 0.81f), new Color(0.14f, 0.38f, 0.52f));
        CreateKeyCap(rightBox.transform, "A", "◄", new Vector2(0.13f, 0.45f), new Vector2(0.35f, 0.62f), new Color(0.14f, 0.38f, 0.52f));
        CreateKeyCap(rightBox.transform, "S", "▼", new Vector2(0.39f, 0.45f), new Vector2(0.61f, 0.62f), new Color(0.14f, 0.38f, 0.52f));
        CreateKeyCap(rightBox.transform, "D", "►", new Vector2(0.65f, 0.45f), new Vector2(0.87f, 0.62f), new Color(0.14f, 0.38f, 0.52f));

        TMP_Text moveLabel = CreateTMP("MoveLabel", rightBox.transform, "Move Boat", 18, FontStyles.Bold, new Color(0.76f, 0.92f, 0.98f), true, 10, 20);
        SetAnchors(moveLabel.rectTransform, new Vector2(0.08f, 0.37f), new Vector2(0.92f, 0.44f));
        moveLabel.alignment = TextAlignmentOptions.Center;

        GameObject div = CreateUI("Divider", rightBox.transform);
        div.AddComponent<Image>().color = new Color(0.18f, 0.78f, 0.76f, 0.35f);
        SetAnchors(div.GetComponent<RectTransform>(), new Vector2(0.10f, 0.34f), new Vector2(0.90f, 0.35f));

        CreateKeyCap(rightBox.transform, "E", "", new Vector2(0.12f, 0.19f), new Vector2(0.32f, 0.31f), new Color(0.18f, 0.65f, 0.34f));
        TMP_Text eLabel = CreateTMP("ELabel", rightBox.transform, "Collect Rubbish /\nInteract", 18, FontStyles.Bold, Color.white, true, 10, 19);
        SetAnchors(eLabel.rectTransform, new Vector2(0.36f, 0.18f), new Vector2(0.94f, 0.32f));
        eLabel.alignment = TextAlignmentOptions.Left;

        CreateKeyCap(rightBox.transform, "F", "", new Vector2(0.12f, 0.04f), new Vector2(0.32f, 0.16f), new Color(0.85f, 0.45f, 0.10f));
        TMP_Text fLabel = CreateTMP("FLabel", rightBox.transform, "Speed Up\n(1x / 2x / 3x)", 18, FontStyles.Bold, Color.white, true, 10, 19);
        SetAnchors(fLabel.rectTransform, new Vector2(0.36f, 0.03f), new Vector2(0.94f, 0.17f));
        fLabel.alignment = TextAlignmentOptions.Left;

        // BOTTOM BUTTON 1: WATCH VIDEO (Left)
        GameObject videoBtnObj = CreateUI("WatchVideoButton", card.transform);
        videoBtnObj.AddComponent<Image>().color = new Color(0.10f, 0.46f, 0.62f, 1f);
        Button videoBtn = videoBtnObj.AddComponent<Button>();
        videoBtn.onClick.AddListener(WatchVideo);
        SetAnchors(videoBtnObj.GetComponent<RectTransform>(), new Vector2(0.18f, 0.05f), new Vector2(0.47f, 0.14f));

        TMP_Text videoLabel = CreateTMP("Label", videoBtnObj.transform, "▶  WATCH VIDEO", 22, FontStyles.Bold, Color.white, true, 12, 24);
        SetAnchors(videoLabel.rectTransform, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f));
        videoLabel.alignment = TextAlignmentOptions.Center;

        // BOTTOM BUTTON 2: CLOSE (Right)
        GameObject closeBtnObj = CreateUI("CloseButton", card.transform);
        closeBtnObj.AddComponent<Image>().color = new Color(0.18f, 0.65f, 0.34f, 1f);
        Button closeBtn = closeBtnObj.AddComponent<Button>();
        closeBtn.onClick.AddListener(CloseHowToPlay);
        SetAnchors(closeBtnObj.GetComponent<RectTransform>(), new Vector2(0.53f, 0.05f), new Vector2(0.82f, 0.14f));

        TMP_Text closeLabel = CreateTMP("Label", closeBtnObj.transform, "CLOSE", 22, FontStyles.Bold, Color.white, true, 12, 24);
        SetAnchors(closeLabel.rectTransform, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f));
        closeLabel.alignment = TextAlignmentOptions.Center;
    }

    void CreateKeyCap(Transform parent, string keyText, string arrowText, Vector2 min, Vector2 max, Color topColor)
    {
        GameObject shadow = CreateUI($"Key_{keyText}", parent);
        shadow.AddComponent<Image>().color = new Color(0.02f, 0.05f, 0.08f, 1f);
        SetAnchors(shadow.GetComponent<RectTransform>(), min, max);

        GameObject face = CreateUI("Face", shadow.transform);
        face.AddComponent<Image>().color = topColor;
        SetAnchors(face.GetComponent<RectTransform>(), new Vector2(0.04f, 0.10f), new Vector2(0.96f, 0.96f));

        if (!string.IsNullOrEmpty(arrowText))
        {
            TMP_Text arrow = CreateTMP("Arrow", face.transform, arrowText, 16, FontStyles.Bold, new Color(1f, 0.90f, 0.45f), true, 8, 18);
            SetAnchors(arrow.rectTransform, new Vector2(0.05f, 0.56f), new Vector2(0.95f, 0.96f));
            arrow.alignment = TextAlignmentOptions.Center;

            TMP_Text label = CreateTMP("KeyLabel", face.transform, keyText, 24, FontStyles.Bold, Color.white, true, 10, 26);
            SetAnchors(label.rectTransform, new Vector2(0.05f, 0.06f), new Vector2(0.95f, 0.62f));
            label.alignment = TextAlignmentOptions.Center;
        }
        else
        {
            TMP_Text label = CreateTMP("KeyLabel", face.transform, keyText, 24, FontStyles.Bold, Color.white, true, 10, 26);
            SetAnchors(label.rectTransform, Vector2.zero, Vector2.one);
            label.alignment = TextAlignmentOptions.Center;
        }
    }

    GameObject CreateUI(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    TMP_Text CreateTMP(string name, Transform parent, string text, int size, FontStyles style, Color color,
        bool autoSize = false, float minSize = 10f, float maxSize = 32f)
    {
        GameObject go = CreateUI(name, parent);
        TMP_Text tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        if (autoSize)
        {
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = minSize;
            tmp.fontSizeMax = maxSize;
        }
        return tmp;
    }

    void SetAnchors(RectTransform rt, Vector2 min, Vector2 max)
    {
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
