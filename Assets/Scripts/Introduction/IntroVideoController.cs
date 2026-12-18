using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

public class IntroVideoController : MonoBehaviour
{
    [Header("Video Setup")]
    public VideoPlayer videoPlayer;

    [Header("Scene Flow")]
    public string nextSceneName = "Lagoon_Level1_New";

    private bool hasTransitioned = false;

    private void Start()
    {
        if (videoPlayer != null)
        {
            videoPlayer.loopPointReached += OnVideoFinished;
        }
    }

    private void OnDestroy()
    {
        if (videoPlayer != null)
        {
            videoPlayer.loopPointReached -= OnVideoFinished;
        }
    }

    private void OnVideoFinished(VideoPlayer vp)
    {
        LoadNextScene();
    }

    // Call this from your Skip Button OnClick() event
    public void SkipVideo()
    {
        if (videoPlayer != null && videoPlayer.isPlaying)
        {
            videoPlayer.Stop();
        }

        LoadNextScene();
    }

    private void LoadNextScene()
    {
        if (hasTransitioned) return;
        hasTransitioned = true;

        SceneManager.LoadScene(nextSceneName);
    }
}
