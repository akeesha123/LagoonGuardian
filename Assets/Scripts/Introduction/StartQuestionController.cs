using UnityEngine;
using UnityEngine.SceneManagement;

public class StartQuestionManager : MonoBehaviour
{
    public void YesButton()
    {
        SceneManager.LoadScene("Level1Introduction");
    }

    public void NoButton()
    {
        SceneManager.LoadScene("MainMenu");
    }
}