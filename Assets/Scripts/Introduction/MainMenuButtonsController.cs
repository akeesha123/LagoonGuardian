using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MainMenuButtonsController : MonoBehaviour
{
    [Header("About Panel Content (Editable in Inspector)")]
    public string aboutTitle = "ABOUT LAGOON GUARDIAN";

    [TextArea(6, 12)]
    public string aboutBody =
        "<b><color=#FFD54F>PROTECT NATURE  •  RESTORE LIFE</color></b>\n\n" +
        "Lagoon Guardian is an educational recycling game designed to raise awareness about lagoon pollution and proper waste sorting.\n\n" +
        "<color=#4FC3F7><b>KEY FEATURES</b></color>\n" +
        "  •  Collect floating waste from the lagoon\n" +
        "  •  Sort items into Plastic, Metal, and General bins\n" +
        "  •  Learn recycling habits through fun, timed levels\n\n" +
        "<color=#81C784><b>Version:</b></color> 1.0";

    private GameObject aboutPanel;

    void Awake()
    {
        BuildAboutUI();
        aboutPanel.SetActive(false);
    }

    public void OpenAbout()
    {
        if (aboutPanel != null)
            aboutPanel.SetActive(true);
    }

    public void CloseAbout()
    {
        if (aboutPanel != null)
            aboutPanel.SetActive(false);
    }

    public void ExitGame()
    {
        Debug.Log("Exiting Lagoon Guardian...");

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void BuildAboutUI()
    {
        GameObject canvasObj = new GameObject("AboutCanvas");
        canvasObj.transform.SetParent(transform, false);

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 85; // Renders cleanly on top of Main Menu

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasObj.AddComponent<GraphicRaycaster>();

        // Dim overlay
        aboutPanel = CreateUI("AboutPanel", canvasObj.transform);
        aboutPanel.AddComponent<Image>().color = new Color(0.01f, 0.05f, 0.09f, 0.78f);
        SetAnchors(aboutPanel.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);

        // Outer teal border
        GameObject outerBorder = CreateUI("CardBorder", aboutPanel.transform);
        outerBorder.AddComponent<Image>().color = new Color(0.18f, 0.78f, 0.76f, 0.85f);
        SetAnchors(outerBorder.GetComponent<RectTransform>(), new Vector2(0.20f, 0.16f), new Vector2(0.80f, 0.84f));

        // Inner card
        GameObject card = CreateUI("Card", outerBorder.transform);
        card.AddComponent<Image>().color = new Color(0.05f, 0.13f, 0.21f, 0.98f);
        card.AddComponent<RectMask2D>();
        SetAnchors(card.GetComponent<RectTransform>(), new Vector2(0.004f, 0.006f), new Vector2(0.996f, 0.994f));

        // Top gold accent strip
        GameObject accent = CreateUI("TopAccent", card.transform);
        accent.AddComponent<Image>().color = new Color(1f, 0.84f, 0.32f, 1f);
        SetAnchors(accent.GetComponent<RectTransform>(), new Vector2(0f, 0.982f), new Vector2(1f, 1f));

        // Title
        TMP_Text titleText = CreateTMP("TitleText", card.transform, aboutTitle, 34, FontStyles.Bold, new Color(1f, 0.84f, 0.32f), true, 16, 36);
        SetAnchors(titleText.rectTransform, new Vector2(0.06f, 0.83f), new Vector2(0.94f, 0.95f));
        titleText.alignment = TextAlignmentOptions.Center;

        // Body box
        GameObject bodyBox = CreateUI("BodyBox", card.transform);
        bodyBox.AddComponent<Image>().color = new Color(0.03f, 0.09f, 0.15f, 0.90f);
        bodyBox.AddComponent<RectMask2D>();
        SetAnchors(bodyBox.GetComponent<RectTransform>(), new Vector2(0.06f, 0.22f), new Vector2(0.94f, 0.80f));

        TMP_Text bodyText = CreateTMP("AboutBodyText", bodyBox.transform, aboutBody, 22, FontStyles.Normal, new Color(0.92f, 0.96f, 0.98f), true, 12, 24);
        SetAnchors(bodyText.rectTransform, new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.92f));
        bodyText.alignment = TextAlignmentOptions.TopLeft;
        bodyText.lineSpacing = 10f;

        // Close / Back button
        GameObject closeBtnObj = CreateUI("CloseButton", card.transform);
        closeBtnObj.AddComponent<Image>().color = new Color(0.18f, 0.65f, 0.34f, 1f);
        Button closeBtn = closeBtnObj.AddComponent<Button>();
        closeBtn.onClick.AddListener(CloseAbout);
        SetAnchors(closeBtnObj.GetComponent<RectTransform>(), new Vector2(0.32f, 0.06f), new Vector2(0.68f, 0.16f));

        TMP_Text closeLabel = CreateTMP("Label", closeBtnObj.transform, "BACK TO MENU", 22, FontStyles.Bold, Color.white, true, 12, 24);
        SetAnchors(closeLabel.rectTransform, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f));
        closeLabel.alignment = TextAlignmentOptions.Center;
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
