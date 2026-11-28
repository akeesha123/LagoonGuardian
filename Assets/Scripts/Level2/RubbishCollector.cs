using UnityEngine;

public class RubbishCollector : MonoBehaviour
{
    public string rubbishTag = "Rubbish";
    private Level2ObstaclePenalty level2Manager;

    private void Awake()
    {
        level2Manager = GetComponent<Level2ObstaclePenalty>();
        if (level2Manager == null)
        {
            level2Manager = FindAnyObjectByType<Level2ObstaclePenalty>();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(rubbishTag))
        {
            Collect(other.gameObject);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag(rubbishTag))
        {
            Collect(collision.gameObject);
        }
    }

    private void Collect(GameObject rubbishObj)
    {
        if (level2Manager != null)
        {
            level2Manager.AddRubbish();
        }

        Destroy(rubbishObj);
    }
}