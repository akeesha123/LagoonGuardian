using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

public class Level2ObstaclePenalty : MonoBehaviour
{
    [Header("Level 2 Settings")]
    public int marks = 100;
    public int maxLives = 3;
    public int obstaclePenalty = 5;
    public float obstacleHitCooldown = 0.8f;
    public int targetRubbishCount = 20;
    public float timeLimitSeconds = 180f;

    [Header("Hearts & Game Over UI")]
    [Tooltip("Hiswa thibunoth smooth red heart sprite ekak auto hadenawa")]
    public Sprite heartSprite;

    public Color activeHeartColor = new Color(0.96f, 0.20f, 0.30f, 1f);
    public Color lostHeartColor = new Color(0.32f, 0.38f, 0.48f, 0.42f);

    [Header("Sorting & Time Bonus Marks")]
    public int correctSortBonus = 5;
    public int wrongSortPenalty = 5;
    public int timeLimitBonus = 5;

    [Header("Boat Bag & Human Hand-Over")]
    [Tooltip("Boat eka pitipasse thiyena garbage bag object eka (Hierarchy eken drag karanna)")]
    public Transform boatRubbishBag;

    [Tooltip("BoatRubbishBag slot eka hiswa thibunoth pamanak use wena local position")]
    public Vector3 fallbackBagLocalPosition = new Vector3(0.25f, 0.37f, 0.25f);

    [Tooltip("BoatRubbishBag slot eka hiswa thibunoth pamanak use wena local scale")]
    public Vector3 fallbackBagLocalScale = new Vector3(0.125f, 0.125f, 0.125f);

    [Tooltip("Collector ge atha (hand2 / hand1 / WorkerHandTarget)")]
    public Transform workerHandTarget;

    [Tooltip("Original kunu karakavila bag ekata watenna ganna welawa")]
    public float pullToBagDuration = 0.65f;

    [Tooltip("Bag eka watenna kalin uda yanna arc height eka")]
    public float pullArcHeight = 0.65f;

    [Tooltip("Bag eka collector ge atha gawata drag wela yanna ganna welawa")]
    public float handOverDuration = 1.0f;

    [Tooltip("Hand position ekata sapekshawa bag eka yana position offset eka (X, Y, Z)")]
    public Vector3 handOverPositionOffset = new Vector3(0f, 0.35f, 0f);

    [Header("Real Waste & Bin Sprites (PNG / Sprite Drag Karanna)")]
    [Tooltip("Hiswa thibunoth detailed bin graphic auto hadenawa")]
    public Sprite plasticBinSprite;
    public Sprite metalBinSprite;
    public Sprite generalBinSprite;

    [Tooltip("Hiswa thibunoth detailed waste item graphic auto hadenawa")]
    public Sprite plasticItemSprite;
    public Sprite metalItemSprite;
    public Sprite generalItemSprite;

    [Header("Sorting Drop Sound")]
    [Tooltip("Kunu item ekak bin ekata watunama play wena sound clip eka (hiswa thibunoth auto pop sound play wenawa)")]
    public AudioClip sortDropSound;

    [Range(0f, 1f)]
    public float sortDropSoundVolume = 0.9f;

    [Header("Summary Before Video")]
    [Tooltip("Video ekata kalin summary eka auto video ekata yanna one nam tick karanna")]
    public bool autoProceedFromSummary = false;

    [Tooltip("Auto proceed tick karala thiyenawanam summary eka penna inna thappara ganana")]
    public float summaryAutoDelaySeconds = 3f;

    [Header("Level Transition & Cutscene Video")]
    [Tooltip("Level 3 Scene name (Build Profiles / Scene List wala thiyena nama)")]
    public string nextLevelSceneName = "Lagoon_Level3";

    [Tooltip("Full screen video play wena RawImage UI object eka")]
    public GameObject videoScreenObject;

    [Tooltip("Recycle video play karana VideoPlayer component eka")]
    public VideoPlayer recycleVideoPlayer;

    [Tooltip("Video screen eka auto full-screen karanna tick karanna")]
    public bool stretchVideoToFullScreen = true;

    [Tooltip("Video clip ekak nathnam test karanna tick karanna")]
    public bool skipVideoIfMissing = true;

    [Tooltip("Video nathiwa test karaddi button eka penna inna thappara ganana")]
    public float fallbackDelaySeconds = 2f;

    [Header("UI Reference")]
    public Text statusText;

    private struct CollectedRubbishItem
    {
        public string itemName;
        public WasteCategory category;

        public CollectedRubbishItem(string name, WasteCategory cat)
        {
            itemName = name;
            category = cat;
        }
    }

    private class DraggableRubbishCard : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public int itemIndex;
        public WasteCategory actualCategory;

        [System.NonSerialized]
        public WasteCategory? placedCategory = null;

        private Level2ObstaclePenalty owner;
        private Canvas rootCanvas;
        private RectTransform rectTransform;
        private CanvasGroup canvasGroup;
        private Vector2 startAnchoredPos;

        public void Initialize(Level2ObstaclePenalty ownerManager, int index, WasteCategory category, Canvas canvas)
        {
            owner = ownerManager;
            itemIndex = index;
            actualCategory = category;
            rootCanvas = canvas;

            rectTransform = GetComponent<RectTransform>();
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }

