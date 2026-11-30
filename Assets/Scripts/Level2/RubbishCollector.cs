using UnityEngine;

public class RubbishCollector : MonoBehaviour
{
    [Header("Rubbish Settings")]
    public string rubbishTag = "Rubbish";

    [Header("Sound Effect")]
    [Tooltip("Rubbish collect karama play wenna one sound eka")]
    public AudioClip collectSound;

    [Range(0f, 1f)]
    public float soundVolume = 1f;

    [Tooltip("Sound eka clear-ma ahenna camera position eken play karanna")]
    public bool playAtCamera = true;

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
        PlayCollectSound(rubbishObj.transform.position);

        if (level2Manager != null)
        {
            level2Manager.AddRubbish();
        }

        Destroy(rubbishObj);
    }

    private void PlayCollectSound(Vector3 fallbackPos)
    {
        if (collectSound == null) return;

        Vector3 soundPos = fallbackPos;
        if (playAtCamera && Camera.main != null)
        {
            soundPos = Camera.main.transform.position;
        }

        AudioSource.PlayClipAtPoint(collectSound, soundPos, soundVolume);
    }
}