using UnityEngine;
using TMPro;
using System.Collections;

public class GarbageCollectionManager : MonoBehaviour
{
    public TMP_Text garbageCounter;
    public TMP_Text collectionMessage;

    private int collected = 0;
    private int total = 10;

    void Start()
    {
        UpdateCounter();

        if (collectionMessage != null)
            collectionMessage.gameObject.SetActive(false);
    }

    public void CollectGarbage(string itemName)
    {
        collected++;
        UpdateCounter();

        if (collectionMessage != null)
        {
            StopAllCoroutines();
            StartCoroutine(ShowMessage(itemName + " Collected!"));
        }
    }

    void UpdateCounter()
    {
        garbageCounter.text = "GARBAGE: " + collected + " / " + total;
    }

    IEnumerator ShowMessage(string message)
    {
        collectionMessage.gameObject.SetActive(true);
        collectionMessage.text = message;

        yield return new WaitForSeconds(2f);

        collectionMessage.gameObject.SetActive(false);
    }
}