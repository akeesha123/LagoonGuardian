using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

public class Level2ObstaclePenalty : MonoBehaviour
{
    [Header("Level 2 Settings")]
    public int marks = 100;
    public int obstaclePenalty = 5;
    public int targetRubbishCount = 20;
    public float timeLimitSeconds = 180f;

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

    private int collectedRubbish = 0;
    private float remainingTime;
    private bool isGameEnded = false;
    private bool isTransitioningToNextLevel = false;

    private GameObject goToLevel3ButtonObj;
    private Button goToLevel3Button;

    private void Start()
    {
        remainingTime = timeLimitSeconds;

        CreateGoToLevel3ButtonAtRuntime();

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
    }

    private void CreateGoToLevel3ButtonAtRuntime()
    {
        if (goToLevel3ButtonObj != null) return;

        Canvas targetCanvas = FindAnyObjectByType<Canvas>();
        if (targetCanvas == null)
        {
            GameObject canvasGO = new GameObject("RuntimeCanvas");
            targetCanvas = canvasGO.AddComponent<Canvas>();
            targetCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGO.AddComponent<CanvasScaler>();
            canvasGO.AddComponent<GraphicRaycaster>();
        }

        // Button GameObject eka code ekenma hadanawa
        goToLevel3ButtonObj = new GameObject("GoToLevel3Button");
        goToLevel3ButtonObj.transform.SetParent(targetCanvas.transform, false);
        goToLevel3ButtonObj.transform.SetAsLastSibling();

        RectTransform btnRect = goToLevel3ButtonObj.AddComponent<RectTransform>();
        btnRect.anchorMin = new Vector2(0.5f, 0.5f);
        btnRect.anchorMax = new Vector2(0.5f, 0.5f);
        btnRect.pivot = new Vector2(0.5f, 0.5f);
        btnRect.sizeDelta = new Vector2(280f, 75f);
        btnRect.anchoredPosition = Vector2.zero;

        Image btnImage = goToLevel3ButtonObj.AddComponent<Image>();
        btnImage.color = new Color(0.10f, 0.65f, 0.35f, 1f);

        goToLevel3Button = goToLevel3ButtonObj.AddComponent<Button>();
        goToLevel3Button.targetGraphic = btnImage;
        goToLevel3Button.onClick.AddListener(LoadLevel3);

        // Button eka athule Text eka code ekenma hadanawa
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
        btnText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // Video iwara wenakan button eka hide karala thiyanawa
        goToLevel3ButtonObj.SetActive(false);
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
        if (isTransitioningToNextLevel) return;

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
        if (isGameEnded || isTransitioningToNextLevel) return;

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
        if (isGameEnded || isTransitioningToNextLevel) return;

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

    public void AddRubbish()
    {
        if (isGameEnded || isTransitioningToNextLevel) return;

        collectedRubbish++;
        marks += 5;
        UpdateStatusUI();
    }

    private void CheckRecyclingStation()
    {
        if (collectedRubbish >= targetRubbishCount)
        {
            StartRecycleVideo();
        }
        else if (statusText != null)
        {
            int left = targetRubbishCount - collectedRubbish;
            statusText.text = $"Collect {left} more rubbish before returning! (Marks: {marks})";
        }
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
                // Video screen ekata udin button eka thiyanna (iwara unama penna)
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