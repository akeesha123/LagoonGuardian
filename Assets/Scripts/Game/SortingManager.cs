using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class SortingManager : MonoBehaviour
{
    public enum WasteCategory
    {
        Plastic,
        Metal,
        General
    }

    [Serializable]
    public class SortingItem
    {
        public GameObject rubbishObject;
        public string displayName;
        public WasteCategory correctCategory;
    }

    [Header("Sorting Items")]
    public SortingItem[] sortingItems;

    [Header("Scene Transforms")]
    public Transform itemSourcePoint;
    public Transform sortingDisplayPoint;
    public Transform plasticBin;
    public Transform metalBin;
    public Transform generalBin;

    [Header("Camera Focus on Bins")]
    public Camera playerCamera;
    public Transform sortingCameraPoint;
    public Transform binsLookTarget;
    public float cameraMoveDuration = 0.8f;

    [Header("Audio & Coin Visuals")]
    public AudioSource audioSource;
    public AudioClip correctBinSound;
    public AudioClip wrongBinSound;
    public AudioClip levelCompleteSound;
    public Sprite coinSprite;

    [Header("Level 2 Transition")]
    [Tooltip("Build Profiles / Settings Scene List wala thiyena Level 2 Intro scene nama (e.g. Level2Intro)")]
    public string nextLevelSceneName = "Level2Intro";

    [Header("Optional: Old UI Panel to Keep Disabled")]
    public GameObject oldSortingPanel;

    [Header("Display & Animation")]
    public float displayScaleMultiplier = 0.7f;
    public float inspectRotateSpeed = 45f;
    public float moveFromBagDuration = 0.75f;
    public float moveToBinDuration = 0.75f;
    public float arcHeight = 0.6f;
    public float feedbackDelay = 1.0f;

    // Runtime state
    private int currentItem = 0;
    private int sortingScore = 0;
    private bool answering = false;
    private bool isMoving = false;
    private GameObject activeItemObj;
    private Vector3 activeOriginalScale = Vector3.one;
    private Quaternion activeOriginalRotation = Quaternion.identity;

    // Camera restore state
    private Transform savedCamParent;
    private Vector3 savedCamLocalPos;
    private Quaternion savedCamLocalRot;
    private bool cameraFocused = false;

    // Runtime UI
    private Canvas sortingCanvas;
    private GameObject mainPanel;
    private GameObject finalPanel;
    private TMP_Text titleText;
    private TMP_Text progressText;
    private TMP_Text scoreText;
    private TMP_Text itemNameText;
    private TMP_Text feedbackText;
    private TMP_Text finalScoreText;
    private Button plasticButton;
    private Button metalButton;
    private Button generalButton;
    private Button nextLevelButton;

    void Awake()
    {
        if (oldSortingPanel != null)
            oldSortingPanel.SetActive(false);

        if (playerCamera == null)
            playerCamera = Camera.main;

        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.spatialBlend = 0f;
        audioSource.ignoreListenerPause = true;

        BuildProfessionalUI();
        mainPanel.SetActive(false);
        finalPanel.SetActive(false);
    }

    void Start()
    {
        if (sortingItems == null) return;

        foreach (SortingItem item in sortingItems)
        {
            if (item != null && item.rubbishObject != null)
                item.rubbishObject.SetActive(false);
        }
    }

    void Update()
    {
        if (answering && !isMoving && activeItemObj != null)
        {
            activeItemObj.transform.Rotate(Vector3.up, inspectRotateSpeed * Time.deltaTime, Space.World);
        }
    }

    public void SortPlastic() => CheckAnswer(WasteCategory.Plastic);
    public void SortMetal() => CheckAnswer(WasteCategory.Metal);
    public void SortGeneral() => CheckAnswer(WasteCategory.General);

    public void StartSorting()
    {
        if (oldSortingPanel != null)
            oldSortingPanel.SetActive(false);

        if (playerCamera == null)
            playerCamera = Camera.main;

        currentItem = 0;
        sortingScore = 0;
        answering = false;
        isMoving = false;

        finalPanel.SetActive(false);
        mainPanel.SetActive(true);

        StartCoroutine(BeginSortingSequence());
    }

    IEnumerator BeginSortingSequence()
    {
        if (playerCamera != null && sortingCameraPoint != null && !cameraFocused)
        {
            savedCamParent = playerCamera.transform.parent;
            savedCamLocalPos = playerCamera.transform.localPosition;
            savedCamLocalRot = playerCamera.transform.localRotation;

            Vector3 startPos = playerCamera.transform.position;
            Quaternion startRot = playerCamera.transform.rotation;

            Vector3 targetPos = sortingCameraPoint.position;
            Quaternion targetRot = sortingCameraPoint.rotation;

            if (binsLookTarget != null)
            {
                targetRot = Quaternion.LookRotation(binsLookTarget.position - targetPos);
            }
            else if (plasticBin != null && metalBin != null && generalBin != null)
            {
                Vector3 binsCenter = (plasticBin.position + metalBin.position + generalBin.position) / 3f + Vector3.up * 0.6f;
                targetRot = Quaternion.LookRotation(binsCenter - targetPos);
            }

            playerCamera.transform.SetParent(null, true);

            float elapsed = 0f;
            float duration = Mathf.Max(0.15f, cameraMoveDuration);
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float smoothT = t * t * (3f - 2f * t);

                playerCamera.transform.position = Vector3.Lerp(startPos, targetPos, smoothT);
                playerCamera.transform.rotation = Quaternion.Slerp(startRot, targetRot, smoothT);
                yield return null;
            }

            playerCamera.transform.position = targetPos;
            playerCamera.transform.rotation = targetRot;
            cameraFocused = true;
        }

        ShowCurrentItem();
    }

    void ShowCurrentItem()
    {
        if (sortingItems == null || currentItem >= sortingItems.Length)
        {
            FinishSorting();
            return;
        }

        foreach (SortingItem item in sortingItems)
        {
            if (item != null && item.rubbishObject != null)
                item.rubbishObject.SetActive(false);
        }

        SortingItem current = sortingItems[currentItem];
        activeItemObj = current.rubbishObject;

        string label = string.IsNullOrEmpty(current.displayName) && activeItemObj != null
            ? activeItemObj.name.Replace("_", " ")
            : current.displayName;

        progressText.text = $"ITEM {currentItem + 1} / {sortingItems.Length}";
        scoreText.text = $"{sortingScore}";
        itemNameText.text = $"Sort:  {label}";

        feedbackText.text = "Select the matching recycling bin below";
        feedbackText.color = new Color(0.78f, 0.90f, 0.94f);

        if (activeItemObj != null)
        {
            activeOriginalScale = activeItemObj.transform.localScale;
            if (activeOriginalScale == Vector3.zero)
                activeOriginalScale = Vector3.one;

            activeOriginalRotation = activeItemObj.transform.rotation;

            StartCoroutine(MoveFromBagToCamera(activeItemObj));
        }
        else
        {
            answering = true;
            SetButtons(true);
        }
    }

    IEnumerator MoveFromBagToCamera(GameObject obj)
    {
        isMoving = true;
        answering = false;
        SetButtons(false);

        obj.transform.SetParent(null, true);
        obj.SetActive(true);

        Vector3 startPos = itemSourcePoint != null
            ? itemSourcePoint.position
            : (sortingDisplayPoint != null ? sortingDisplayPoint.position + Vector3.down * 1.0f : transform.position);

        Vector3 startScale = activeOriginalScale * 0.2f;
        Vector3 targetScale = activeOriginalScale * displayScaleMultiplier;

        obj.transform.position = startPos;
        obj.transform.rotation = activeOriginalRotation;
        obj.transform.localScale = startScale;

        float elapsed = 0f;
        float duration = Mathf.Max(0.15f, moveFromBagDuration);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float smoothT = t * t * (3f - 2f * t);

            Vector3 endPos = sortingDisplayPoint != null ? sortingDisplayPoint.position : startPos + Vector3.forward * 2f;

            Vector3 pos = Vector3.Lerp(startPos, endPos, smoothT);
            pos.y += Mathf.Sin(t * Mathf.PI) * arcHeight;

            obj.transform.position = pos;
            obj.transform.localScale = Vector3.Lerp(startScale, targetScale, smoothT);
            yield return null;
        }

        if (sortingDisplayPoint != null)
        {
            obj.transform.SetParent(sortingDisplayPoint, false);
            obj.transform.localPosition = Vector3.zero;
        }
        obj.transform.rotation = activeOriginalRotation;
        obj.transform.localScale = targetScale;

        isMoving = false;
        answering = true;
        SetButtons(true);
    }

    void CheckAnswer(WasteCategory selectedCategory)
    {
        if (!answering || isMoving)
            return;

        answering = false;
        SetButtons(false);

        WasteCategory correct = sortingItems[currentItem].correctCategory;

        if (selectedCategory == correct)
        {
            sortingScore += 5;
            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.AddSortingMarks(5);
                ScoreManager.Instance.ShowPopup("+5", new Color(1f, 0.85f, 0.2f), true);
            }

            PlaySound(correctBinSound);
            feedbackText.text = $"CORRECT!  +5 COINS  ({selectedCategory} Bin)";
            feedbackText.color = new Color(0.42f, 0.95f, 0.55f);
        }
        else
        {
            sortingScore -= 5;
            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.AddSortingMarks(-5);
                ScoreManager.Instance.ShowPopup("-5", new Color(1f, 0.2f, 0.2f), false);
            }

            PlaySound(wrongBinSound);
            feedbackText.text = $"WRONG BIN!  -5 MARKS  (Correct: {correct})";
            feedbackText.color = new Color(1f, 0.3f, 0.3f);
        }

        scoreText.text = $"{sortingScore}";

        Transform targetBin = GetBinTransform(selectedCategory);
        StartCoroutine(MoveItemToBinAndHighlight(activeItemObj, targetBin));
    }

    Transform GetBinTransform(WasteCategory category)
    {
        switch (category)
        {
            case WasteCategory.Plastic: return plasticBin;
            case WasteCategory.Metal: return metalBin;
            case WasteCategory.General: return generalBin;
            default: return generalBin;
        }
    }

    IEnumerator MoveItemToBinAndHighlight(GameObject obj, Transform targetBin)
    {
        isMoving = true;

        if (obj != null && targetBin != null)
        {
            Vector3 startPos = obj.transform.position;
            Vector3 startScale = obj.transform.localScale;
            obj.transform.SetParent(null, true);

            Vector3 endPos = targetBin.position + Vector3.up * 0.6f;
            Vector3 endScale = activeOriginalScale * 0.25f;

            float elapsed = 0f;
            float duration = Mathf.Max(0.15f, moveToBinDuration);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float smoothT = t * t * (3f - 2f * t);

                Vector3 pos = Vector3.Lerp(startPos, endPos, smoothT);
                pos.y += Mathf.Sin(t * Mathf.PI) * arcHeight;

                obj.transform.position = pos;
                obj.transform.localScale = Vector3.Lerp(startScale, endScale, smoothT);
                yield return null;
            }

            obj.SetActive(false);
            obj.transform.localScale = activeOriginalScale;
            obj.transform.rotation = activeOriginalRotation;

            StartCoroutine(HighlightBin(targetBin));
        }
        else if (obj != null)
        {
            obj.SetActive(false);
        }

        yield return new WaitForSeconds(feedbackDelay);
        currentItem++;
        ShowCurrentItem();
    }

    IEnumerator HighlightBin(Transform bin)
    {
        Vector3 originalScale = bin.localScale;
        Vector3 poppedScale = originalScale * 1.18f;

        Renderer[] renderers = bin.GetComponentsInChildren<Renderer>();
        Color[] originalColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i].material.HasProperty("_BaseColor"))
                originalColors[i] = renderers[i].material.GetColor("_BaseColor");
            else if (renderers[i].material.HasProperty("_Color"))
                originalColors[i] = renderers[i].material.color;
        }

        float elapsed = 0f;
        float popDuration = 0.22f;
        while (elapsed < popDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / popDuration);
            bin.localScale = Vector3.Lerp(originalScale, poppedScale, t);
            for (int i = 0; i < renderers.Length; i++)
            {
                Color flash = Color.Lerp(originalColors[i], Color.yellow, t * 0.5f);
                if (renderers[i].material.HasProperty("_BaseColor"))
                    renderers[i].material.SetColor("_BaseColor", flash);
                else if (renderers[i].material.HasProperty("_Color"))
                    renderers[i].material.color = flash;
            }
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < popDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / popDuration);
            bin.localScale = Vector3.Lerp(poppedScale, originalScale, t);
            for (int i = 0; i < renderers.Length; i++)
            {
                Color restore = Color.Lerp(Color.yellow, originalColors[i], t);
                if (renderers[i].material.HasProperty("_BaseColor"))
                    renderers[i].material.SetColor("_BaseColor", restore);
                else if (renderers[i].material.HasProperty("_Color"))
                    renderers[i].material.color = restore;
            }
            yield return null;
        }

        bin.localScale = originalScale;
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i].material.HasProperty("_BaseColor"))
                renderers[i].material.SetColor("_BaseColor", originalColors[i]);
            else if (renderers[i].material.HasProperty("_Color"))
                renderers[i].material.color = originalColors[i];
        }
    }

    void FinishSorting()
    {
        if (LevelTimer.Instance != null)
            LevelTimer.Instance.PauseTimer();

        if (levelCompleteSound != null && audioSource != null)
        {
            audioSource.Stop();
            audioSource.volume = 1f;
            audioSource.mute = false;
            audioSource.PlayOneShot(levelCompleteSound);
        }

        if (sortingItems != null)
        {
            foreach (SortingItem item in sortingItems)
            {
                if (item != null && item.rubbishObject != null)
                    item.rubbishObject.SetActive(false);
            }
        }

        SetButtons(false);
        mainPanel.SetActive(false);

        int collectMarks = ScoreManager.Instance != null ? ScoreManager.Instance.collectScore : 0;
        int lifePenalty = ScoreManager.Instance != null ? ScoreManager.Instance.lifePenaltyTotal : 0;
        int totalMarks = Mathf.Max(0, collectMarks + sortingScore - lifePenalty);

        finalScoreText.text =
            "LEVEL 1 COMPLETED!\n\n" +
            $"Collecting Marks:  +{collectMarks}\n" +
            $"Sorting Marks:  {(sortingScore >= 0 ? "+" : "")}{sortingScore}\n" +
            $"Life Penalty:  -{lifePenalty}\n\n" +
            $"<color=#FFD54F>TOTAL SCORE: {totalMarks}</color>\n\n" +
            "<size=22>Great job! Ready for Level 2?</size>";

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        finalPanel.SetActive(true);
    }

    public void LoadNextLevel()
    {
        if (string.IsNullOrWhiteSpace(nextLevelSceneName))
        {
            Debug.LogWarning("SortingManager: nextLevelSceneName is empty.");
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(nextLevelSceneName))
        {
            Debug.LogError($"SortingManager: Scene '{nextLevelSceneName}' is not in Build Profiles / Build Settings Scene List.");
            return;
        }

        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene(nextLevelSceneName);
    }

    void PlaySound(AudioClip clip)
    {
        if (audioSource != null && clip != null)
            audioSource.PlayOneShot(clip);
    }

    void SetButtons(bool state)
    {
        if (plasticButton != null) plasticButton.interactable = state;
        if (metalButton != null) metalButton.interactable = state;
        if (generalButton != null) generalButton.interactable = state;
    }

    void BuildProfessionalUI()
    {
        GameObject canvasObj = new GameObject("SortingCanvas");
        sortingCanvas = canvasObj.AddComponent<Canvas>();
        sortingCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        sortingCanvas.sortingOrder = 25;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        canvasObj.AddComponent<GraphicRaycaster>();

        mainPanel = CreateUI("SortingPanel_Pro", canvasObj.transform);
        Image bg = mainPanel.AddComponent<Image>();
        bg.color = new Color(0.06f, 0.14f, 0.19f, 0.94f);
        SetAnchors(mainPanel.GetComponent<RectTransform>(), new Vector2(0.14f, 0.03f), new Vector2(0.86f, 0.30f));

        GameObject accent = CreateUI("TopAccentBar", mainPanel.transform);
        accent.AddComponent<Image>().color = new Color(0.18f, 0.78f, 0.76f, 1f);
        SetAnchors(accent.GetComponent<RectTransform>(), new Vector2(0f, 0.97f), new Vector2(1f, 1f));

        progressText = CreateTMP("ProgressText", mainPanel.transform, "ITEM 1 / 10", 22, FontStyles.Bold, new Color(0.68f, 0.90f, 0.98f));
        SetAnchors(progressText.rectTransform, new Vector2(0.03f, 0.76f), new Vector2(0.28f, 0.94f));
        progressText.alignment = TextAlignmentOptions.Left;

        titleText = CreateTMP("TitleText", mainPanel.transform, "WASTE SORTING STATION", 26, FontStyles.Bold, new Color(1f, 0.84f, 0.32f));
        SetAnchors(titleText.rectTransform, new Vector2(0.28f, 0.76f), new Vector2(0.72f, 0.94f));
        titleText.alignment = TextAlignmentOptions.Center;

        if (coinSprite != null)
        {
            GameObject coinIcon = CreateUI("CoinIcon", mainPanel.transform);
            Image ci = coinIcon.AddComponent<Image>();
            ci.sprite = coinSprite;
            ci.preserveAspect = true;
            SetAnchors(coinIcon.GetComponent<RectTransform>(), new Vector2(0.83f, 0.78f), new Vector2(0.875f, 0.92f));
        }

        scoreText = CreateTMP("ScoreText", mainPanel.transform, "0", 26, FontStyles.Bold, new Color(1f, 0.85f, 0.25f));
        SetAnchors(scoreText.rectTransform, new Vector2(0.88f, 0.76f), new Vector2(0.97f, 0.94f));
        scoreText.alignment = TextAlignmentOptions.Left;

        itemNameText = CreateTMP("ItemNameText", mainPanel.transform, "Sort Item", 28, FontStyles.Bold, Color.white);
        SetAnchors(itemNameText.rectTransform, new Vector2(0.04f, 0.56f), new Vector2(0.96f, 0.76f));
        itemNameText.alignment = TextAlignmentOptions.Center;

        feedbackText = CreateTMP("FeedbackText", mainPanel.transform, "", 20, FontStyles.Normal, new Color(0.80f, 0.92f, 0.96f));
        SetAnchors(feedbackText.rectTransform, new Vector2(0.04f, 0.44f), new Vector2(0.96f, 0.58f));
        feedbackText.alignment = TextAlignmentOptions.Center;

        plasticButton = CreateBinButton(
            "PlasticBinButton", mainPanel.transform,
            "PLASTIC BIN", "Bottles & Bags",
            new Color(0.10f, 0.46f, 0.82f), new Color(0.28f, 0.68f, 1f),
            new Vector2(0.04f, 0.08f), new Vector2(0.33f, 0.41f)
        );
        metalButton = CreateBinButton(
            "MetalBinButton", mainPanel.transform,
            "METAL BIN", "Tins & Cans",
            new Color(0.78f, 0.16f, 0.16f), new Color(1f, 0.38f, 0.35f),
            new Vector2(0.355f, 0.08f), new Vector2(0.645f, 0.41f)
        );
        generalButton = CreateBinButton(
            "GeneralBinButton", mainPanel.transform,
            "GENERAL BIN", "Paper Cups & Waste",
            new Color(0.18f, 0.49f, 0.20f), new Color(0.45f, 0.82f, 0.46f),
            new Vector2(0.67f, 0.08f), new Vector2(0.96f, 0.41f)
        );

        plasticButton.onClick.AddListener(SortPlastic);
        metalButton.onClick.AddListener(SortMetal);
        generalButton.onClick.AddListener(SortGeneral);

        finalPanel = CreateUI("FinalScorePanel", canvasObj.transform);
        Image finalBg = finalPanel.AddComponent<Image>();
        finalBg.color = new Color(0.06f, 0.14f, 0.19f, 0.96f);
        SetAnchors(finalPanel.GetComponent<RectTransform>(), new Vector2(0.26f, 0.24f), new Vector2(0.74f, 0.76f));

        GameObject finalAccent = CreateUI("FinalAccent", finalPanel.transform);
        finalAccent.AddComponent<Image>().color = new Color(1f, 0.84f, 0.32f, 1f);
        SetAnchors(finalAccent.GetComponent<RectTransform>(), new Vector2(0f, 0.97f), new Vector2(1f, 1f));

        finalScoreText = CreateTMP("FinalScoreText", finalPanel.transform, "", 28, FontStyles.Bold, Color.white);
        SetAnchors(finalScoreText.rectTransform, new Vector2(0.08f, 0.26f), new Vector2(0.92f, 0.90f));
        finalScoreText.alignment = TextAlignmentOptions.Center;

        GameObject nextBtnObj = CreateUI("NextLevel2Button", finalPanel.transform);
        nextBtnObj.AddComponent<Image>().color = new Color(0.18f, 0.65f, 0.34f);
        nextLevelButton = nextBtnObj.AddComponent<Button>();
        SetAnchors(nextBtnObj.GetComponent<RectTransform>(), new Vector2(0.22f, 0.08f), new Vector2(0.78f, 0.22f));

        TMP_Text nextLabel = CreateTMP("NextLabel", nextBtnObj.transform, "NEXT: LEVEL 2  →", 24, FontStyles.Bold, Color.white);
        SetAnchors(nextLabel.rectTransform, Vector2.zero, Vector2.one);
        nextLabel.alignment = TextAlignmentOptions.Center;

        nextLevelButton.onClick.AddListener(LoadNextLevel);
    }

    Button CreateBinButton(string name, Transform parent, string title, string subtitle,
        Color baseColor, Color rimColor, Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject go = CreateUI(name, parent);
        go.AddComponent<Image>().color = baseColor;

        Button btn = go.AddComponent<Button>();
        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
        cb.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        cb.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.55f);
        btn.colors = cb;

        SetAnchors(go.GetComponent<RectTransform>(), anchorMin, anchorMax);

        GameObject lid = CreateUI("BinLid", go.transform);
        lid.AddComponent<Image>().color = rimColor;
        SetAnchors(lid.GetComponent<RectTransform>(), new Vector2(0f, 0.84f), new Vector2(1f, 1f));

        TMP_Text mainLabel = CreateTMP("Label", go.transform, title, 23, FontStyles.Bold, Color.white);
        SetAnchors(mainLabel.rectTransform, new Vector2(0.06f, 0.36f), new Vector2(0.94f, 0.80f));
        mainLabel.alignment = TextAlignmentOptions.Center;

        TMP_Text subLabel = CreateTMP("SubLabel", go.transform, subtitle, 16, FontStyles.Normal, new Color(0.90f, 0.96f, 1f, 0.9f));
        SetAnchors(subLabel.rectTransform, new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.38f));
        subLabel.alignment = TextAlignmentOptions.Center;

        return btn;
    }

    GameObject CreateUI(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    TMP_Text CreateTMP(string name, Transform parent, string text, int size, FontStyles style, Color color)
    {
        GameObject go = CreateUI(name, parent);
        TMP_Text tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.color = color;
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