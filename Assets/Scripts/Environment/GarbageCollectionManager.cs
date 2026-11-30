using UnityEngine;
using TMPro;
using System.Collections;

public class GarbageCollectionManager : MonoBehaviour
{
    public TMP_Text garbageCounter;
    public TMP_Text collectionMessage;
    public Transform bagDropPoint;

    public int total = 10;

    private int collected = 0;

    public bool AllCollected => collected >= total;
    public bool CanCollect => collected < total;
    public int Collected => collected;

    void Start()
    {
        UpdateCounter();

        if (collectionMessage != null)
            collectionMessage.gameObject.SetActive(false);
    }

    public void CollectGarbage(string itemName, GameObject garbage)
    {
        if (!CanCollect || garbage == null)
            return;

        collected++;
        UpdateCounter();

        if (collectionMessage != null)
        {
            StopAllCoroutines();
            StartCoroutine(ShowMessage(itemName + " Collected!"));
        }

        StartCoroutine(MoveGarbageIntoBag(garbage));
    }

    void UpdateCounter()
    {
        garbageCounter.text = "GARBAGE: " + collected + " / " + total;
    }
    IEnumerator MoveGarbageIntoBag(GameObject garbage)
    {
        if (bagDropPoint == null)
        {
            garbage.SetActive(false);
            yield break;
        }

        Vector3 startPosition = garbage.transform.position;
        Vector3 startScale = garbage.transform.localScale;

        Quaternion startRotation = garbage.transform.rotation;

        float duration = 1.2f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = elapsed / duration;

            // Move towards the bag
            garbage.transform.position = Vector3.Lerp(
                startPosition,
                bagDropPoint.position,
                t
            );

            // Rotate while moving
            garbage.transform.rotation =
                startRotation * Quaternion.Euler(0, t * 360f, 0);

            // Shrink gradually
            garbage.transform.localScale = Vector3.Lerp(
                startScale,
                Vector3.zero,
                t
            );

            yield return null;
        }

        garbage.SetActive(false);
    }
    IEnumerator ShowMessage(string message)
    {
        collectionMessage.gameObject.SetActive(true);
        collectionMessage.text = message;

        yield return new WaitForSeconds(2f);

        collectionMessage.gameObject.SetActive(false);
    }
}