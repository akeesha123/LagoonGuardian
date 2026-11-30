using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class LifeManager : MonoBehaviour
{
    public int maxLives = 3;
    private int currentLives;

    public Image[] lifeIcons;
    public TMP_Text gameOverText;

    private bool gameOver = false;

    void Start()
    {
        currentLives = maxLives;

        if (gameOverText != null)
            gameOverText.gameObject.SetActive(false);

        UpdateLives();
    }

    public void LoseLife()
    {
        if (gameOver)
            return;

        currentLives--;

        UpdateLives();

        if (currentLives <= 0)
        {
            gameOver = true;

            if (gameOverText != null)
                gameOverText.gameObject.SetActive(true);

            Time.timeScale = 0f;
        }
    }

    void UpdateLives()
    {
        for (int i = 0; i < lifeIcons.Length; i++)
        {
            lifeIcons[i].enabled = i < currentLives;
        }
    }
}