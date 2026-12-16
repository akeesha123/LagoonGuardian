using UnityEngine;
using UnityEngine.Video;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class Level1InstructionController : MonoBehaviour
{
    public VideoPlayer videoPlayer;

    public GameObject missionPanel;
    public GameObject instructionVideoPanel;

    public Button startGameplayButton;

    void Start()
    {
        // Stop the video when the scene starts
        videoPlayer.Stop();

        // Hide the instruction video panel
        instructionVideoPanel.SetActive(false);

        // Hide the gameplay button
        startGameplayButton.gameObject.SetActive(false);
    }

    // Called when player clicks the MissionPanel button
    public void PlayInstructionVideo()
    {
        missionPanel.SetActive(false);
        instructionVideoPanel.SetActive(true);

        startGameplayButton.gameObject.SetActive(false);

        videoPlayer.Stop();
        videoPlayer.Play();
    }

    // Called when the video finishes
    void OnEnable()
    {
        if (videoPlayer != null)
            videoPlayer.loopPointReached += OnVideoFinished;
    }

    void OnDisable()
    {
        if (videoPlayer != null)
            videoPlayer.loopPointReached -= OnVideoFinished;
    }

    void OnVideoFinished(VideoPlayer vp)
    {
        startGameplayButton.gameObject.SetActive(true);
    }
    public void StartGameplay()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("Lagoon_Level1_New");
    }
}