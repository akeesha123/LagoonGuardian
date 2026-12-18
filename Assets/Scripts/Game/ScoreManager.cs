using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ScoreManager : MonoBehaviour
{
    public static ScoreManager Instance { get; private set; }

    [Header("Score Values")]
    public int collectScore = 0;
    public int sortingScore = 0;
    public int lifePenaltyTotal = 0;

    public int TotalScore => Mathf.Max(0, collectScore + sortingScore - lifePenaltyTotal);

    [Header("Top HUD Display")]
    public TMP_Text totalMarksText;
    public Sprite coinSprite;

    [Header("Sound Effects (Optional)")]
    public AudioSource audioSource;
    public AudioClip collectSound;
    public AudioClip lifeLostSound;

    // Runtime popup UI (created on a dedicated overlay canvas so it's always on top)
    private Canvas popupCanvas;
    private RectTransform popupContainer;
    private Image popupCoinImage;
    private TMP_Text popupText;
    private CanvasGroup popupGroup;
    private Coroutine popupRoutine;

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

        audioSource.spatialBlend = 0f; // Ensure 2D audible sound
        BuildPopupUI();
    }

    void Start()
    {
        UpdateHUD();
    }

    public void AddCollectMarks(int amount = 5)
    {
        collectScore += amount;
        PlaySound(collectSound);
        UpdateHUD();
        ShowPopup("+" + amount, new Color(1f, 0.85f, 0.2f), true);
    }

    public void AddSortingMarks(int amount)
    {
        sortingScore += amount;
        UpdateHUD();
    }

    // Call this from LifeManager when player loses a life -> shows RED -5 rising up
    public void ApplyLifePenalty(int penalty = 5)
    {
        lifePenaltyTotal += penalty;
        PlaySound(lifeLostSound);
        UpdateHUD();
        ShowPopup("-" + penalty, new Color(1f, 0.2f, 0.2f), false);
    }

    // Reusable popup for SortingManager (wrong bin / correct bin)
    public void ShowPopup(string text, Color color, bool showCoin = false)
    {
        if (popupContainer == null) return;

        if (popupRoutine != null)
            StopCoroutine(popupRoutine);

        popupRoutine = StartCoroutine(AnimatePopup(text, color, showCoin));
    }

    IEnumerator AnimatePopup(string text, Color color, bool showCoin)
    {
        popupText.text = text;
        popupText.color = color;

        if (popupCoinImage != null)
        {
            popupCoinImage.sprite = coinSprite;
            popupCoinImage.enabled = showCoin && (coinSprite != null);
        }

        popupContainer.gameObject.SetActive(true);
        popupGroup.alpha = 1f;

        Vector2 startPos = new Vector2(0f, -60f);
        Vector2 endPos = new Vector2(0f, 160f);
        popupContainer.anchoredPosition = startPos;

        float duration = 1.0f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float easeOut = 1f - (1f - t) * (1f - t);

            popupContainer.anchoredPosition = Vector2.Lerp(startPos, endPos, easeOut);
            popupGroup.alpha = 1f - Mathf.Pow(t, 2f);
            yield return null;
        }

        popupGroup.alpha = 0f;
        popupContainer.gameObject.SetActive(false);
    }

    public void UpdateHUD()
    {
        if (totalMarksText != null)
        {
            totalMarksText.text = "MARKS: " + TotalScore;
        }
    }

    void BuildPopupUI()
    {
        GameObject canvasObj = new GameObject("ScorePopupCanvas");
        canvasObj.transform.SetParent(transform, false);

        popupCanvas = canvasObj.AddComponent<Canvas>();
        popupCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        popupCanvas.sortingOrder = 50; // Always renders in front of HUD and Sorting Panel

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        GameObject go = new GameObject("ScorePopup", typeof(RectTransform), typeof(CanvasGroup));
        go.transform.SetParent(canvasObj.transform, false);

        popupContainer = go.GetComponent<RectTransform>();
        popupContainer.anchorMin = new Vector2(0.5f, 0.5f);
        popupContainer.anchorMax = new Vector2(0.5f, 0.5f);
        popupContainer.sizeDelta = new Vector2(220f, 80f);
        popupContainer.anchoredPosition = new Vector2(0f, -60f);

        popupGroup = go.GetComponent<CanvasGroup>();
        popupGroup.alpha = 0f;

        // Coin icon (left side, shown only for +5)
        GameObject coinObj = new GameObject("PopupCoin", typeof(RectTransform), typeof(Image));
        coinObj.transform.SetParent(go.transform, false);
        RectTransform coinRT = coinObj.GetComponent<RectTransform>();
        coinRT.anchorMin = new Vector2(0f, 0.08f);
        coinRT.anchorMax = new Vector2(0.38f, 0.92f);
        coinRT.offsetMin = Vector2.zero;
        coinRT.offsetMax = Vector2.zero;

        popupCoinImage = coinObj.GetComponent<Image>();
        popupCoinImage.preserveAspect = true;
        popupCoinImage.sprite = coinSprite;
        popupCoinImage.enabled = false;

        // +5 / -5 text
        GameObject textObj = new GameObject("PopupText", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObj.transform.SetParent(go.transform, false);
        RectTransform textRT = textObj.GetComponent<RectTransform>();
        textRT.anchorMin = new Vector2(0.38f, 0f);
        textRT.anchorMax = new Vector2(1f, 1f);
        textRT.offsetMin = Vector2.zero;
        textRT.offsetMax = Vector2.zero;

        popupText = textObj.GetComponent<TextMeshProUGUI>();
        popupText.text = "+5";
        popupText.fontSize = 54;
        popupText.fontStyle = FontStyles.Bold;
        popupText.alignment = TextAlignmentOptions.Center;

        go.SetActive(false);
    }

    void PlaySound(AudioClip clip)
    {
        if (audioSource != null && clip != null)
            audioSource.PlayOneShot(clip);
    }
}
