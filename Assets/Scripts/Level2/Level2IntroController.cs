using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

public class Level2IntroController : MonoBehaviour
{
    [Header("Video & Scene Settings")]
    public VideoClip introVideoClip;
    public string introVideoUrl = "";
    public string level2SceneName = "Lagoon_Level2 1";
    public int renderTextureWidth = 1920;
    public int renderTextureHeight = 1080;
    public float missingVideoFallbackDelay = 1.5f;

    [Header("End Screen Titles")]
    public string endScreenTitle = "READY TO CLEAN THE LAGOON";
    public string endScreenSubtitle = "Collect 20 Rubbish  •  Avoid Rocks  •  Sort & Recycle";

    private RawImage videoRawImage;
    private VideoPlayer videoPlayer;
    private RenderTexture videoRenderTexture;

    private GameObject skipButtonObj;
    private Button skipButton;
    private GameObject timePillObj;
    private Text timeCounterText;
    private GameObject progressBarContainer;
    private Image progressFillImage;

    private GameObject endOverlayObj;
    private RectTransform startCardRect;
    private Button startButton;

    private Sprite roundedPillSprite;
    private Sprite roundedBorderSprite;
    private Sprite flatSprite;
    private bool isFinished = false;

    private void Start()
    {
        EnsureEventSystemExists();
        CreateProceduralSprites();
        BuildIntroUIAtRuntime();
        SetupAndPlayVideo();
    }

    private void Update()
    {
        if (!isFinished && videoPlayer != null && videoPlayer.length > 0.01)
        {
            float current = (float)videoPlayer.time;
            float total = (float)videoPlayer.length;
            float progress = Mathf.Clamp01(current / total);

            if (progressFillImage != null)
                progressFillImage.fillAmount = progress;

            if (timeCounterText != null)
                timeCounterText.text = $"{FormatTime(current)} / {FormatTime(total)}";
        }

        if (isFinished && startCardRect != null && startCardRect.gameObject.activeInHierarchy)
        {
            float pulse = 1f + Mathf.Sin(Time.unscaledTime * 2.2f) * 0.01f;
            startCardRect.localScale = new Vector3(pulse, pulse, 1f);
        }
    }

    private string FormatTime(float sec)
    {
        int s = Mathf.FloorToInt(sec);
        return $"{s / 60}:{s % 60:00}";
    }

