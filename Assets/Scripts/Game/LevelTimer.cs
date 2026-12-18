using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class LevelTimer : MonoBehaviour
{
    public static LevelTimer Instance { get; private set; }

    [Header("Timer Settings")]
    [Tooltip("Total play time in seconds (240 = 4 minutes).")]
    public float totalTimeSeconds = 240f;
    public bool startOnAwake = true;

    [Header("Warning Settings")]
    public float warningSeconds = 30f;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip timeUpSound;

    private float remainingTime;
    private bool isRunning = false;
    private bool isTimeUp = false;

    private TMP_Text timerText;
    private Image timerBackground;
    private GameObject timeUpPanel;

    private readonly Color normalBgColor = new Color(0.06f, 0.14f, 0.27f, 0.92f);
    private readonly Color warningBgColor = new Color(0.75f, 0.15f, 0.15f, 0.95f);

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.spatialBlend = 0f;
        audioSource.ignoreListenerPause = true;

        remainingTime = totalTimeSeconds;
        BuildTimerUI();
        UpdateTimerDisplay();
    }

    void Start()
    {
        if (startOnAwake)
            StartTimer();
    }

    void Update()
    {
        if (!isRunning || isTimeUp)
            return;

        remainingTime -= Time.deltaTime;

        if (remainingTime <= 0f)
        {
            remainingTime = 0f;
            isRunning = false;
            isTimeUp = true;
            UpdateTimerDisplay();
            OnTimeUp();
            return;
        }

        UpdateTimerDisplay();
    }

    public void StartTimer() => isRunning = true;
    public void PauseTimer() => isRunning = false;

    public void ResetTimer()
    {
        remainingTime = totalTimeSeconds;
        isTimeUp = false;
        if (timeUpPanel != null)
            timeUpPanel.SetActive(false);
        UpdateTimerDisplay();
    }

    void UpdateTimerDisplay()
    {
        if (timerText == null) return;

        int minutes = Mathf.FloorToInt(remainingTime / 60f);
        int seconds = Mathf.FloorToInt(remainingTime % 60f);

        timerText.text = string.Format("TIME  {0:00}:{1:00}", minutes, seconds);

        if (timerBackground != null)
            timerBackground.color = remainingTime <= warningSeconds ? warningBgColor : normalBgColor;
    }

    void OnTimeUp()
    {
        if (audioSource != null && timeUpSound != null)
            audioSource.PlayOneShot(timeUpSound);

        Time.timeScale = 0f;

        if (timeUpPanel != null)
            timeUpPanel.SetActive(true);
    }

    public void RestartLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    void BuildTimerUI()
    {
        GameObject canvasObj = new GameObject("GameTimerCanvas");
        canvasObj.transform.SetParent(transform, false);

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 55;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        canvasObj.AddComponent<GraphicRaycaster>();

        // Lowered slightly from the top edge (0.86 - 0.93)
        GameObject badge = new GameObject("TimerBadge", typeof(RectTransform), typeof(Image));
        badge.transform.SetParent(canvasObj.transform, false);

        RectTransform rt = badge.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.41f, 0.86f);
        rt.anchorMax = new Vector2(0.59f, 0.93f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        timerBackground = badge.GetComponent<Image>();
        timerBackground.color = normalBgColor;

        GameObject accent = new GameObject("BottomAccent", typeof(RectTransform), typeof(Image));
        accent.transform.SetParent(badge.transform, false);
        RectTransform accentRT = accent.GetComponent<RectTransform>();
        accentRT.anchorMin = new Vector2(0f, 0f);
        accentRT.anchorMax = new Vector2(1f, 0.08f);
        accentRT.offsetMin = Vector2.zero;
        accentRT.offsetMax = Vector2.zero;
        accent.GetComponent<Image>().color = new Color(1f, 0.84f, 0.32f, 1f);

        GameObject textObj = new GameObject("TimerText", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObj.transform.SetParent(badge.transform, false);
        RectTransform textRT = textObj.GetComponent<RectTransform>();
        textRT.anchorMin = Vector2.zero;
        textRT.anchorMax = Vector2.one;
        textRT.offsetMin = Vector2.zero;
        textRT.offsetMax = Vector2.zero;

        timerText = textObj.GetComponent<TextMeshProUGUI>();
        timerText.text = "TIME  04:00";
        timerText.fontSize = 26;
        timerText.fontStyle = FontStyles.Bold;
        timerText.color = Color.white;
        timerText.alignment = TextAlignmentOptions.Center;

        // Time's Up Panel
        timeUpPanel = new GameObject("TimeUpPanel", typeof(RectTransform), typeof(Image));
        timeUpPanel.transform.SetParent(canvasObj.transform, false);
        RectTransform panelRT = timeUpPanel.GetComponent<RectTransform>();
        panelRT.anchorMin = new Vector2(0.30f, 0.32f);
        panelRT.anchorMax = new Vector2(0.70f, 0.68f);
        panelRT.offsetMin = Vector2.zero;
        panelRT.offsetMax = Vector2.zero;
        timeUpPanel.GetComponent<Image>().color = new Color(0.06f, 0.14f, 0.22f, 0.96f);

        GameObject msgObj = new GameObject("TimeUpText", typeof(RectTransform), typeof(TextMeshProUGUI));
        msgObj.transform.SetParent(timeUpPanel.transform, false);
        RectTransform msgRT = msgObj.GetComponent<RectTransform>();
        msgRT.anchorMin = new Vector2(0.08f, 0.42f);
        msgRT.anchorMax = new Vector2(0.92f, 0.88f);
        msgRT.offsetMin = Vector2.zero;
        msgRT.offsetMax = Vector2.zero;

        TMP_Text msgText = msgObj.GetComponent<TextMeshProUGUI>();
        msgText.text = "TIME'S UP!\n<size=24>You ran out of time.</size>";
        msgText.fontSize = 40;
        msgText.fontStyle = FontStyles.Bold;
        msgText.color = new Color(1f, 0.4f, 0.4f);
        msgText.alignment = TextAlignmentOptions.Center;

        GameObject btnObj = new GameObject("RestartButton", typeof(RectTransform), typeof(Image), typeof(Button));
        btnObj.transform.SetParent(timeUpPanel.transform, false);
        RectTransform btnRT = btnObj.GetComponent<RectTransform>();
        btnRT.anchorMin = new Vector2(0.25f, 0.14f);
        btnRT.anchorMax = new Vector2(0.75f, 0.32f);
        btnRT.offsetMin = Vector2.zero;
        btnRT.offsetMax = Vector2.zero;
        btnObj.GetComponent<Image>().color = new Color(0.18f, 0.65f, 0.34f);

        btnObj.GetComponent<Button>().onClick.AddListener(RestartLevel);

        GameObject btnTextObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        btnTextObj.transform.SetParent(btnObj.transform, false);
        RectTransform btRT = btnTextObj.GetComponent<RectTransform>();
        btRT.anchorMin = Vector2.zero;
        btRT.anchorMax = Vector2.one;
        btRT.offsetMin = Vector2.zero;
        btRT.offsetMax = Vector2.zero;

        TMP_Text btnLabel = btnTextObj.GetComponent<TextMeshProUGUI>();
        btnLabel.text = "TRY AGAIN";
        btnLabel.fontSize = 24;
        btnLabel.fontStyle = FontStyles.Bold;
        btnLabel.color = Color.white;
        btnLabel.alignment = TextAlignmentOptions.Center;

        timeUpPanel.SetActive(false);
    }
}
