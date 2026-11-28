using UnityEngine;
using UnityEngine.UI;

public class Level2ObstaclePenalty : MonoBehaviour
{
    [Header("Level 2 Settings")]
    public int marks = 100;
    public int obstaclePenalty = 5;
    public int targetRubbishCount = 20;
    public float timeLimitSeconds = 180f;

    [Header("UI Reference (Optional)")]
    public Text statusText;

    private int collectedRubbish = 0;
    private float remainingTime;

    private void Start()
    {
        remainingTime = timeLimitSeconds;
        UpdateStatusUI();
    }

    private void Update()
    {
        if (remainingTime > 0f)
        {
            remainingTime -= Time.deltaTime;
            if (remainingTime < 0f)
            {
                remainingTime = 0f;
            }
        }

        UpdateStatusUI();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Obstacle"))
        {
            marks -= obstaclePenalty;
            Debug.Log("Hit an Obstacle! Marks: " + marks);
            UpdateStatusUI();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Obstacle"))
        {
            marks -= obstaclePenalty;
            Debug.Log("Hit an Obstacle! Marks: " + marks);
            UpdateStatusUI();
        }
    }

    public void AddRubbish()
    {
        collectedRubbish++;
        marks += 5;
        Debug.Log("Rubbish collected: " + collectedRubbish + "/" + targetRubbishCount + " | Marks: " + marks);
        UpdateStatusUI();
    }

    private void UpdateStatusUI()
    {
        if (statusText != null)
        {
            int secondsLeft = Mathf.CeilToInt(remainingTime);
            statusText.text = "Marks: " + marks + " | Rubbish: " + collectedRubbish + "/" + targetRubbishCount + " | Time: " + secondsLeft + "s";
        }
    }
}