    private void OnDestroy()
    {
        if (videoPlayer != null)
            videoPlayer.loopPointReached -= OnVideoFinished;

        if (skipButton != null)
            skipButton.onClick.RemoveListener(SkipIntro);

        if (startButton != null)
            startButton.onClick.RemoveListener(StartLevel2);

        if (videoRenderTexture != null)
        {
            if (videoPlayer != null && videoPlayer.targetTexture == videoRenderTexture)
                videoPlayer.targetTexture = null;

            videoRenderTexture.Release();
            Destroy(videoRenderTexture);
            videoRenderTexture = null;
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

    private void CreateProceduralSprites()
    {
        roundedPillSprite = BuildRoundedRectSprite(160, 72, 34f, false, 0f);
        roundedBorderSprite = BuildRoundedRectSprite(160, 72, 34f, true, 4f);

        Texture2D wTex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        Color[] cols = new Color[16];
        for (int i = 0; i < cols.Length; i++) cols[i] = Color.white;
        wTex.SetPixels(cols);
        wTex.Apply();
        flatSprite = Sprite.Create(wTex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
    }

    private Sprite BuildRoundedRectSprite(int width, int height, float radius, bool borderOnly, float thickness)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        float r = Mathf.Clamp(radius, 1f, Mathf.Min(width, height) * 0.5f - 1f);
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float dx = Mathf.Max(r - x, 0f, x - (width - 1f - r));
                float dy = Mathf.Max(r - y, 0f, y - (height - 1f - r));
                float dist = Mathf.Sqrt(dx * dx + dy * dy);

                float alpha = 1f - Mathf.Clamp01(dist - (r - 1f));
                if (borderOnly)
                {
                    float inner = Mathf.Clamp01(dist - (r - thickness - 1f));
                    alpha *= inner;
                }

                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();

        Vector4 border = new Vector4(r, r, r, r);
        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
    }

    private void BuildIntroUIAtRuntime()
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        GameObject canvasGO = new GameObject("Level2IntroCanvas");
        canvasGO.transform.SetParent(transform, false);

        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasGO.AddComponent<GraphicRaycaster>();

        // 1. Dark Backdrop
        GameObject bgGO = new GameObject("Backdrop");
        bgGO.transform.SetParent(canvasGO.transform, false);
        StretchFullScreen(bgGO.AddComponent<RectTransform>());
        bgGO.AddComponent<Image>().color = new Color(0.02f, 0.05f, 0.09f, 1f);

        // 2. Full-screen Video
        GameObject videoGO = new GameObject("VideoScreen");
        videoGO.transform.SetParent(canvasGO.transform, false);
        StretchFullScreen(videoGO.AddComponent<RectTransform>());
        videoRawImage = videoGO.AddComponent<RawImage>();
        videoRawImage.color = Color.white;

        videoRenderTexture = new RenderTexture(
            Mathf.Max(640, renderTextureWidth),
            Mathf.Max(360, renderTextureHeight),
            0, RenderTextureFormat.ARGB32);
        videoRenderTexture.Create();
        videoRawImage.texture = videoRenderTexture;

        videoPlayer = videoGO.AddComponent<VideoPlayer>();
        videoPlayer.playOnAwake = false;
        videoPlayer.isLooping = false;
        videoPlayer.renderMode = VideoRenderMode.RenderTexture;
        videoPlayer.aspectRatio = VideoAspectRatio.FitOutside;
        videoPlayer.targetTexture = videoRenderTexture;
        videoPlayer.audioOutputMode = VideoAudioOutputMode.Direct;
        videoPlayer.loopPointReached += OnVideoFinished;

        // 3. Bottom Thin Progress Bar
        progressBarContainer = new GameObject("VideoProgressBar");
        progressBarContainer.transform.SetParent(canvasGO.transform, false);
        RectTransform pbRect = progressBarContainer.AddComponent<RectTransform>();
        pbRect.anchorMin = new Vector2(0f, 0f);
        pbRect.anchorMax = new Vector2(1f, 0f);
        pbRect.pivot = new Vector2(0.5f, 0f);
        pbRect.anchoredPosition = Vector2.zero;
        pbRect.sizeDelta = new Vector2(0f, 10f);
        Image pbBg = progressBarContainer.AddComponent<Image>();
        pbBg.sprite = flatSprite;
        pbBg.color = new Color(0.02f, 0.05f, 0.10f, 0.85f);

        GameObject fillGO = new GameObject("Fill");
        fillGO.transform.SetParent(progressBarContainer.transform, false);
        StretchFullScreen(fillGO.AddComponent<RectTransform>());
        progressFillImage = fillGO.AddComponent<Image>();
        progressFillImage.sprite = flatSprite;
        progressFillImage.type = Image.Type.Filled;
        progressFillImage.fillMethod = Image.FillMethod.Horizontal;
        progressFillImage.fillAmount = 0f;
        progressFillImage.color = new Color(0.18f, 0.95f, 0.74f, 1f);

        // 4. Bottom-Left Crisp Time Counter Pill
        timePillObj = new GameObject("TimePill");
        timePillObj.transform.SetParent(canvasGO.transform, false);
        RectTransform tRect = timePillObj.AddComponent<RectTransform>();
        tRect.anchorMin = new Vector2(0f, 0f);
        tRect.anchorMax = new Vector2(0f, 0f);
        tRect.pivot = new Vector2(0f, 0f);
        tRect.anchoredPosition = new Vector2(40f, 32f);
        tRect.sizeDelta = new Vector2(190f, 64f);

        Image tBg = timePillObj.AddComponent<Image>();
        tBg.sprite = roundedPillSprite;
        tBg.type = Image.Type.Sliced;
        tBg.color = new Color(0.03f, 0.08f, 0.16f, 0.88f);
        AddBorderOverlay(timePillObj.transform, new Color(1f, 1f, 1f, 0.35f));

        timeCounterText = CreateCrispText(timePillObj.transform, "Text", "0:00 / 0:12", 26, FontStyle.Bold,
            Color.white, TextAnchor.MiddleCenter, font);
        StretchFullScreen(timeCounterText.rectTransform);

        // 5. Bottom-Right Large Crisp SKIP Button
        skipButtonObj = CreateGlassButton(canvasGO.transform, "SkipButton", "SKIP  »",
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
            new Vector2(-40f, 32f), new Vector2(240f, 78f),
            new Color(0.03f, 0.09f, 0.18f, 0.94f),
            new Color(0.32f, 0.94f, 1f, 0.95f),
            32, font, out skipButton);
        skipButton.onClick.AddListener(SkipIntro);

        // 6. End Screen Overlay (Hidden during video)
        endOverlayObj = new GameObject("EndScreenOverlay");
        endOverlayObj.transform.SetParent(canvasGO.transform, false);
        StretchFullScreen(endOverlayObj.AddComponent<RectTransform>());
        endOverlayObj.AddComponent<Image>().color = new Color(0.02f, 0.06f, 0.12f, 0.84f);

        GameObject cardGO = new GameObject("StartCard");
        cardGO.transform.SetParent(endOverlayObj.transform, false);
        startCardRect = cardGO.AddComponent<RectTransform>();
        startCardRect.anchorMin = new Vector2(0.5f, 0.5f);
        startCardRect.anchorMax = new Vector2(0.5f, 0.5f);
        startCardRect.pivot = new Vector2(0.5f, 0.5f);
        startCardRect.sizeDelta = new Vector2(920f, 410f);
        startCardRect.anchoredPosition = Vector2.zero;

        Image cardBg = cardGO.AddComponent<Image>();
        cardBg.sprite = roundedPillSprite;
        cardBg.type = Image.Type.Sliced;
        cardBg.color = new Color(0.04f, 0.10f, 0.19f, 0.97f);
        AddBorderOverlay(cardGO.transform, new Color(0.24f, 0.96f, 0.72f, 0.90f));

        Text titleTxt = CreateCrispText(cardGO.transform, "EndTitle", endScreenTitle, 52, FontStyle.Bold,
            new Color(1f, 0.95f, 0.65f, 1f), TextAnchor.MiddleCenter, font);
        titleTxt.rectTransform.anchorMin = new Vector2(0.05f, 0.60f);
        titleTxt.rectTransform.anchorMax = new Vector2(0.95f, 0.88f);
        titleTxt.rectTransform.offsetMin = Vector2.zero;
        titleTxt.rectTransform.offsetMax = Vector2.zero;

        Text subTxt = CreateCrispText(cardGO.transform, "EndSubtitle", endScreenSubtitle, 28, FontStyle.Bold,
            Color.white, TextAnchor.MiddleCenter, font);
        subTxt.rectTransform.anchorMin = new Vector2(0.05f, 0.43f);
        subTxt.rectTransform.anchorMax = new Vector2(0.95f, 0.60f);
        subTxt.rectTransform.offsetMin = Vector2.zero;
        subTxt.rectTransform.offsetMax = Vector2.zero;

        CreateGlassButton(cardGO.transform, "StartLevel2Button", "START LEVEL 2  ▶",
            new Vector2(0.5f, 0.22f), new Vector2(0.5f, 0.22f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(440f, 96f),
            new Color(0.06f, 0.72f, 0.42f, 1f),
            new Color(0.80f, 1f, 0.90f, 1f),
            34, font, out startButton);
        startButton.onClick.AddListener(StartLevel2);

        endOverlayObj.SetActive(false);
    }

    private void AddBorderOverlay(Transform parent, Color borderColor)
    {
        GameObject borderGO = new GameObject("Border");
        borderGO.transform.SetParent(parent, false);
        StretchFullScreen(borderGO.AddComponent<RectTransform>());
        Image borderImg = borderGO.AddComponent<Image>();
        borderImg.sprite = roundedBorderSprite;
        borderImg.type = Image.Type.Sliced;
        borderImg.color = borderColor;
        borderImg.raycastTarget = false;
    }

    private GameObject CreateGlassButton(Transform parent, string name, string label,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 anchoredPos, Vector2 sizeDelta, Color bgColor, Color borderColor,
        int fontSize, Font font, out Button button)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);

        RectTransform rect = go.AddComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = sizeDelta;

        Image img = go.AddComponent<Image>();
        img.sprite = roundedPillSprite;
        img.type = Image.Type.Sliced;
        img.color = bgColor;

        AddBorderOverlay(go.transform, borderColor);

        button = go.AddComponent<Button>();
        button.targetGraphic = img;

        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
        colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
        button.colors = colors;

        Text txt = CreateCrispText(go.transform, "Label", label, fontSize, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, font);
        StretchFullScreen(txt.rectTransform);

        return go;
    }

