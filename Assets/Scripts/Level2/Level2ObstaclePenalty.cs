using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

public class Level2ObstaclePenalty : MonoBehaviour
{
    [Header("Level 2 Settings")]
    public int marks = 100;
    public int obstaclePenalty = 5;
    public int targetRubbishCount = 20;
    public float timeLimitSeconds = 180f;

    [Header("UI Reference")]
    public Text statusText;

    private int collectedRubbish = 0;
    private float remainingTime;
    private bool isGameEnded = false;

    private void Start()
    {
        remainingTime = timeLimitSeconds;
        UpdateStatusUI();
    }

    private void Update()
    {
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
        if (isGameEnded) return;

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
        if (isGameEnded) return;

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
        if (isGameEnded) return;

        collectedRubbish++;
        marks += 5;
        UpdateStatusUI();
    }

    private void CheckRecyclingStation()
    {
        if (collectedRubbish >= targetRubbishCount)
        {
            EndGame($"LEVEL 2 COMPLETE! Final Marks: {marks} | Press 'R' to Play Again.");
        }
        else if (statusText != null)
        {
            int left = targetRubbishCount - collectedRubbish;
            statusText.text = $"Collect {left} more rubbish before returning! (Marks: {marks})";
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
        if (isGameEnded || statusText == null) return;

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