        public void ConsumeIntoBin(WasteCategory binCat)
        {
            placedCategory = binCat;
            if (owner != null)
            {
                owner.PlaySortDropSound();
                owner.OnRubbishCardStateChanged();
            }
            gameObject.SetActive(false);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (owner == null || !owner.isSortingActive || placedCategory.HasValue) return;

            startAnchoredPos = rectTransform.anchoredPosition;
            canvasGroup.blocksRaycasts = false;
            transform.SetAsLastSibling();
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (owner == null || !owner.isSortingActive || placedCategory.HasValue || rootCanvas == null) return;

            rectTransform.anchoredPosition += eventData.delta / rootCanvas.scaleFactor;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (owner == null || !owner.isSortingActive || placedCategory.HasValue) return;

            canvasGroup.blocksRaycasts = true;

            WasteCategory? droppedBin = owner.GetBinUnderScreenPosition(eventData.position);
            if (droppedBin.HasValue)
            {
                ConsumeIntoBin(droppedBin.Value);
            }
            else
            {
                rectTransform.anchoredPosition = startAnchoredPos;
            }
        }
    }

    private readonly List<CollectedRubbishItem> collectedItems = new List<CollectedRubbishItem>();
    private readonly List<DraggableRubbishCard> spawnedCards = new List<DraggableRubbishCard>();
    private readonly Dictionary<WasteCategory, RectTransform> binRects = new Dictionary<WasteCategory, RectTransform>();
    private readonly Dictionary<string, Sprite> generatedSprites = new Dictionary<string, Sprite>();
    private readonly HashSet<GameObject> consumingRubbishObjects = new HashSet<GameObject>();
    private readonly List<Image> heartImages = new List<Image>();

    private int currentLives;
    private float nextAllowedObstacleHitTime = 0f;
    private bool isSortingActive = false;
    private bool isHandingOverBag = false;
    private int collectedRubbish = 0;
    private float remainingTime;
    private bool isGameEnded = false;
    private bool isTransitioningToNextLevel = false;
    private Coroutine autoSummaryCoroutine;
    private Vector3 bagBaseScale = Vector3.one;
    private Vector3 bagBaseLocalPos;
    private Quaternion bagBaseLocalRot;

    private AudioSource sfxAudioSource;
    private AudioClip fallbackDropClip;

    private CursorLockMode previousLockMode;
    private bool previousCursorVisible;

    private GameObject hudContainerObj;
    private Text hudMarksText;
    private Text hudRubbishText;
    private Text hudTimeText;
    private Text hudBannerText;

    private GameObject heartsBarObj;
    private GameObject gameOverCardObj;
    private Text gameOverReasonText;
    private Button retryGameButton;

    private GameObject goToLevel3ButtonObj;
    private Button goToLevel3Button;

    private GameObject sortingPanelObj;
    private RectTransform itemsAreaRect;
    private Text sortingTitleText;
    private Text sortingFeedbackText;
    private Text sortingMarksText;
    private Button finishSortingButton;

    private GameObject summaryCardObj;
    private Text summaryHeaderText;
    private Text summaryDetailsText;
    private Text summaryMarksText;
    private Text summaryRatingText;
    private Button continueToVideoButton;

    private void Start()
    {
        currentLives = Mathf.Max(1, maxLives);
        remainingTime = timeLimitSeconds;
        SetupBoatBagReference();
        SetupDropAudio();

        EnsureEventSystemExists();
        EnsureProceduralSpritesReady();
        CreateStyledHudAtRuntime();
        CreateTopHeartsBarAtRuntime();
        CreateGameOverUIAtRuntime();
        CreateGoToLevel3ButtonAtRuntime();
        CreateSortingUIAtRuntime();
        CreateSummaryCardAtRuntime();

        if (videoScreenObject != null)
        {
            if (stretchVideoToFullScreen)
            {
                ApplyFullScreenRect(videoScreenObject);
            }
            videoScreenObject.SetActive(false);
        }

        if (recycleVideoPlayer != null)
        {
            recycleVideoPlayer.loopPointReached += OnRecycleVideoFinished;
        }

        RefreshHeartsVisuals();
        UpdateStatusUI();
    }

    private void OnDestroy()
    {
        if (recycleVideoPlayer != null)
        {
            recycleVideoPlayer.loopPointReached -= OnRecycleVideoFinished;
        }

        if (goToLevel3Button != null)
        {
            goToLevel3Button.onClick.RemoveListener(LoadLevel3);
        }

        if (finishSortingButton != null)
        {
            finishSortingButton.onClick.RemoveListener(EvaluateAndFinishSorting);
        }

        if (continueToVideoButton != null)
        {
            continueToVideoButton.onClick.RemoveListener(OnContinueFromSummaryClicked);
        }

        if (retryGameButton != null)
        {
            retryGameButton.onClick.RemoveListener(RestartCurrentLevel);
        }
    }

    private void CreateStyledHudAtRuntime()
    {
        if (statusText != null)
        {
            statusText.gameObject.SetActive(false);
        }

        if (hudContainerObj != null) return;

        GameObject existing = GameObject.Find("Level2StyledHUD");
        if (existing != null)
        {
            Destroy(existing);
        }

        Canvas targetCanvas = GetOrCreateCanvas();
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        hudContainerObj = new GameObject("Level2StyledHUD");
        hudContainerObj.transform.SetParent(targetCanvas.transform, false);

        RectTransform hudRect = hudContainerObj.AddComponent<RectTransform>();
        hudRect.anchorMin = new Vector2(0f, 1f);
        hudRect.anchorMax = new Vector2(0f, 1f);
        hudRect.pivot = new Vector2(0f, 1f);
        hudRect.anchoredPosition = new Vector2(18f, -14f);
        hudRect.sizeDelta = new Vector2(540f, 52f);

        Image hudBg = hudContainerObj.AddComponent<Image>();
        hudBg.color = new Color(0.05f, 0.10f, 0.18f, 0.82f);

        hudMarksText = CreateHudSlotText(hudContainerObj.transform, "MarksSlot",
            new Vector2(0.02f, 0.08f), new Vector2(0.32f, 0.92f),
            new Color(1.00f, 0.85f, 0.28f, 1f), font);

        hudRubbishText = CreateHudSlotText(hudContainerObj.transform, "RubbishSlot",
            new Vector2(0.34f, 0.08f), new Vector2(0.70f, 0.92f),
            new Color(0.42f, 0.94f, 0.68f, 1f), font);

        hudTimeText = CreateHudSlotText(hudContainerObj.transform, "TimeSlot",
            new Vector2(0.72f, 0.08f), new Vector2(0.98f, 0.92f),
            new Color(0.62f, 0.88f, 1.00f, 1f), font);

        GameObject bannerGO = new GameObject("HudAlertBanner");
        bannerGO.transform.SetParent(targetCanvas.transform, false);
        RectTransform bannerRect = bannerGO.AddComponent<RectTransform>();
        bannerRect.anchorMin = new Vector2(0.5f, 1f);
        bannerRect.anchorMax = new Vector2(0.5f, 1f);
        bannerRect.pivot = new Vector2(0.5f, 1f);
        bannerRect.anchoredPosition = new Vector2(0f, -72f);
        bannerRect.sizeDelta = new Vector2(660f, 38f);

        Image bannerBg = bannerGO.AddComponent<Image>();
        bannerBg.color = new Color(0.06f, 0.14f, 0.24f, 0.88f);

        GameObject bTxtGO = new GameObject("BannerText");
        bTxtGO.transform.SetParent(bannerGO.transform, false);
        RectTransform bTxtRect = bTxtGO.AddComponent<RectTransform>();
        bTxtRect.anchorMin = Vector2.zero;
        bTxtRect.anchorMax = Vector2.one;
        bTxtRect.offsetMin = new Vector2(12f, 2f);
        bTxtRect.offsetMax = new Vector2(-12f, -2f);

        hudBannerText = bTxtGO.AddComponent<Text>();
        hudBannerText.alignment = TextAnchor.MiddleCenter;
        hudBannerText.color = new Color(1.00f, 0.92f, 0.45f, 1f);
        hudBannerText.fontSize = 17;
        hudBannerText.fontStyle = FontStyle.Bold;
        hudBannerText.font = font;
        bannerGO.SetActive(false);
    }

    private Text CreateHudSlotText(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Color color, Font font)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rect = go.AddComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Text txt = go.AddComponent<Text>();
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = color;
        txt.fontSize = 18;
        txt.fontStyle = FontStyle.Bold;
        txt.font = font;
        return txt;
    }

    private Sprite GetEffectiveHeartSprite()
    {
        if (heartSprite != null) return heartSprite;

        if (!generatedSprites.ContainsKey("Heart"))
        {
            generatedSprites["Heart"] = BuildSmoothHeartSprite();
        }
        return generatedSprites["Heart"];
    }

    private Sprite BuildSmoothHeartSprite()
    {
        int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color clear = new Color(0, 0, 0, 0);
        Color heartRed = new Color(0.96f, 0.18f, 0.28f, 1f);
        Color darkEdge = new Color(0.62f, 0.06f, 0.14f, 1f);
        Color shine = new Color(1.00f, 0.72f, 0.76f, 1f);

        Vector2 leftLobeCenter = new Vector2(44f, 76f);
        Vector2 rightLobeCenter = new Vector2(84f, 76f);
        float lobeRadius = 24f;

        Vector2 vTopLeft = new Vector2(20f, 76f);
        Vector2 vTopRight = new Vector2(108f, 76f);
        Vector2 vTip = new Vector2(64f, 20f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x, y);
                bool inLeftLobe = Vector2.Distance(p, leftLobeCenter) <= lobeRadius;
                bool inRightLobe = Vector2.Distance(p, rightLobeCenter) <= lobeRadius;
                bool inLowerTri = PointInTriangle(p, vTopLeft, vTopRight, vTip) && (y <= 78f);

                bool inside = inLeftLobe || inRightLobe || inLowerTri;
                if (!inside)
                {
                    tex.SetPixel(x, y, clear);
                    continue;
                }

                float distLeftEdge = lobeRadius - Vector2.Distance(p, leftLobeCenter);
                float distRightEdge = lobeRadius - Vector2.Distance(p, rightLobeCenter);
                bool nearRim = (inLeftLobe && distLeftEdge < 2.2f) || (inRightLobe && distRightEdge < 2.2f);
                bool isShine = Vector2.Distance(p, new Vector2(38f, 84f)) <= 6.5f;

                if (isShine)
                    tex.SetPixel(x, y, shine);
                else if (nearRim)
                    tex.SetPixel(x, y, darkEdge);
                else
                    tex.SetPixel(x, y, heartRed);
            }
        }

        tex.Apply();
        tex.filterMode = FilterMode.Bilinear;
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private bool PointInTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float d1 = Sign(p, a, b);
        float d2 = Sign(p, b, c);
        float d3 = Sign(p, c, a);
        bool hasNeg = (d1 < 0f) || (d2 < 0f) || (d3 < 0f);
        bool hasPos = (d1 > 0f) || (d2 > 0f) || (d3 > 0f);
        return !(hasNeg && hasPos);
    }

    private float Sign(Vector2 p1, Vector2 p2, Vector2 p3)
    {
        return (p1.x - p3.x) * (p2.y - p3.y) - (p2.x - p3.x) * (p1.y - p3.y);
    }

    private void CreateTopHeartsBarAtRuntime()
    {
        if (heartsBarObj != null) return;

        GameObject existing = GameObject.Find("HeartsTopBar");
        if (existing != null)
        {
            Destroy(existing);
        }

        Canvas targetCanvas = GetOrCreateCanvas();
        int count = Mathf.Max(1, maxLives);
        float heartSize = 36f;
        float spacing = 8f;
        float padX = 16f;
        float totalWidth = count * heartSize + Mathf.Max(0, count - 1) * spacing + padX * 2f;

        heartsBarObj = new GameObject("HeartsTopBar");
        heartsBarObj.transform.SetParent(targetCanvas.transform, false);

        RectTransform barRect = heartsBarObj.AddComponent<RectTransform>();
        barRect.anchorMin = new Vector2(1f, 1f);
        barRect.anchorMax = new Vector2(1f, 1f);
        barRect.pivot = new Vector2(1f, 1f);
        barRect.anchoredPosition = new Vector2(-18f, -14f);
        barRect.sizeDelta = new Vector2(totalWidth, 52f);

        Image barBg = heartsBarObj.AddComponent<Image>();
        barBg.color = new Color(0.05f, 0.10f, 0.18f, 0.82f);

        heartImages.Clear();
        Sprite spriteToUse = GetEffectiveHeartSprite();

        for (int i = 0; i < count; i++)
        {
            GameObject hGO = new GameObject($"Heart_{i + 1}");
            hGO.transform.SetParent(heartsBarObj.transform, false);

            RectTransform hRect = hGO.AddComponent<RectTransform>();
            hRect.anchorMin = new Vector2(0f, 0.5f);
            hRect.anchorMax = new Vector2(0f, 0.5f);
            hRect.pivot = new Vector2(0f, 0.5f);
            hRect.sizeDelta = new Vector2(heartSize, heartSize);
            hRect.anchoredPosition = new Vector2(padX + i * (heartSize + spacing), 0f);

            Image hImg = hGO.AddComponent<Image>();
            hImg.sprite = spriteToUse;
            hImg.preserveAspect = true;
            hImg.color = activeHeartColor;

            heartImages.Add(hImg);
        }
    }

    private void RefreshHeartsVisuals()
    {
        for (int i = 0; i < heartImages.Count; i++)
        {
            if (heartImages[i] == null) continue;
            bool isAlive = i < currentLives;
            heartImages[i].color = isAlive ? activeHeartColor : lostHeartColor;
            heartImages[i].transform.localScale = isAlive ? Vector3.one : Vector3.one * 0.85f;
        }
    }

    private void CreateGameOverUIAtRuntime()
    {
        if (gameOverCardObj != null) return;

        GameObject existing = GameObject.Find("GameOverCard");
        if (existing != null)
        {
            Destroy(existing);
        }

        Canvas targetCanvas = GetOrCreateCanvas();
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        gameOverCardObj = new GameObject("GameOverCard");
        gameOverCardObj.transform.SetParent(targetCanvas.transform, false);
        gameOverCardObj.transform.SetAsLastSibling();

        RectTransform cardRect = gameOverCardObj.AddComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.pivot = new Vector2(0.5f, 0.5f);
        cardRect.sizeDelta = new Vector2(540f, 280f);
        cardRect.anchoredPosition = Vector2.zero;

        Image cardBg = gameOverCardObj.AddComponent<Image>();
        cardBg.color = new Color(0.05f, 0.09f, 0.16f, 0.96f);

        GameObject titleGO = new GameObject("GameOverTitle");
        titleGO.transform.SetParent(gameOverCardObj.transform, false);
        RectTransform titleRect = titleGO.AddComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.05f, 0.62f);
        titleRect.anchorMax = new Vector2(0.95f, 0.92f);
        titleRect.offsetMin = Vector2.zero;
        titleRect.offsetMax = Vector2.zero;

        Text titleTxt = titleGO.AddComponent<Text>();
        titleTxt.text = "GAME OVER";
        titleTxt.alignment = TextAnchor.MiddleCenter;
        titleTxt.color = new Color(0.98f, 0.25f, 0.32f, 1f);
        titleTxt.fontSize = 36;
        titleTxt.fontStyle = FontStyle.Bold;
        titleTxt.font = font;

        GameObject reasonGO = new GameObject("GameOverReason");
        reasonGO.transform.SetParent(gameOverCardObj.transform, false);
        RectTransform reasonRect = reasonGO.AddComponent<RectTransform>();
        reasonRect.anchorMin = new Vector2(0.05f, 0.36f);
        reasonRect.anchorMax = new Vector2(0.95f, 0.62f);
        reasonRect.offsetMin = Vector2.zero;
        reasonRect.offsetMax = Vector2.zero;

        gameOverReasonText = reasonGO.AddComponent<Text>();
        gameOverReasonText.text = "All 3 hearts lost!";
        gameOverReasonText.alignment = TextAnchor.MiddleCenter;
        gameOverReasonText.color = Color.white;
        gameOverReasonText.fontSize = 20;
        gameOverReasonText.font = font;

        GameObject retryBtnGO = new GameObject("RetryButton");
        retryBtnGO.transform.SetParent(gameOverCardObj.transform, false);
        RectTransform retryRect = retryBtnGO.AddComponent<RectTransform>();
        retryRect.anchorMin = new Vector2(0.5f, 0.18f);
        retryRect.anchorMax = new Vector2(0.5f, 0.18f);
        retryRect.pivot = new Vector2(0.5f, 0.5f);
        retryRect.sizeDelta = new Vector2(220f, 54f);
        retryRect.anchoredPosition = Vector2.zero;

        Image retryImg = retryBtnGO.AddComponent<Image>();
        retryImg.color = new Color(0.11f, 0.68f, 0.38f, 1f);

        retryGameButton = retryBtnGO.AddComponent<Button>();
        retryGameButton.targetGraphic = retryImg;
        retryGameButton.onClick.AddListener(RestartCurrentLevel);

        GameObject retryTxtGO = new GameObject("Label");
        retryTxtGO.transform.SetParent(retryBtnGO.transform, false);
        RectTransform rTxtRect = retryTxtGO.AddComponent<RectTransform>();
        rTxtRect.anchorMin = Vector2.zero;
        rTxtRect.anchorMax = Vector2.one;
        rTxtRect.offsetMin = Vector2.zero;
        rTxtRect.offsetMax = Vector2.zero;

        Text retryTxt = retryTxtGO.AddComponent<Text>();
        retryTxt.text = "Retry";
        retryTxt.alignment = TextAnchor.MiddleCenter;
        retryTxt.color = Color.white;
        retryTxt.fontSize = 22;
        retryTxt.fontStyle = FontStyle.Bold;
        retryTxt.font = font;

        gameOverCardObj.SetActive(false);
    }

    public void RestartCurrentLevel()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void SetupDropAudio()
    {
        sfxAudioSource = GetComponent<AudioSource>();
        if (sfxAudioSource == null)
        {
            sfxAudioSource = gameObject.AddComponent<AudioSource>();
        }
        sfxAudioSource.playOnAwake = false;
        sfxAudioSource.spatialBlend = 0f;

        if (fallbackDropClip == null)
        {
            int sampleRate = 44100;
            float duration = 0.14f;
            int sampleCount = Mathf.CeilToInt(sampleRate * duration);
            fallbackDropClip = AudioClip.Create("SortingDropPop", sampleCount, 1, sampleRate, false);

            float[] samples = new float[sampleCount];
            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleCount;
                float freq = Mathf.Lerp(260f, 640f, t);
                float env = Mathf.Sin(t * Mathf.PI) * (1f - t * 0.5f);
                samples[i] = Mathf.Sin(2f * Mathf.PI * freq * ((float)i / sampleRate)) * env * 0.55f;
            }
            fallbackDropClip.SetData(samples, 0);
        }
    }

    private void PlaySortDropSound()
    {
        if (sfxAudioSource == null)
        {
            SetupDropAudio();
        }
        AudioClip clipToPlay = sortDropSound != null ? sortDropSound : fallbackDropClip;
        if (clipToPlay != null && sfxAudioSource != null)
        {
            sfxAudioSource.PlayOneShot(clipToPlay, sortDropSoundVolume);
        }
    }

    private void SetupBoatBagReference()
    {
        if (boatRubbishBag == null)
        {
            GameObject existingBag = GameObject.Find("garbage bag");
            if (existingBag != null)
            {
                boatRubbishBag = existingBag.transform;
            }
        }

        if (boatRubbishBag == null)
        {
            GameObject bagGO = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bagGO.name = "BoatRubbishBag";
            bagGO.transform.SetParent(transform, false);
            bagGO.transform.localPosition = fallbackBagLocalPosition;
            bagGO.transform.localScale = fallbackBagLocalScale;

            Collider col = bagGO.GetComponent<Collider>();
            if (col != null) Destroy(col);

            Renderer rend = bagGO.GetComponent<Renderer>();
            if (rend != null) rend.material.color = new Color(0.18f, 0.58f, 0.30f, 1f);

            boatRubbishBag = bagGO.transform;
        }

        bagBaseLocalPos = boatRubbishBag.localPosition;
        bagBaseLocalRot = boatRubbishBag.localRotation;
        bagBaseScale = boatRubbishBag.localScale;
    }

    private GameObject FindNearestRubbishObject()
    {
        GameObject rubbishParent = GameObject.Find("Rubbish");
        GameObject bestObj = null;
        float bestDist = float.MaxValue;

        if (rubbishParent != null)
        {
            Transform[] children = rubbishParent.GetComponentsInChildren<Transform>(true);
            foreach (var t in children)
            {
                if (t == rubbishParent.transform || t == null) continue;
                GameObject go = t.gameObject;
                if (consumingRubbishObjects.Contains(go)) continue;
                if (t.parent != rubbishParent.transform) continue;

                float d = Vector3.Distance(transform.position, t.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    bestObj = go;
                }
            }
        }

        return bestObj;
    }

    private void DisablePhysicsAndScriptsForAnimation(GameObject obj)
    {
        if (obj == null) return;

        Collider[] cols = obj.GetComponentsInChildren<Collider>(true);
        foreach (var c in cols)
        {
            c.enabled = false;
        }

        Rigidbody[] rbs = obj.GetComponentsInChildren<Rigidbody>(true);
        foreach (var rb in rbs)
        {
            rb.isKinematic = true;
            rb.detectCollisions = false;
        }

        MonoBehaviour[] behaviours = obj.GetComponentsInChildren<MonoBehaviour>(true);
        foreach (var mb in behaviours)
        {
            if (mb != null)
            {
                mb.enabled = false;
            }
        }
    }

    private IEnumerator AnimateOriginalRubbishSpinningIntoBag(GameObject rubbishObj)
    {
        if (rubbishObj == null || boatRubbishBag == null) yield break;
        if (consumingRubbishObjects.Contains(rubbishObj)) yield break;

        consumingRubbishObjects.Add(rubbishObj);
        rubbishObj.SetActive(true);
        DisablePhysicsAndScriptsForAnimation(rubbishObj);

        Transform t = rubbishObj.transform;
        t.SetParent(null, true);

        Vector3 startPos = t.position;
        Vector3 startScale = t.localScale;
        float elapsed = 0f;

        while (elapsed < pullToBagDuration && t != null && boatRubbishBag != null)
        {
            elapsed += Time.deltaTime;
            float u = Mathf.Clamp01(elapsed / pullToBagDuration);
            float smooth = u * u * (3f - 2f * u);

            Vector3 targetPos = boatRubbishBag.position + Vector3.up * 0.10f;
            Vector3 linearPos = Vector3.Lerp(startPos, targetPos, smooth);
            float arcOffset = 4f * u * (1f - u) * pullArcHeight;
            t.position = linearPos + Vector3.up * arcOffset;

            t.Rotate(new Vector3(420f, 680f, 320f) * Time.deltaTime, Space.Self);

            float scaleFactor = Mathf.Lerp(1f, 0.22f, smooth);
            t.localScale = startScale * scaleFactor;

            yield return null;
        }

        consumingRubbishObjects.Remove(rubbishObj);

        if (rubbishObj != null)
        {
            Destroy(rubbishObj);
        }

        if (boatRubbishBag != null)
        {
            float fillRatio = Mathf.Clamp01((float)collectedRubbish / Mathf.Max(1, targetRubbishCount));
            Vector3 filledScale = bagBaseScale * Mathf.Lerp(1.0f, 1.25f, fillRatio);
            boatRubbishBag.localScale = filledScale * 1.12f;
            yield return new WaitForSeconds(0.10f);
            if (boatRubbishBag != null)
            {
                boatRubbishBag.localScale = filledScale;
            }
        }
    }

    private Transform ResolveWorkerHandTarget()
    {
        if (workerHandTarget != null) return workerHandTarget;

        GameObject collectorObj = GameObject.Find("NewCollector");
        if (collectorObj != null)
        {
            Transform[] parts = collectorObj.GetComponentsInChildren<Transform>(true);
            foreach (var part in parts)
            {
                string n = part.name.ToLower();
                if (n.Contains("hand2") || n.Contains("hand") || n.Contains("workerhandtarget"))
                {
                    return part;
                }
            }
            return collectorObj.transform;
        }

        GameObject stationObj = GameObject.FindGameObjectWithTag("RecyclingStation");
        if (stationObj != null)
        {
            return stationObj.transform;
        }

        return null;
    }

    private IEnumerator HandOverBagToWorkerAndStartSorting()
    {
        if (isHandingOverBag) yield break;
        isHandingOverBag = true;

        var controller = GetComponent<Level2BoatController>();
        if (controller != null)
        {
            controller.enabled = false;
        }

        Transform targetHand = ResolveWorkerHandTarget();

        if (boatRubbishBag != null && targetHand != null)
        {
            Vector3 startWorldPos = boatRubbishBag.position;
            Quaternion startWorldRot = boatRubbishBag.rotation;
            Vector3 startWorldScale = boatRubbishBag.lossyScale;

            boatRubbishBag.SetParent(null, true);
            boatRubbishBag.localScale = startWorldScale;

            float elapsed = 0f;
            while (elapsed < handOverDuration && targetHand != null)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / handOverDuration);
                float smooth = t * t * (3f - 2f * t);

                Vector3 handWorldGoal = targetHand.position + handOverPositionOffset;
                boatRubbishBag.position = Vector3.Lerp(startWorldPos, handWorldGoal, smooth);
                boatRubbishBag.rotation = Quaternion.Slerp(startWorldRot, targetHand.rotation, smooth * 0.6f);

                yield return null;
            }

            if (targetHand != null)
            {
                boatRubbishBag.position = targetHand.position + handOverPositionOffset;
                boatRubbishBag.localScale = startWorldScale;
            }

            yield return new WaitForSeconds(0.55f);

            if (boatRubbishBag != null)
            {
                boatRubbishBag.SetParent(transform, false);
                boatRubbishBag.localPosition = bagBaseLocalPos;
                boatRubbishBag.localRotation = bagBaseLocalRot;
                boatRubbishBag.localScale = bagBaseScale;
            }
        }
        else
        {
            yield return new WaitForSeconds(0.45f);
        }

        isHandingOverBag = false;
        StartWasteSorting();
    }

    private void EnsureProceduralSpritesReady()
    {
        if (!generatedSprites.ContainsKey("PlasticBin"))
            generatedSprites["PlasticBin"] = BuildDetailedBinSprite(
                new Color(0.14f, 0.58f, 0.96f, 1f),
                new Color(0.06f, 0.30f, 0.58f, 1f),
                new Color(0.78f, 0.94f, 1.00f, 1f));

        if (!generatedSprites.ContainsKey("MetalBin"))
            generatedSprites["MetalBin"] = BuildDetailedBinSprite(
                new Color(0.95f, 0.62f, 0.14f, 1f),
                new Color(0.56f, 0.30f, 0.04f, 1f),
                new Color(1.00f, 0.92f, 0.68f, 1f));

        if (!generatedSprites.ContainsKey("GeneralBin"))
            generatedSprites["GeneralBin"] = BuildDetailedBinSprite(
                new Color(0.24f, 0.76f, 0.38f, 1f),
                new Color(0.08f, 0.42f, 0.18f, 1f),
                new Color(0.80f, 0.98f, 0.85f, 1f));

        if (!generatedSprites.ContainsKey("PlasticItem"))
            generatedSprites["PlasticItem"] = BuildDetailedPlasticBottleSprite();

        if (!generatedSprites.ContainsKey("MetalItem"))
            generatedSprites["MetalItem"] = BuildDetailedMetalCanSprite();

        if (!generatedSprites.ContainsKey("GeneralItem"))
            generatedSprites["GeneralItem"] = BuildDetailedGeneralBagSprite();
    }

    private Sprite BuildDetailedBinSprite(Color bodyColor, Color darkTrim, Color accentLight)
    {
        int w = 160, h = 160;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color clear = new Color(0, 0, 0, 0);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float t = Mathf.Clamp01((y - 18f) / 96f);
                float halfWidth = Mathf.Lerp(34f, 48f, t);
                bool inBody = (y >= 18 && y <= 114) && Mathf.Abs(x - 80f) <= halfWidth;
                bool inLid = (y >= 115 && y <= 132) && Mathf.Abs(x - 80f) <= 52f;
                bool inTopHandle = (y >= 133 && y <= 141) && Mathf.Abs(x - 80f) <= 22f;
                bool inSideHandle = (y >= 98 && y <= 108) && Mathf.Abs(Mathf.Abs(x - 80f) - (halfWidth + 4f)) <= 4f;
                bool inWheel = (y >= 10 && y <= 20) && Mathf.Abs(Mathf.Abs(x - 80f) - 30f) <= 7f;

                bool inVerticalRib = inBody && (y >= 30 && y <= 100) &&
                    (Mathf.Abs(x - 62f) <= 2.5f || Mathf.Abs(x - 80f) <= 2.5f || Mathf.Abs(x - 98f) <= 2.5f);

                bool inHighlight = inBody && (y >= 26 && y <= 106) && (x >= 44 && x <= 52);

                if (inWheel) tex.SetPixel(x, y, darkTrim);
                else if (inTopHandle || inSideHandle || inLid) tex.SetPixel(x, y, darkTrim);
                else if (inVerticalRib) tex.SetPixel(x, y, darkTrim);
                else if (inHighlight) tex.SetPixel(x, y, accentLight);
                else if (inBody) tex.SetPixel(x, y, bodyColor);
                else tex.SetPixel(x, y, clear);
            }
        }

        tex.Apply();
        tex.filterMode = FilterMode.Bilinear;
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
    }

    private Sprite BuildDetailedPlasticBottleSprite()
    {
        int w = 160, h = 160;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color clear = new Color(0, 0, 0, 0);
        Color capColor = new Color(0.08f, 0.36f, 0.72f, 1f);
        Color bottleBlue = new Color(0.24f, 0.76f, 0.98f, 1f);
        Color labelWhite = new Color(0.92f, 0.98f, 1.00f, 1f);
        Color shineWhite = new Color(1.00f, 1.00f, 1.00f, 1f);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                bool cap = (y >= 124 && y <= 140) && Mathf.Abs(x - 80f) <= 15f;
                bool neck = (y >= 102 && y <= 123) && Mathf.Abs(x - 80f) <= 21f;
                bool body = (y >= 20 && y <= 101) && Mathf.Abs(x - 80f) <= 36f;
                bool labelBand = body && (y >= 46 && y <= 74) && Mathf.Abs(x - 80f) <= 35f;
                bool shine = (body || neck) && (x >= 52 && x <= 59) && (y >= 26 && y <= 116);

                if (cap) tex.SetPixel(x, y, capColor);
                else if (shine) tex.SetPixel(x, y, shineWhite);
                else if (labelBand) tex.SetPixel(x, y, labelWhite);
                else if (neck || body) tex.SetPixel(x, y, bottleBlue);
                else tex.SetPixel(x, y, clear);
            }
        }

        tex.Apply();
        tex.filterMode = FilterMode.Bilinear;
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
    }

    private Sprite BuildDetailedMetalCanSprite()
    {
        int w = 160, h = 160;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color clear = new Color(0, 0, 0, 0);
        Color silverRim = new Color(0.86f, 0.88f, 0.92f, 1f);
        Color canAmber = new Color(0.95f, 0.58f, 0.14f, 1f);
        Color stripeDark = new Color(0.58f, 0.28f, 0.04f, 1f);
        Color shineLight = new Color(1.00f, 0.94f, 0.76f, 1f);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                bool canBody = (y >= 24 && y <= 134) && Mathf.Abs(x - 80f) <= 38f;
                bool rim = canBody && ((y >= 24 && y <= 31) || (y >= 127 && y <= 134));
                bool band = canBody && (y >= 64 && y <= 94);
                bool shine = canBody && !rim && (x >= 51 && x <= 59);

                if (rim) tex.SetPixel(x, y, silverRim);
                else if (shine) tex.SetPixel(x, y, shineLight);
                else if (band) tex.SetPixel(x, y, stripeDark);
                else if (canBody) tex.SetPixel(x, y, canAmber);
                else tex.SetPixel(x, y, clear);
            }
        }

        tex.Apply();
        tex.filterMode = FilterMode.Bilinear;
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
    }

    private Sprite BuildDetailedGeneralBagSprite()
    {
        int w = 160, h = 160;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color clear = new Color(0, 0, 0, 0);
        Color greenBag = new Color(0.25f, 0.78f, 0.40f, 1f);
        Color knotDark = new Color(0.09f, 0.44f, 0.20f, 1f);
        Color highlightGreen = new Color(0.76f, 0.98f, 0.82f, 1f);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float dx = (x - 80f) / 44f;
                float dy = (y - 64f) / 42f;
                bool sack = (dx * dx + dy * dy) <= 1f;
                bool neck = (y >= 102 && y <= 122) && Mathf.Abs(x - 80f) <= 18f;
                bool tie = (y >= 104 && y <= 113) && Mathf.Abs(x - 80f) <= 22f;
                bool crease = sack && (y >= 34 && y <= 92) && (Mathf.Abs(x - 66f) <= 2f || Mathf.Abs(x - 94f) <= 2f);
                bool shine = sack && (x >= 49 && x <= 56) && (y >= 42 && y <= 88);

                if (tie) tex.SetPixel(x, y, knotDark);
                else if (crease) tex.SetPixel(x, y, knotDark);
                else if (shine) tex.SetPixel(x, y, highlightGreen);
                else if (neck || sack) tex.SetPixel(x, y, greenBag);
                else tex.SetPixel(x, y, clear);
            }
        }

        tex.Apply();
        tex.filterMode = FilterMode.Bilinear;
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
    }

    private Sprite GetEffectiveBinSprite(WasteCategory category)
    {
        EnsureProceduralSpritesReady();
        switch (category)
        {
            case WasteCategory.Plastic:
                return plasticBinSprite != null ? plasticBinSprite : generatedSprites["PlasticBin"];
            case WasteCategory.Metal:
                return metalBinSprite != null ? metalBinSprite : generatedSprites["MetalBin"];
            default:
                return generalBinSprite != null ? generalBinSprite : generatedSprites["GeneralBin"];
        }
    }

    private Sprite GetEffectiveItemSprite(WasteCategory category)
    {
        EnsureProceduralSpritesReady();
        switch (category)
        {
            case WasteCategory.Plastic:
                return plasticItemSprite != null ? plasticItemSprite : generatedSprites["PlasticItem"];
            case WasteCategory.Metal:
                return metalItemSprite != null ? metalItemSprite : generatedSprites["MetalItem"];
            default:
                return generalItemSprite != null ? generalItemSprite : generatedSprites["GeneralItem"];
        }
    }

    private void EnsureEventSystemExists()
    {
        if (FindAnyObjectByType<EventSystem>() == null)
        {
            GameObject esGO = new GameObject("EventSystem");
            esGO.AddComponent<EventSystem>();
            esGO.AddComponent<InputSystemUIInputModule>();
        }
    }

    private Canvas GetOrCreateCanvas()
    {
        Canvas targetCanvas = FindAnyObjectByType<Canvas>();
        if (targetCanvas == null)
        {
            GameObject canvasGO = new GameObject("RuntimeCanvas");
            targetCanvas = canvasGO.AddComponent<Canvas>();
            targetCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGO.AddComponent<CanvasScaler>();
            canvasGO.AddComponent<GraphicRaycaster>();
        }
        return targetCanvas;
    }

    private void CreateGoToLevel3ButtonAtRuntime()
    {
        if (goToLevel3ButtonObj != null) return;

        GameObject existing = GameObject.Find("GoToLevel3Button");
        if (existing != null)
        {
            goToLevel3ButtonObj = existing;
            goToLevel3Button = existing.GetComponent<Button>();
            return;
        }

        Canvas targetCanvas = GetOrCreateCanvas();
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        goToLevel3ButtonObj = new GameObject("GoToLevel3Button");
        goToLevel3ButtonObj.transform.SetParent(targetCanvas.transform, false);
        goToLevel3ButtonObj.transform.SetAsLastSibling();

        RectTransform btnRect = goToLevel3ButtonObj.AddComponent<RectTransform>();
        btnRect.anchorMin = new Vector2(0.5f, 0.5f);
        btnRect.anchorMax = new Vector2(0.5f, 0.5f);
        btnRect.pivot = new Vector2(0.5f, 0.5f);
        btnRect.sizeDelta = new Vector2(300f, 72f);
        btnRect.anchoredPosition = Vector2.zero;

        Image btnImage = goToLevel3ButtonObj.AddComponent<Image>();
        btnImage.color = new Color(0.09f, 0.68f, 0.38f, 1f);

        goToLevel3Button = goToLevel3ButtonObj.AddComponent<Button>();
        goToLevel3Button.targetGraphic = btnImage;
        goToLevel3Button.onClick.AddListener(LoadLevel3);

        GameObject textGO = new GameObject("ButtonText");
        textGO.transform.SetParent(goToLevel3ButtonObj.transform, false);

        RectTransform textRect = textGO.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        Text btnText = textGO.AddComponent<Text>();
        btnText.text = "Go to Level 3";
        btnText.alignment = TextAnchor.MiddleCenter;
        btnText.color = Color.white;
        btnText.fontSize = 24;
        btnText.fontStyle = FontStyle.Bold;
        btnText.font = font;

        goToLevel3ButtonObj.SetActive(false);
    }

    private void CreateSortingUIAtRuntime()
    {
        if (sortingPanelObj != null) return;

        GameObject existingPanel = GameObject.Find("WasteDragDropSortingPanel");
        if (existingPanel != null)
        {
            Destroy(existingPanel);
        }

        Canvas targetCanvas = GetOrCreateCanvas();
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        sortingPanelObj = new GameObject("WasteDragDropSortingPanel");
        sortingPanelObj.transform.SetParent(targetCanvas.transform, false);
        sortingPanelObj.transform.SetAsLastSibling();

        RectTransform panelRect = sortingPanelObj.AddComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        Image panelBg = sortingPanelObj.AddComponent<Image>();
        panelBg.color = new Color(0.04f, 0.07f, 0.13f, 0.93f);

        GameObject titleGO = new GameObject("SortingTitle");
        titleGO.transform.SetParent(sortingPanelObj.transform, false);
        RectTransform titleRect = titleGO.AddComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.05f, 0.87f);
        titleRect.anchorMax = new Vector2(0.95f, 0.96f);
        titleRect.offsetMin = Vector2.zero;
        titleRect.offsetMax = Vector2.zero;

        sortingTitleText = titleGO.AddComponent<Text>();
        sortingTitleText.text = "Drag all collected rubbish into the matching Recycling Bins";
        sortingTitleText.alignment = TextAnchor.MiddleCenter;
        sortingTitleText.color = Color.white;
        sortingTitleText.fontSize = 23;
        sortingTitleText.fontStyle = FontStyle.Bold;
        sortingTitleText.font = font;

        GameObject marksGO = new GameObject("SortingMarksText");
        marksGO.transform.SetParent(sortingPanelObj.transform, false);
        RectTransform marksRect = marksGO.AddComponent<RectTransform>();
        marksRect.anchorMin = new Vector2(0.05f, 0.80f);
        marksRect.anchorMax = new Vector2(0.95f, 0.87f);
        marksRect.offsetMin = Vector2.zero;
        marksRect.offsetMax = Vector2.zero;

        sortingMarksText = marksGO.AddComponent<Text>();
        sortingMarksText.alignment = TextAnchor.MiddleCenter;
        sortingMarksText.color = new Color(0.32f, 0.95f, 0.58f, 1f);
        sortingMarksText.fontSize = 20;
        sortingMarksText.fontStyle = FontStyle.Bold;
        sortingMarksText.font = font;

        GameObject fbGO = new GameObject("SortingFeedback");
        fbGO.transform.SetParent(sortingPanelObj.transform, false);
        RectTransform fbRect = fbGO.AddComponent<RectTransform>();
        fbRect.anchorMin = new Vector2(0.05f, 0.74f);
        fbRect.anchorMax = new Vector2(0.95f, 0.80f);
        fbRect.offsetMin = Vector2.zero;
        fbRect.offsetMax = Vector2.zero;

        sortingFeedbackText = fbGO.AddComponent<Text>();
        sortingFeedbackText.alignment = TextAnchor.MiddleCenter;
        sortingFeedbackText.color = new Color(0.98f, 0.84f, 0.30f, 1f);
        sortingFeedbackText.fontSize = 17;
        sortingFeedbackText.font = font;

        GameObject areaGO = new GameObject("RubbishWorkspaceArea");
        areaGO.transform.SetParent(sortingPanelObj.transform, false);
        itemsAreaRect = areaGO.AddComponent<RectTransform>();
        itemsAreaRect.anchorMin = new Vector2(0.04f, 0.16f);
        itemsAreaRect.anchorMax = new Vector2(0.66f, 0.72f);
        itemsAreaRect.offsetMin = Vector2.zero;
        itemsAreaRect.offsetMax = Vector2.zero;

        Image areaBg = areaGO.AddComponent<Image>();
        areaBg.color = new Color(1f, 1f, 1f, 0.05f);

        binRects.Clear();
        CreateBinZone(sortingPanelObj.transform, WasteCategory.Plastic,
            new Vector2(0.69f, 0.54f), new Vector2(0.96f, 0.72f), new Color(0.09f, 0.16f, 0.27f, 0.95f));

        CreateBinZone(sortingPanelObj.transform, WasteCategory.Metal,
            new Vector2(0.69f, 0.35f), new Vector2(0.96f, 0.52f), new Color(0.24f, 0.16f, 0.07f, 0.95f));

        CreateBinZone(sortingPanelObj.transform, WasteCategory.General,
            new Vector2(0.69f, 0.16f), new Vector2(0.96f, 0.33f), new Color(0.09f, 0.22f, 0.14f, 0.95f));

        GameObject finishBtnGO = new GameObject("FinishSortingButton");
        finishBtnGO.transform.SetParent(sortingPanelObj.transform, false);
        RectTransform finishRect = finishBtnGO.AddComponent<RectTransform>();
        finishRect.anchorMin = new Vector2(0.35f, 0.03f);
        finishRect.anchorMax = new Vector2(0.65f, 0.12f);
        finishRect.offsetMin = Vector2.zero;
        finishRect.offsetMax = Vector2.zero;

        Image finishImg = finishBtnGO.AddComponent<Image>();
        finishImg.color = new Color(0.10f, 0.68f, 0.38f, 1f);

        finishSortingButton = finishBtnGO.AddComponent<Button>();
        finishSortingButton.targetGraphic = finishImg;
        finishSortingButton.onClick.AddListener(EvaluateAndFinishSorting);

        GameObject finishTxtGO = new GameObject("Label");
        finishTxtGO.transform.SetParent(finishBtnGO.transform, false);
        RectTransform fTxtRect = finishTxtGO.AddComponent<RectTransform>();
        fTxtRect.anchorMin = Vector2.zero;
        fTxtRect.anchorMax = Vector2.one;
        fTxtRect.offsetMin = Vector2.zero;
        fTxtRect.offsetMax = Vector2.zero;

        Text finishTxt = finishTxtGO.AddComponent<Text>();
        finishTxt.text = "Done Sorting (+5 / -5)";
        finishTxt.alignment = TextAnchor.MiddleCenter;
        finishTxt.color = Color.white;
        finishTxt.fontSize = 20;
        finishTxt.fontStyle = FontStyle.Bold;
        finishTxt.font = font;

        sortingPanelObj.SetActive(false);
    }

    private void CreateSummaryCardAtRuntime()
    {
        if (summaryCardObj != null) return;

        GameObject existingSummary = GameObject.Find("SortingSummaryCard");
        if (existingSummary != null)
        {
            Destroy(existingSummary);
        }

        Canvas targetCanvas = GetOrCreateCanvas();
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        summaryCardObj = new GameObject("SortingSummaryCard");
        summaryCardObj.transform.SetParent(targetCanvas.transform, false);
        summaryCardObj.transform.SetAsLastSibling();

        RectTransform cardRect = summaryCardObj.AddComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.pivot = new Vector2(0.5f, 0.5f);
        cardRect.sizeDelta = new Vector2(700f, 410f);
        cardRect.anchoredPosition = Vector2.zero;

        Image cardBg = summaryCardObj.AddComponent<Image>();
        cardBg.color = new Color(0.05f, 0.09f, 0.16f, 0.96f);

        GameObject hdrGO = new GameObject("SummaryHeader");
        hdrGO.transform.SetParent(summaryCardObj.transform, false);
        RectTransform hdrRect = hdrGO.AddComponent<RectTransform>();
        hdrRect.anchorMin = new Vector2(0.04f, 0.78f);
        hdrRect.anchorMax = new Vector2(0.96f, 0.95f);
        hdrRect.offsetMin = Vector2.zero;
        hdrRect.offsetMax = Vector2.zero;

        summaryHeaderText = hdrGO.AddComponent<Text>();
        summaryHeaderText.text = "WASTE SORTING COMPLETE";
        summaryHeaderText.alignment = TextAnchor.MiddleCenter;
        summaryHeaderText.color = new Color(0.35f, 0.92f, 0.60f, 1f);
        summaryHeaderText.fontSize = 25;
        summaryHeaderText.fontStyle = FontStyle.Bold;
        summaryHeaderText.font = font;

        GameObject detGO = new GameObject("SummaryDetails");
        detGO.transform.SetParent(summaryCardObj.transform, false);
        RectTransform detRect = detGO.AddComponent<RectTransform>();
        detRect.anchorMin = new Vector2(0.04f, 0.56f);
        detRect.anchorMax = new Vector2(0.96f, 0.77f);
        detRect.offsetMin = Vector2.zero;
        detRect.offsetMax = Vector2.zero;

        summaryDetailsText = detGO.AddComponent<Text>();
        summaryDetailsText.alignment = TextAnchor.MiddleCenter;
        summaryDetailsText.color = new Color(0.95f, 0.97f, 1f, 1f);
        summaryDetailsText.fontSize = 18;
        summaryDetailsText.font = font;

        GameObject mrkGO = new GameObject("SummaryFinalMarks");
        mrkGO.transform.SetParent(summaryCardObj.transform, false);
        RectTransform mrkRect = mrkGO.AddComponent<RectTransform>();
        mrkRect.anchorMin = new Vector2(0.04f, 0.39f);
        mrkRect.anchorMax = new Vector2(0.96f, 0.55f);
        mrkRect.offsetMin = Vector2.zero;
        mrkRect.offsetMax = Vector2.zero;

        summaryMarksText = mrkGO.AddComponent<Text>();
        summaryMarksText.alignment = TextAnchor.MiddleCenter;
        summaryMarksText.color = new Color(1f, 0.84f, 0.25f, 1f);
        summaryMarksText.fontSize = 23;
        summaryMarksText.fontStyle = FontStyle.Bold;
        summaryMarksText.font = font;

        GameObject ratGO = new GameObject("SummaryStarRating");
        ratGO.transform.SetParent(summaryCardObj.transform, false);
        RectTransform ratRect = ratGO.AddComponent<RectTransform>();
        ratRect.anchorMin = new Vector2(0.04f, 0.23f);
        ratRect.anchorMax = new Vector2(0.96f, 0.38f);
        ratRect.offsetMin = Vector2.zero;
        ratRect.offsetMax = Vector2.zero;

        summaryRatingText = ratGO.AddComponent<Text>();
        summaryRatingText.alignment = TextAnchor.MiddleCenter;
        summaryRatingText.color = new Color(1f, 0.92f, 0.45f, 1f);
        summaryRatingText.fontSize = 20;
        summaryRatingText.fontStyle = FontStyle.Bold;
        summaryRatingText.font = font;

        GameObject contBtnGO = new GameObject("ContinueToVideoButton");
        contBtnGO.transform.SetParent(summaryCardObj.transform, false);
        RectTransform contRect = contBtnGO.AddComponent<RectTransform>();
        contRect.anchorMin = new Vector2(0.5f, 0.11f);
        contRect.anchorMax = new Vector2(0.5f, 0.11f);
        contRect.pivot = new Vector2(0.5f, 0.5f);
        contRect.sizeDelta = new Vector2(290f, 52f);
        contRect.anchoredPosition = Vector2.zero;

        Image contImg = contBtnGO.AddComponent<Image>();
        contImg.color = new Color(0.12f, 0.58f, 0.90f, 1f);

        continueToVideoButton = contBtnGO.AddComponent<Button>();
        continueToVideoButton.targetGraphic = contImg;
        continueToVideoButton.onClick.AddListener(OnContinueFromSummaryClicked);

        GameObject contTxtGO = new GameObject("Label");
        contTxtGO.transform.SetParent(contBtnGO.transform, false);
        RectTransform cTxtRect = contTxtGO.AddComponent<RectTransform>();
        cTxtRect.anchorMin = Vector2.zero;
        cTxtRect.anchorMax = Vector2.one;
        cTxtRect.offsetMin = Vector2.zero;
        cTxtRect.offsetMax = Vector2.zero;

        Text contTxt = contTxtGO.AddComponent<Text>();
        contTxt.text = "Watch Recycle Cutscene";
        contTxt.alignment = TextAnchor.MiddleCenter;
        contTxt.color = Color.white;
        contTxt.fontSize = 18;
        contTxt.fontStyle = FontStyle.Bold;
        contTxt.font = font;

        summaryCardObj.SetActive(false);
    }

    private void CreateBinZone(Transform parent, WasteCategory category,
        Vector2 anchorMin, Vector2 anchorMax, Color color)
    {
        GameObject binGO = new GameObject($"Bin_{category}");
        binGO.transform.SetParent(parent, false);

        RectTransform rect = binGO.AddComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image img = binGO.AddComponent<Image>();
        img.color = color;

        GameObject artGO = new GameObject("BinArt");
        artGO.transform.SetParent(binGO.transform, false);
        RectTransform artRect = artGO.AddComponent<RectTransform>();
        artRect.anchorMin = new Vector2(0.12f, 0.10f);
        artRect.anchorMax = new Vector2(0.88f, 0.90f);
        artRect.offsetMin = Vector2.zero;
        artRect.offsetMax = Vector2.zero;

        Image artImg = artGO.AddComponent<Image>();
        artImg.sprite = GetEffectiveBinSprite(category);
        artImg.preserveAspect = true;
        artImg.color = Color.white;

        binRects[category] = rect;
    }

    private WasteCategory? GetBinUnderScreenPosition(Vector2 screenPos)
    {
        if (sortingPanelObj == null) return null;

        Canvas canvas = GetOrCreateCanvas();
        Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;

        foreach (var pair in binRects)
        {
            if (RectTransformUtility.RectangleContainsScreenPoint(pair.Value, screenPos, cam))
            {
                return pair.Key;
            }
        }

        return null;
    }

    private void PopulateDraggableRubbishCards()
    {
        foreach (var card in spawnedCards)
        {
            if (card != null)
            {
                Destroy(card.gameObject);
            }
        }
        spawnedCards.Clear();

        if (itemsAreaRect == null || sortingPanelObj == null) return;

        Canvas canvas = GetOrCreateCanvas();
        RectTransform panelRect = sortingPanelObj.GetComponent<RectTransform>();
        Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;

        int count = collectedItems.Count;
        int cols = Mathf.Clamp(Mathf.CeilToInt(Mathf.Sqrt(count)), 1, 3);
        int rows = Mathf.CeilToInt((float)count / cols);

        float areaWidth = itemsAreaRect.rect.width;
        float areaHeight = itemsAreaRect.rect.height;
        float cellW = areaWidth / cols;
        float cellH = areaHeight / rows;

        for (int i = 0; i < count; i++)
        {
            CollectedRubbishItem item = collectedItems[i];

            GameObject cardGO = new GameObject($"RubbishCard_{i}_{item.itemName}");
            cardGO.transform.SetParent(sortingPanelObj.transform, false);

            RectTransform cardRect = cardGO.AddComponent<RectTransform>();
            float cardSize = Mathf.Clamp(Mathf.Min(cellW, cellH) * 0.78f, 76f, 118f);
            cardRect.sizeDelta = new Vector2(cardSize, cardSize);

            int row = i / cols;
            int col = i % cols;

            float localXInArea = -areaWidth * 0.5f + cellW * (col + 0.5f);
            float localYInArea = areaHeight * 0.5f - cellH * (row + 0.5f);
            Vector3 worldPos = itemsAreaRect.TransformPoint(new Vector3(localXInArea, localYInArea, 0f));
            Vector2 screenPos = RectTransformUtility.WorldToScreenPoint(cam, worldPos);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(panelRect, screenPos, cam, out Vector2 anchoredPosInPanel);

            cardRect.anchoredPosition = anchoredPosInPanel;

            Image img = cardGO.AddComponent<Image>();
            img.color = new Color(0.14f, 0.21f, 0.32f, 0.96f);

            GameObject thumbGO = new GameObject("ItemImage");
            thumbGO.transform.SetParent(cardGO.transform, false);
            RectTransform thumbRect = thumbGO.AddComponent<RectTransform>();
            thumbRect.anchorMin = new Vector2(0.10f, 0.10f);
            thumbRect.anchorMax = new Vector2(0.90f, 0.90f);
            thumbRect.offsetMin = Vector2.zero;
            thumbRect.offsetMax = Vector2.zero;

            Image thumbImg = thumbGO.AddComponent<Image>();
            thumbImg.sprite = GetEffectiveItemSprite(item.category);
            thumbImg.preserveAspect = true;
            thumbImg.color = Color.white;

            DraggableRubbishCard dragScript = cardGO.AddComponent<DraggableRubbishCard>();
            dragScript.Initialize(this, i, item.category, canvas);
            spawnedCards.Add(dragScript);
        }

        OnRubbishCardStateChanged();
    }

    private void OnRubbishCardStateChanged()
    {
        int placedCount = 0;
        int previewCorrect = 0;
        int previewWrong = 0;

        foreach (var card in spawnedCards)
        {
            if (card != null && card.placedCategory.HasValue)
            {
                placedCount++;
                if (card.placedCategory.Value == card.actualCategory)
                {
                    previewCorrect++;
                }
                else
                {
                    previewWrong++;
                }
            }
        }

        if (sortingMarksText != null)
        {
            int netPreview = (previewCorrect * correctSortBonus) - (previewWrong * wrongSortPenalty);
            string sign = netPreview >= 0 ? "+" : "";
            sortingMarksText.text = $"Current Marks: {marks}  |  Bin Preview: {sign}{netPreview} ({previewCorrect} Correct, {previewWrong} Wrong)";
        }

        if (sortingFeedbackText != null)
        {
            sortingFeedbackText.text = $"Sorted into bins: {placedCount}/{spawnedCards.Count}  |  Correct: +{correctSortBonus}  |  Wrong: -{wrongSortPenalty}";
        }
    }

    private string GetStarRatingText(int finalMarks)
    {
        if (finalMarks >= 90) return "Rating: 3 Stars (90-100)";
        if (finalMarks >= 70) return "Rating: 2 Stars (70-89)";
        if (finalMarks >= 50) return "Rating: 1 Star (50-69)";
        return "Rating: Retry Recommended (Below 50)";
    }

    private void EvaluateAndFinishSorting()
    {
        if (!isSortingActive) return;

        int correctCount = 0;
        int wrongCount = 0;

        foreach (var card in spawnedCards)
        {
            if (card == null) continue;

            if (card.placedCategory.HasValue && card.placedCategory.Value == card.actualCategory)
            {
                correctCount++;
            }
            else
            {
                wrongCount++;
            }
        }

        int bonusEarned = correctCount * correctSortBonus;
        int penaltyApplied = wrongCount * wrongSortPenalty;
        int earnedTimeBonus = remainingTime > 0f ? timeLimitBonus : 0;

        marks = Mathf.Max(0, marks + bonusEarned - penaltyApplied + earnedTimeBonus);
        UpdateStatusUI();

        CloseSortingPanelAndRestoreCursor();
        ShowSummaryBeforeVideo(correctCount, bonusEarned, wrongCount, penaltyApplied, earnedTimeBonus);
    }

    private void ShowSummaryBeforeVideo(int correctCount, int bonusEarned, int wrongCount, int penaltyApplied, int earnedTimeBonus)
    {
        SetSortingCursorState(true);

        if (summaryCardObj != null)
        {
            if (summaryHeaderText != null)
            {
                summaryHeaderText.text = "WASTE SORTING COMPLETE";
            }

            if (summaryDetailsText != null)
            {
                summaryDetailsText.text =
                    $"Correct: {correctCount} (+{bonusEarned})   |   Wrong / Unplaced: {wrongCount} (-{penaltyApplied})\n" +
                    $"Time Bonus: +{earnedTimeBonus}";
            }

            if (summaryMarksText != null)
            {
                summaryMarksText.text = $"Final Marks: {marks}";
            }

            if (summaryRatingText != null)
            {
                summaryRatingText.text = GetStarRatingText(marks);
            }

            summaryCardObj.transform.SetAsLastSibling();
            summaryCardObj.SetActive(true);
        }

        if (autoProceedFromSummary)
        {
            if (autoSummaryCoroutine != null)
            {
                StopCoroutine(autoSummaryCoroutine);
            }
            autoSummaryCoroutine = StartCoroutine(AutoProceedAfterSummary());
        }
    }

    private IEnumerator AutoProceedAfterSummary()
    {
        yield return new WaitForSeconds(summaryAutoDelaySeconds);
        OnContinueFromSummaryClicked();
    }

    private void OnContinueFromSummaryClicked()
    {
        if (autoSummaryCoroutine != null)
        {
            StopCoroutine(autoSummaryCoroutine);
            autoSummaryCoroutine = null;
        }

        if (summaryCardObj != null)
        {
            summaryCardObj.SetActive(false);
        }

        SetSortingCursorState(false);
        StartRecycleVideo();
    }

    private void SetSortingCursorState(bool unlock)
    {
        if (unlock)
        {
            previousLockMode = Cursor.lockState;
            previousCursorVisible = Cursor.visible;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            Cursor.lockState = previousLockMode;
            Cursor.visible = previousCursorVisible;
        }
    }

    private void CloseSortingPanelAndRestoreCursor()
    {
        isSortingActive = false;
        if (sortingPanelObj != null)
        {
            sortingPanelObj.SetActive(false);
        }
        SetSortingCursorState(false);
    }

    private void ApplyFullScreenRect(GameObject targetObj)
    {
        RectTransform rect = targetObj.GetComponent<RectTransform>();
        if (rect != null)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }

    private void Update()
    {
        if (isTransitioningToNextLevel || isSortingActive || isHandingOverBag || (summaryCardObj != null && summaryCardObj.activeSelf)) return;

        if (isGameEnded)
        {
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            {
                RestartCurrentLevel();
            }
            return;
        }

        if (remainingTime > 0f)
        {
            remainingTime -= Time.deltaTime;
            if (remainingTime <= 0f)
            {
                remainingTime = 0f;
                EndGame("Time is up!");
                return;
            }
        }

        UpdateStatusUI();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (isGameEnded || isTransitioningToNextLevel || isSortingActive || isHandingOverBag) return;

        if (collision.gameObject.CompareTag("Obstacle"))
        {
            ApplyPenalty();
        }
        else if (collision.gameObject.CompareTag("RecyclingStation"))
        {
            CheckRecyclingStation();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isGameEnded || isTransitioningToNextLevel || isSortingActive || isHandingOverBag) return;

        if (other.CompareTag("Obstacle"))
        {
            ApplyPenalty();
        }
        else if (other.CompareTag("RecyclingStation"))
        {
            CheckRecyclingStation();
        }
    }

    private void ApplyPenalty()
    {
        if (Time.time < nextAllowedObstacleHitTime) return;
        nextAllowedObstacleHitTime = Time.time + obstacleHitCooldown;

        currentLives = Mathf.Max(0, currentLives - 1);
        marks = Mathf.Max(0, marks - obstaclePenalty);
        RefreshHeartsVisuals();

        if (currentLives <= 0)
        {
            UpdateStatusUI();
            EndGame("All 3 hearts lost!");
            return;
        }

        UpdateStatusUI();
    }

    public void AddRubbish(WasteCategory category = WasteCategory.General, string itemName = "Rubbish")
    {
        AddRubbish(category, itemName, null);
    }

    public void AddRubbish(WasteCategory category, string itemName, GameObject sourceRubbishObj)
    {
        if (isGameEnded || isTransitioningToNextLevel) return;

        collectedRubbish++;
        marks += 5;
        collectedItems.Add(new CollectedRubbishItem(itemName, category));
        Debug.Log($"AddRubbish called! collectedRubbish = {collectedRubbish}, target = {targetRubbishCount}, category = {category}");

        GameObject targetObj = sourceRubbishObj != null ? sourceRubbishObj : FindNearestRubbishObject();
        if (targetObj != null)
        {
            StartCoroutine(AnimateOriginalRubbishSpinningIntoBag(targetObj));
        }

        UpdateStatusUI();
    }

    private void CheckRecyclingStation()
    {
        if (collectedRubbish >= targetRubbishCount)
        {
            StartCoroutine(HandOverBagToWorkerAndStartSorting());
        }
        else
        {
            int left = targetRubbishCount - collectedRubbish;
            SetBannerMessage($"Collect {left} more rubbish before returning!");
        }
    }

    private void SetBannerMessage(string msg)
    {
        if (hudBannerText == null) return;
        hudBannerText.text = msg;
        hudBannerText.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(msg));
    }

    private void StartWasteSorting()
    {
        if (isGameEnded) return;

        if (collectedItems.Count == 0)
        {
            StartRecycleVideo();
            return;
        }

        isSortingActive = true;
        SetSortingCursorState(true);

        var controller = GetComponent<Level2BoatController>();
        if (controller != null)
        {
            controller.enabled = false;
        }

        if (sortingPanelObj != null)
        {
            sortingPanelObj.transform.SetAsLastSibling();
            sortingPanelObj.SetActive(true);
        }

        PopulateDraggableRubbishCards();
    }

    private void StartRecycleVideo()
    {
        isTransitioningToNextLevel = true;

        var controller = GetComponent<Level2BoatController>();
        if (controller != null)
        {
            controller.enabled = false;
        }

        if (goToLevel3ButtonObj != null)
        {
            goToLevel3ButtonObj.SetActive(false);
        }

        SetBannerMessage($"Recycling rubbish... Final Marks: {marks}");

        bool hasVideoClip = recycleVideoPlayer != null &&
                            (recycleVideoPlayer.clip != null || !string.IsNullOrEmpty(recycleVideoPlayer.url));

        if (hasVideoClip)
        {
            if (videoScreenObject != null)
            {
                if (stretchVideoToFullScreen)
                {
                    ApplyFullScreenRect(videoScreenObject);
                }
                videoScreenObject.SetActive(true);
            }

            if (goToLevel3ButtonObj != null)
            {
                goToLevel3ButtonObj.transform.SetAsLastSibling();
            }

            recycleVideoPlayer.Play();
        }
        else if (skipVideoIfMissing)
        {
            Invoke(nameof(ShowLevel3Button), fallbackDelaySeconds);
        }
    }

    private void OnRecycleVideoFinished(VideoPlayer vp)
    {
        ShowLevel3Button();
    }

    private void ShowLevel3Button()
    {
        if (goToLevel3ButtonObj != null)
        {
            goToLevel3ButtonObj.transform.SetAsLastSibling();
            goToLevel3ButtonObj.SetActive(true);
        }
    }

    public void LoadLevel3()
    {
        if (!string.IsNullOrEmpty(nextLevelSceneName))
        {
            SceneManager.LoadScene(nextLevelSceneName);
        }
    }

    private void EndGame(string message)
    {
        isGameEnded = true;
        SetBannerMessage(message);

        var controller = GetComponent<Level2BoatController>();
        if (controller != null)
        {
            controller.enabled = false;
        }

        SetSortingCursorState(true);

        if (gameOverCardObj != null)
        {
            if (gameOverReasonText != null)
            {
                gameOverReasonText.text = message;
            }
            gameOverCardObj.transform.SetAsLastSibling();
            gameOverCardObj.SetActive(true);
        }
    }

    private void UpdateStatusUI()
    {
        if (isGameEnded || isTransitioningToNextLevel) return;

        int secondsLeft = Mathf.CeilToInt(remainingTime);

        if (hudMarksText != null)
            hudMarksText.text = $"MARKS: {marks}";

        if (hudRubbishText != null)
            hudRubbishText.text = $"RUBBISH: {collectedRubbish}/{targetRubbishCount}";

        if (hudTimeText != null)
            hudTimeText.text = $"TIME: {secondsLeft}s";

        if (collectedRubbish >= targetRubbishCount)
            SetBannerMessage("ALL RUBBISH COLLECTED! Head to the Recycling Station!");
        else
            SetBannerMessage(string.Empty);
    }
}