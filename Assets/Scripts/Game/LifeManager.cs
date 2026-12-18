using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class LifeManager : MonoBehaviour
{
    public static LifeManager Instance { get; private set; }

    [Header("Life Settings")]
    public int maxLives = 3;
    public int currentLives = 3;
    public int penaltyPerLifeLost = 5;
    [Tooltip("Prevents losing multiple hearts in a single collision.")]
    public float hitCooldown = 1.5f;

    [Header("Heart Icons UI (drag Heart1, Heart2, Heart3 here)")]
    public Image[] heartImages;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip gameOverSound;

    [Header("Optional: Custom Game Over Panel (leave empty to auto-build)")]
    public GameObject gameOverPanel;

    private float lastHitTime = -10f;
    private bool isGameOver = false;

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

        audioSource.spatialBlend = 0f;          // Force 2D so it's always audible
        audioSource.mute = false;
        audioSource.volume = 1f;
        audioSource.ignoreListenerPause = true; // Play even if paused

        if (gameOverPanel == null)
            BuildGameOverUI();
    }

    void Start()
    {
        currentLives = maxLives;
        isGameOver = false;
        Time.timeScale = 1f;

        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

        UpdateHeartsUI();
    }

    public void LoseLife(int amount = 1)
    {
        if (isGameOver || currentLives <= 0)
            return;

        if (Time.time - lastHitTime < hitCooldown)
            return;

        lastHitTime = Time.time;

        currentLives = Mathf.Max(0, currentLives - amount);
        UpdateHeartsUI();

        if (ScoreManager.Instance != null)
        {
            ScoreManager.Instance.ApplyLifePenalty(penaltyPerLifeLost * amount);
        }

        if (currentLives <= 0)
        {
            HandleGameOver();
        }
    }

    public void RestoreLife(int amount = 1)
    {
        currentLives = Mathf.Min(maxLives, currentLives + amount);
        UpdateHeartsUI();
    }

    void UpdateHeartsUI()
    {
        if (heartImages == null) return;

        for (int i = 0; i < heartImages.Length; i++)
        {
            if (heartImages[i] != null)
                heartImages[i].enabled = i < currentLives;
        }
    }

    void HandleGameOver()
    {
        if (isGameOver) return;
        isGameOver = true;

        // Stop the countdown timer
        if (LevelTimer.Instance != null)
            LevelTimer.Instance.PauseTimer();

        // Play Game Over sound reliably in 2D
        if (gameOverSound != null)
        {
            audioSource.Stop();
            audioSource.clip = gameOverSound;
            audioSource.volume = 1f;
            audioSource.Play();
        }
        else
        {
            Debug.LogWarning("LifeManager: Game Over Sound clip is not assigned in the Inspector!");
        }

        if (gameOverPanel != null)
            gameOverPanel.SetActive(true);

        Time.timeScale = 0f;
    }

    public void RestartLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    void BuildGameOverUI()
    {
        GameObject canvasObj = new GameObject("GameOverCanvas");
        canvasObj.transform.SetParent(transform, false);

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 70;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        canvasObj.AddComponent<GraphicRaycaster>();

        gameOverPanel = new GameObject("GameOverPanel", typeof(RectTransform), typeof(Image));
        gameOverPanel.transform.SetParent(canvasObj.transform, false);
        RectTransform panelRT = gameOverPanel.GetComponent<RectTransform>();
        panelRT.anchorMin = new Vector2(0.30f, 0.30f);
        panelRT.anchorMax = new Vector2(0.70f, 0.70f);
        panelRT.offsetMin = Vector2.zero;
        panelRT.offsetMax = Vector2.zero;
        gameOverPanel.GetComponent<Image>().color = new Color(0.06f, 0.14f, 0.22f, 0.96f);

        GameObject msgObj = new GameObject("GameOverText", typeof(RectTransform), typeof(TextMeshProUGUI));
        msgObj.transform.SetParent(gameOverPanel.transform, false);
        RectTransform msgRT = msgObj.GetComponent<RectTransform>();
        msgRT.anchorMin = new Vector2(0.08f, 0.42f);
        msgRT.anchorMax = new Vector2(0.92f, 0.88f);
        msgRT.offsetMin = Vector2.zero;
        msgRT.offsetMax = Vector2.zero;

        TMP_Text msgText = msgObj.GetComponent<TextMeshProUGUI>();
        msgText.text = "GAME OVER\n<size=24>You lost all your lives.</size>";
        msgText.fontSize = 42;
        msgText.fontStyle = FontStyles.Bold;
        msgText.color = new Color(1f, 0.35f, 0.35f);
        msgText.alignment = TextAlignmentOptions.Center;

        GameObject btnObj = new GameObject("TryAgainButton", typeof(RectTransform), typeof(Image), typeof(Button));
        btnObj.transform.SetParent(gameOverPanel.transform, false);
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
        btnLabel.fontSize = 26;
        btnLabel.fontStyle = FontStyles.Bold;
        btnLabel.color = Color.white;
        btnLabel.alignment = TextAlignmentOptions.Center;

        gameOverPanel.SetActive(false);
    }
}
