using UnityEngine;
using UnityEngine.SceneManagement;

public class Level1IntroductionManager : MonoBehaviour
{
    public void StartLevel1()
    {
        SceneManager.LoadScene("Lagoon_Level1_New");
    }
}