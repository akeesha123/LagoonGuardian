using UnityEngine;
using TMPro;

public class GarbageCollectionManager : MonoBehaviour
{
    public static GarbageCollectionManager Instance { get; private set; }

    [Header("Collection Settings")]
    public int totalGarbage = 10;
    public int collectedGarbage = 0;
    public int marksPerRubbish = 5;

    // Compatibility properties for WaterCleaningEffect.cs
    public int Collected => collectedGarbage;
    public int total => totalGarbage;

    [Header("UI")]
    public TMP_Text garbageCounterText;

    [Header("Optional: Handover Integration")]
    public HandoverManager handoverManager;

    public bool AllCollected => collectedGarbage >= totalGarbage;

    // Added for GarbageItem.cs
    public bool CanCollect => !AllCollected;


    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void Start()
    {
        UpdateCounterUI();
    }

    // 1-argument version
    public void CollectGarbage(GameObject garbageObject = null)
    {
        CollectGarbageInternal(garbageObject, "");
    }

    // 2-argument overload for GarbageItem.cs (GameObject + string name/category)
    public void CollectGarbage(GameObject garbageObject, string itemName)
    {
        CollectGarbageInternal(garbageObject, itemName);
    }

    // 2-argument overload just in case GarbageItem passes (string, GameObject)
    public void CollectGarbage(string itemName, GameObject garbageObject)
    {
        CollectGarbageInternal(garbageObject, itemName);
    }

    private void CollectGarbageInternal(GameObject garbageObject, string itemName)
    {
        if (AllCollected)
            return;

        collectedGarbage++;

        if (garbageObject != null)
            garbageObject.SetActive(false);

        UpdateCounterUI();

        if (!string.IsNullOrEmpty(itemName))
            Debug.Log("Collected: " + itemName);

        if (ScoreManager.Instance != null)
        {
            ScoreManager.Instance.AddCollectMarks(marksPerRubbish);
        }

        if (AllCollected)
        {
            Debug.Log("All rubbish collected! Head to the recycling worker.");
        }
    }

    public void UpdateCounterUI()
    {
        if (garbageCounterText != null)
        {
            garbageCounterText.text = $"RUBBISH: {collectedGarbage}/{totalGarbage}";
        }
    }
}
