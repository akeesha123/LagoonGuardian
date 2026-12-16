using UnityEngine;

public enum WasteCategory
{
    Plastic,
    Metal,
    General
}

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
        WasteCategory category = DetectCategory(rubbishObj);
        string itemName = rubbishObj.name;

        PlayCollectSound(rubbishObj.transform.position);

        if (level2Manager != null)
        {
            level2Manager.AddRubbish(category, itemName);
        }

        Destroy(rubbishObj);
    }

    private WasteCategory DetectCategory(GameObject obj)
    {
        string lowerName = obj.name.ToLower();
        string lowerTag = obj.tag.ToLower();

        if (lowerName.Contains("plastic") || lowerName.Contains("bottle") || lowerName.Contains("bag") || lowerTag.Contains("plastic"))
        {
            return WasteCategory.Plastic;
        }

        if (lowerName.Contains("metal") || lowerName.Contains("can") || lowerName.Contains("tin") || lowerName.Contains("wire") || lowerTag.Contains("metal"))
        {
            return WasteCategory.Metal;
        }

        return WasteCategory.General;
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