using UnityEngine;
using UnityEngine.Video;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class IntroVideoController : MonoBehaviour
{
    public VideoPlayer videoPlayer;
    public Button skipButton;
    public Button continueButton;
    public Image coverImage;
    void Start()
    {
        coverImage.gameObject.SetActive(true);
        continueButton.gameObject.SetActive(false);

        videoPlayer.playOnAwake = false;
        videoPlayer.waitForFirstFrame = true;

        videoPlayer.prepareCompleted += OnVideoPrepared;
        videoPlayer.loopPointReached += OnVideoFinished;

        videoPlayer.Prepare();
    }

    void OnVideoPrepared(VideoPlayer vp)
    {
        coverImage.gameObject.SetActive(false);
        videoPlayer.Play();
    }

    void OnVideoFinished(VideoPlayer vp)
    {
        ShowContinueButton();
    }

    public void SkipIntroduction()
    {
        videoPlayer.Stop();
        ShowContinueButton();
    }

    void ShowContinueButton()
    {
        skipButton.gameObject.SetActive(false);
        continueButton.gameObject.SetActive(true);
    }

    public void ContinueToQuestion()
    {
        SceneManager.LoadScene("StartQuestion");
    }

    void OnDestroy()
    {
        if (videoPlayer != null)
        {
            videoPlayer.prepareCompleted -= OnVideoPrepared;
            videoPlayer.loopPointReached -= OnVideoFinished;
        }
    }
}