    private Text CreateCrispText(Transform parent, string name, string text, int fontSize,
        FontStyle style, Color color, TextAnchor alignment, Font font)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);

        Text txt = go.AddComponent<Text>();
        txt.text = text;
        txt.fontSize = fontSize;
        txt.fontStyle = style;
        txt.color = color;
        txt.alignment = alignment;
        txt.font = font;
        txt.raycastTarget = false;

        return txt;
    }

    private void SetupAndPlayVideo()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (introVideoClip != null)
        {
            videoPlayer.source = VideoSource.VideoClip;
            videoPlayer.clip = introVideoClip;
            videoPlayer.Play();
        }
        else if (!string.IsNullOrWhiteSpace(introVideoUrl))
        {
            videoPlayer.source = VideoSource.Url;
            videoPlayer.url = introVideoUrl;
            videoPlayer.Play();
        }
        else
        {
            Invoke(nameof(ShowStartOverlay), Mathf.Max(0.1f, missingVideoFallbackDelay));
        }
    }

    public void SkipIntro()
    {
        if (videoPlayer != null && videoPlayer.isPlaying)
            videoPlayer.Pause();

        ShowStartOverlay();
    }

    private void OnVideoFinished(VideoPlayer vp)
    {
        ShowStartOverlay();
    }

    private void ShowStartOverlay()
    {
        if (isFinished) return;
        isFinished = true;

        if (skipButtonObj != null) skipButtonObj.SetActive(false);
        if (timePillObj != null) timePillObj.SetActive(false);
        if (progressBarContainer != null) progressBarContainer.SetActive(false);

        if (endOverlayObj != null)
        {
            endOverlayObj.transform.SetAsLastSibling();
            endOverlayObj.SetActive(true);
        }
    }

    public void StartLevel2()
    {
        if (!string.IsNullOrWhiteSpace(level2SceneName))
            SceneManager.LoadScene(level2SceneName);
    }

    private void StretchFullScreen(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}