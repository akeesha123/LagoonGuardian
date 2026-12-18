using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class GameSpeedController : MonoBehaviour
{
    [Header("Speed Settings")]
    [Tooltip("Speed multipliers to cycle through when clicking the button.")]
    public float[] speedSteps = new float[] { 1f, 2f, 3f };

    [Header("Keyboard Shortcut (Optional)")]
    public KeyCode toggleKey = KeyCode.F;

    private int currentIndex = 0;
    private TMP_Text buttonLabel;
    private Image buttonImage;

    private readonly Color normalColor = new Color(0.06f, 0.14f, 0.27f, 0.92f); // Navy blue
    private readonly Color fastColor = new Color(0.85f, 0.45f, 0.10f, 0.95f);   // Warm orange when sped up

    void Awake()
    {
        BuildSpeedButtonUI();
        ApplySpeed(0);
    }

    void Update()
    {
        if (Input.GetKeyDown(toggleKey))
        {
            CycleSpeed();
        }
    }

    public void CycleSpeed()
    {
        if (speedSteps == null || speedSteps.Length == 0)
            return;

        currentIndex = (currentIndex + 1) % speedSteps.Length;
        ApplySpeed(currentIndex);
    }

    void ApplySpeed(int index)
    {
        float speed = speedSteps[index];
        Time.timeScale = speed;

        if (buttonLabel != null)
            buttonLabel.text = $"SPEED: {speed:0.#}x";

        if (buttonImage != null)
            buttonImage.color = speed > 1f ? fastColor : normalColor;
    }

    void OnDisable()
    {
        // Always reset speed back to normal when leaving or closing the scene
        Time.timeScale = 1f;
    }

    void BuildSpeedButtonUI()
    {
        GameObject canvasObj = new GameObject("SpeedControlCanvas");
        canvasObj.transform.SetParent(transform, false);

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60; // Always clickable on top of everything

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        canvasObj.AddComponent<GraphicRaycaster>();

        GameObject btnObj = new GameObject("SpeedUpButton", typeof(RectTransform), typeof(Image), typeof(Button));
        btnObj.transform.SetParent(canvasObj.transform, false);

        RectTransform rt = btnObj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.86f, 0.85f);
        rt.anchorMax = new Vector2(0.98f, 0.91f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        buttonImage = btnObj.GetComponent<Image>();
        buttonImage.color = normalColor;

        Button btn = btnObj.GetComponent<Button>();
        btn.onClick.AddListener(CycleSpeed);

        GameObject textObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObj.transform.SetParent(btnObj.transform, false);

        RectTransform textRT = textObj.GetComponent<RectTransform>();
        textRT.anchorMin = Vector2.zero;
        textRT.anchorMax = Vector2.one;
        textRT.offsetMin = Vector2.zero;
        textRT.offsetMax = Vector2.zero;

        buttonLabel = textObj.GetComponent<TextMeshProUGUI>();
        buttonLabel.text = "SPEED: 1x";
        buttonLabel.fontSize = 22;
        buttonLabel.fontStyle = FontStyles.Bold;
        buttonLabel.color = Color.white;
        buttonLabel.alignment = TextAlignmentOptions.Center;
    }
}
