using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;
using TMPro;

public class Level1InstructionButtonController : MonoBehaviour
{
    [Header("Scene & Video References")]
    public string level1SceneName = "Lagoon_Level1";
    public VideoPlayer instructionVideoPlayer;

    [Header("Optional: Reuse your HowToPlayController")]
    public HowToPlayController howToPlayController;

    private Canvas uiCanvas;
    private Button howToPlayBtn;
    private Button startGameBtn;

    void Awake()
    {
        if (instructionVideoPlayer == null)
            instructionVideoPlayer = FindFirstObjectByType<VideoPlayer>();

        if (howToPlayController == null)
            howToPlayController = FindFirstObjectByType<HowToPlayController>();

        BuildSideButtonsUI();
    }

    public void OpenHowToPlayAndPauseVideo()
    {
        if (instructionVideoPlayer != null && instructionVideoPlayer.isPlaying)
        {
            instructionVideoPlayer.Pause();
        }

        if (howToPlayController != null)
        {
            howToPlayController.OpenHowToPlay();
        }
        else
        {
            Debug.LogWarning("HowToPlayController not found in this scene! Add HowToPlayController to an empty GameObject in Level1Introduction.");
        }
    }

    public void GoStraightToGame()
    {
        if (instructionVideoPlayer != null)
            instructionVideoPlayer.Stop();

        Time.timeScale = 1f;
        SceneManager.LoadScene(level1SceneName);
    }

    void BuildSideButtonsUI()
    {
        GameObject canvasObj = new GameObject("InstructionButtonsCanvas");
        canvasObj.transform.SetParent(transform, false);

        uiCanvas = canvasObj.AddComponent<Canvas>();
        uiCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        uiCanvas.sortingOrder = 40;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasObj.AddComponent<GraphicRaycaster>();

        // 1. "HOW TO PLAY" button (bottom-left)
        howToPlayBtn = CreateActionButton(
            "HowToPlayButton", canvasObj.transform,
            "HOW TO PLAY",
            new Color(0.10f, 0.46f, 0.62f, 0.94f),
            new Vector2(0.03f, 0.04f), new Vector2(0.22f, 0.12f)
        );
        howToPlayBtn.onClick.AddListener(OpenHowToPlayAndPauseVideo);

        // 2. "START LEVEL 1 →" button (bottom-right)
        startGameBtn = CreateActionButton(
            "SkipToGameButton", canvasObj.transform,
            "START LEVEL 1  →",
            new Color(0.18f, 0.65f, 0.34f, 0.95f),
            new Vector2(0.76f, 0.04f), new Vector2(0.97f, 0.12f)
        );
        startGameBtn.onClick.AddListener(GoStraightToGame);
    }

    Button CreateActionButton(string name, Transform parent, string labelText, Color bgColor, Vector2 min, Vector2 max)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        go.GetComponent<Image>().color = bgColor;

        GameObject textObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObj.transform.SetParent(go.transform, false);

        RectTransform textRT = textObj.GetComponent<RectTransform>();
        textRT.anchorMin = new Vector2(0.06f, 0.08f);
        textRT.anchorMax = new Vector2(0.94f, 0.92f);
        textRT.offsetMin = Vector2.zero;
        textRT.offsetMax = Vector2.zero;

        TMP_Text tmp = textObj.GetComponent<TextMeshProUGUI>();
        tmp.text = labelText;
        tmp.fontSize = 24;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 14;
        tmp.fontSizeMax = 26;

        return go.GetComponent<Button>();
    }
}
