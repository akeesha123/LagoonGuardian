using UnityEngine;
using UnityEngine.Video;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class IntroVideoController : MonoBehaviour
{
    public VideoPlayer videoPlayer;
    public Button skipButton;
    public Button continueButton;

    void Start()
    {
        continueButton.gameObject.SetActive(false);

        videoPlayer.loopPointReached += OnVideoFinished;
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
}