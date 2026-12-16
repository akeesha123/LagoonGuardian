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
    public int obstaclePenalty = 5;
    public int targetRubbishCount = 20;
    public float timeLimitSeconds = 180f;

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

    [Tooltip("Hand position ekata sapekshawa bag eka thawa kochchara ihalata (Y) yanna oneda")]
    public float handOverHeightOffset = 0.35f;

    [Header("Real Waste & Bin Sprites (Optional Override)")]
    [Tooltip("Hiswa thibunoth script ekenma auto icon hadenawa")]
    public Sprite plasticBinSprite;
    public Sprite metalBinSprite;
    public Sprite generalBinSprite;

    public Sprite plasticItemSprite;
    public Sprite metalItemSprite;
    public Sprite generalItemSprite;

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
        private Color originalColor;
        private Image bgImage;

        public void Initialize(Level2ObstaclePenalty ownerManager, int index, WasteCategory category, Canvas canvas)
        {
            owner = ownerManager;
            itemIndex = index;
            actualCategory = category;
            rootCanvas = canvas;

            rectTransform = GetComponent<RectTransform>();
            bgImage = GetComponent<Image>();
            originalColor = bgImage.color;

            canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }

        public void SetPlacedInBin(WasteCategory binCat, Vector2 binSlotAnchoredPos)
        {
            placedCategory = binCat;
            rectTransform.anchoredPosition = binSlotAnchoredPos;
            if (bgImage != null)
            {
                bgImage.color = new Color(0.10f, 0.18f, 0.29f, 0.98f);
            }
            owner.OnRubbishCardStateChanged();
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (owner == null || !owner.isSortingActive) return;

            startAnchoredPos = rectTransform.anchoredPosition;
            canvasGroup.blocksRaycasts = false;
            transform.SetAsLastSibling();
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (owner == null || !owner.isSortingActive || rootCanvas == null) return;

            rectTransform.anchoredPosition += eventData.delta / rootCanvas.scaleFactor;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (owner == null || !owner.isSortingActive) return;

            canvasGroup.blocksRaycasts = true;

            WasteCategory? droppedBin = owner.GetBinUnderScreenPosition(eventData.position, this, out Vector2 targetPos);
            if (droppedBin.HasValue)
            {
                SetPlacedInBin(droppedBin.Value, targetPos);
            }
            else
            {
                placedCategory = null;
                rectTransform.anchoredPosition = startAnchoredPos;
                if (bgImage != null)
                {
                    bgImage.color = originalColor;
                }
                owner.OnRubbishCardStateChanged();
            }
        }
    }

    private readonly List<CollectedRubbishItem> collectedItems = new List<CollectedRubbishItem>();
    private readonly List<DraggableRubbishCard> spawnedCards = new List<DraggableRubbishCard>();
    private readonly Dictionary<WasteCategory, RectTransform> binRects = new Dictionary<WasteCategory, RectTransform>();
    private readonly Dictionary<string, Sprite> generatedSprites = new Dictionary<string, Sprite>();
    private readonly HashSet<GameObject> consumingRubbishObjects = new HashSet<GameObject>();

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

    private CursorLockMode previousLockMode;
    private bool previousCursorVisible;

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
        remainingTime = timeLimitSeconds;
        SetupBoatBagReference();

        EnsureEventSystemExists();
        EnsureProceduralSpritesReady();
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

                Vector3 handWorldGoal = targetHand.position + Vector3.up * handOverHeightOffset;
                boatRubbishBag.position = Vector3.Lerp(startWorldPos, handWorldGoal, smooth);
                boatRubbishBag.rotation = Quaternion.Slerp(startWorldRot, targetHand.rotation, smooth * 0.6f);

                yield return null;
            }

            if (targetHand != null)
            {
                boatRubbishBag.position = targetHand.position + Vector3.up * handOverHeightOffset;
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
            generatedSprites["PlasticBin"] = BuildBinSprite(new Color(0.16f, 0.62f, 0.98f, 1f), new Color(0.08f, 0.35f, 0.65f, 1f));
        if (!generatedSprites.ContainsKey("MetalBin"))
            generatedSprites["MetalBin"] = BuildBinSprite(new Color(0.95f, 0.62f, 0.16f, 1f), new Color(0.58f, 0.32f, 0.05f, 1f));
        if (!generatedSprites.ContainsKey("GeneralBin"))
            generatedSprites["GeneralBin"] = BuildBinSprite(new Color(0.26f, 0.78f, 0.40f, 1f), new Color(0.10f, 0.45f, 0.20f, 1f));

        if (!generatedSprites.ContainsKey("PlasticItem"))
            generatedSprites["PlasticItem"] = BuildBottleOrCanSprite(new Color(0.22f, 0.72f, 1f, 1f), new Color(0.85f, 0.96f, 1f, 1f), true);
        if (!generatedSprites.ContainsKey("MetalItem"))
            generatedSprites["MetalItem"] = BuildBottleOrCanSprite(new Color(0.96f, 0.66f, 0.20f, 1f), new Color(1f, 0.92f, 0.72f, 1f), false);
        if (!generatedSprites.ContainsKey("GeneralItem"))
            generatedSprites["GeneralItem"] = BuildBagSprite(new Color(0.32f, 0.84f, 0.46f, 1f), new Color(0.82f, 0.98f, 0.86f, 1f));
    }

    private Sprite BuildBinSprite(Color primary, Color rim)
    {
        int w = 128, h = 128;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color clear = new Color(0, 0, 0, 0);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float t = Mathf.Clamp01((y - 14f) / 78f);
                float halfWidth = Mathf.Lerp(28f, 38f, t);
                bool inBody = (y >= 14 && y <= 92) && Mathf.Abs(x - 64f) <= halfWidth;
                bool inLid = (y >= 93 && y <= 108) && Mathf.Abs(x - 64f) <= 42f;
                bool inRib = inBody && (y >= 26 && y <= 80) &&
                    (Mathf.Abs(x - 48f) < 3f || Mathf.Abs(x - 64f) < 3f || Mathf.Abs(x - 80f) < 3f);

                if (inLid) tex.SetPixel(x, y, rim);
                else if (inRib) tex.SetPixel(x, y, rim);
                else if (inBody) tex.SetPixel(x, y, primary);
                else tex.SetPixel(x, y, clear);
            }
        }

        tex.Apply();
        tex.filterMode = FilterMode.Bilinear;
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
    }

    private Sprite BuildBottleOrCanSprite(Color bodyColor, Color highlightColor, bool hasNeck)
    {
        int w = 128, h = 128;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color clear = new Color(0, 0, 0, 0);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                bool drawn = false;
                bool isHighlight = false;

                if (hasNeck)
                {
                    if (y >= 96 && y <= 110 && Mathf.Abs(x - 64f) <= 13f) drawn = true;
                    else if (y >= 78 && y <= 95 && Mathf.Abs(x - 64f) <= 18f) drawn = true;
                    else if (y >= 16 && y <= 77 && Mathf.Abs(x - 64f) <= 30f)
                    {
                        drawn = true;
                        if (x >= 44 && x <= 51 && y >= 24 && y <= 70) isHighlight = true;
                    }
                }
                else
                {
                    bool rim = (y >= 18 && y <= 24) || (y >= 100 && y <= 106);
                    if (y >= 18 && y <= 106 && Mathf.Abs(x - 64f) <= 32f)
                    {
                        drawn = true;
                        if (rim) isHighlight = true;
                        else if (x >= 45 && x <= 52 && y >= 30 && y <= 94) isHighlight = true;
                    }
                }

                if (!drawn) tex.SetPixel(x, y, clear);
                else if (isHighlight) tex.SetPixel(x, y, highlightColor);
                else tex.SetPixel(x, y, bodyColor);
            }
        }

        tex.Apply();
        tex.filterMode = FilterMode.Bilinear;
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
    }

    private Sprite BuildBagSprite(Color bagColor, Color tieColor)
    {
        int w = 128, h = 128;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color clear = new Color(0, 0, 0, 0);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float dx = (x - 64f) / 36f;
                float dy = (y - 52f) / 36f;
                bool inBag = (dx * dx + dy * dy) <= 1f;
                bool inTie = (y >= 86 && y <= 106) && Mathf.Abs(x - 64f) <= 16f;
                bool isTieBand = (y >= 86 && y <= 93) && Mathf.Abs(x - 64f) <= 18f;

                if (isTieBand) tex.SetPixel(x, y, tieColor);
                else if (inTie || inBag) tex.SetPixel(x, y, bagColor);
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
        CreateBinZone(sortingPanelObj.transform, "Plastic Bin", WasteCategory.Plastic,
            new Vector2(0.69f, 0.54f), new Vector2(0.96f, 0.72f), new Color(0.09f, 0.16f, 0.27f, 0.95f), font);

        CreateBinZone(sortingPanelObj.transform, "Metal Bin", WasteCategory.Metal,
            new Vector2(0.69f, 0.35f), new Vector2(0.96f, 0.52f), new Color(0.24f, 0.16f, 0.07f, 0.95f), font);

        CreateBinZone(sortingPanelObj.transform, "General Bin", WasteCategory.General,
            new Vector2(0.69f, 0.16f), new Vector2(0.96f, 0.33f), new Color(0.09f, 0.22f, 0.14f, 0.95f), font);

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

    private void CreateBinZone(Transform parent, string label, WasteCategory category,
        Vector2 anchorMin, Vector2 anchorMax, Color color, Font font)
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
        artRect.anchorMin = new Vector2(0.05f, 0.10f);
        artRect.anchorMax = new Vector2(0.45f, 0.90f);
        artRect.offsetMin = Vector2.zero;
        artRect.offsetMax = Vector2.zero;

        Image artImg = artGO.AddComponent<Image>();
        artImg.sprite = GetEffectiveBinSprite(category);
        artImg.preserveAspect = true;
        artImg.color = Color.white;

        GameObject txtGO = new GameObject("BinLabel");
        txtGO.transform.SetParent(binGO.transform, false);
        RectTransform txtRect = txtGO.AddComponent<RectTransform>();
        txtRect.anchorMin = new Vector2(0.48f, 0.68f);
        txtRect.anchorMax = new Vector2(0.97f, 0.96f);
        txtRect.offsetMin = Vector2.zero;
        txtRect.offsetMax = Vector2.zero;

        Text txt = txtGO.AddComponent<Text>();
        txt.text = label;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = Color.white;
        txt.fontSize = 17;
        txt.fontStyle = FontStyle.Bold;
        txt.font = font;

        binRects[category] = rect;
    }

    private WasteCategory? GetBinUnderScreenPosition(Vector2 screenPos, DraggableRubbishCard movingCard, out Vector2 binSlotInPanel)
    {
        binSlotInPanel = Vector2.zero;
        if (sortingPanelObj == null) return null;

        RectTransform panelRect = sortingPanelObj.GetComponent<RectTransform>();
        Canvas canvas = GetOrCreateCanvas();
        Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;

        foreach (var pair in binRects)
        {
            if (RectTransformUtility.RectangleContainsScreenPoint(pair.Value, screenPos, cam))
            {
                int slotIndex = 0;
                foreach (var c in spawnedCards)
                {
                    if (c != null && c != movingCard && c.placedCategory == pair.Key)
                    {
                        slotIndex++;
                    }
                }

                float h = pair.Value.rect.height;
                float yOffset = -h * 0.16f + (slotIndex % 2 == 0 ? 10f : -14f);
                float xOffset = 25f + ((slotIndex % 3) - 1) * 42f;

                Vector3 worldSlot = pair.Value.TransformPoint(new Vector3(xOffset, yOffset, 0f));
                Vector2 screenSlot = RectTransformUtility.WorldToScreenPoint(cam, worldSlot);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(panelRect, screenSlot, cam, out binSlotInPanel);
                return pair.Key;
            }
        }

        return null;
    }

    private string FormatDisplayName(string rawName)
    {
        string clean = rawName.Replace("(Clone)", "").Replace("Waste", "").Replace("_", " ").Trim();
        if (clean.Length > 15)
        {
            clean = clean.Substring(0, 13) + "..";
        }
        return clean;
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
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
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
            float cardW = Mathf.Clamp(cellW * 0.82f, 150f, 200f);
            float cardH = Mathf.Clamp(cellH * 0.72f, 50f, 64f);
            cardRect.sizeDelta = new Vector2(cardW, cardH);

            int row = i / cols;
            int col = i % cols;

            float localXInArea = -areaWidth * 0.5f + cellW * (col + 0.5f);
            float localYInArea = areaHeight * 0.5f - cellH * (row + 0.5f);
            Vector3 worldPos = itemsAreaRect.TransformPoint(new Vector3(localXInArea, localYInArea, 0f));
            Vector2 screenPos = RectTransformUtility.WorldToScreenPoint(cam, worldPos);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(panelRect, screenPos, cam, out Vector2 anchoredPosInPanel);

            cardRect.anchoredPosition = anchoredPosInPanel;

            Image img = cardGO.AddComponent<Image>();
            img.color = new Color(0.14f, 0.20f, 0.30f, 0.97f);

            GameObject thumbGO = new GameObject("ItemImage");
            thumbGO.transform.SetParent(cardGO.transform, false);
            RectTransform thumbRect = thumbGO.AddComponent<RectTransform>();
            thumbRect.anchorMin = new Vector2(0.04f, 0.10f);
            thumbRect.anchorMax = new Vector2(0.32f, 0.90f);
            thumbRect.offsetMin = Vector2.zero;
            thumbRect.offsetMax = Vector2.zero;

            Image thumbImg = thumbGO.AddComponent<Image>();
            thumbImg.sprite = GetEffectiveItemSprite(item.category);
            thumbImg.preserveAspect = true;
            thumbImg.color = Color.white;

            GameObject lblGO = new GameObject("CardLabel");
            lblGO.transform.SetParent(cardGO.transform, false);
            RectTransform lblRect = lblGO.AddComponent<RectTransform>();
            lblRect.anchorMin = new Vector2(0.35f, 0.10f);
            lblRect.anchorMax = new Vector2(0.97f, 0.90f);
            lblRect.offsetMin = Vector2.zero;
            lblRect.offsetMax = Vector2.zero;

            Text lbl = lblGO.AddComponent<Text>();
            lbl.text = FormatDisplayName(item.itemName);
            lbl.alignment = TextAnchor.MiddleLeft;
            lbl.color = Color.white;
            lbl.fontSize = 13;
            lbl.fontStyle = FontStyle.Bold;
            lbl.resizeTextForBestFit = true;
            lbl.resizeTextMinSize = 10;
            lbl.resizeTextMaxSize = 13;
            lbl.font = font;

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
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
            return;
        }

        if (remainingTime > 0f)
        {
            remainingTime -= Time.deltaTime;
            if (remainingTime <= 0f)
            {
                remainingTime = 0f;
                EndGame("TIME'S UP! GAME OVER! Press 'R' to Restart.");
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
        marks -= obstaclePenalty;
        if (marks <= 0)
        {
            marks = 0;
            EndGame("OUT OF MARKS! GAME OVER! Press 'R' to Restart.");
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
        else if (statusText != null)
        {
            int left = targetRubbishCount - collectedRubbish;
            statusText.text = $"Collect {left} more rubbish before returning! (Marks: {marks})";
        }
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

        if (statusText != null)
        {
            statusText.text = $"Recycling rubbish... Final Marks: {marks}";
        }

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
        if (statusText != null)
        {
            statusText.text = message;
        }

        var controller = GetComponent<Level2BoatController>();
        if (controller != null)
        {
            controller.enabled = false;
        }
    }

    private void UpdateStatusUI()
    {
        if (isGameEnded || isTransitioningToNextLevel || statusText == null) return;

        int secondsLeft = Mathf.CeilToInt(remainingTime);
        if (collectedRubbish >= targetRubbishCount)
        {
            statusText.text = $"ALL RUBBISH COLLECTED! Go to Recycling Station! | Marks: {marks} | Time: {secondsLeft}s";
        }
        else
        {
            statusText.text = $"Marks: {marks} | Rubbish: {collectedRubbish}/{targetRubbishCount} | Time: {secondsLeft}s";
        }
    }
}