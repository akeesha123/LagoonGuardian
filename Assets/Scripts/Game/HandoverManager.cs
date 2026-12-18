using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using System.Collections;

public class HandoverManager : MonoBehaviour
{
    public GarbageCollectionManager collectionManager;

    [Header("Worker")]
    public Transform worker;
    public Transform workerHandoverPoint;
    public Transform bagHandTarget;

    [Header("Boat")]
    public Transform boat;
    public Transform garbageBag;

    [Header("UI")]
    public TMP_Text handoverPrompt;
    public TMP_Text handoverMessage;
    public GameObject sortingPanel;

    [Header("Settings")]
    public float interactionDistance = 5f;
    public float workerMoveSpeed = 2f;

    private bool workerMoving;
    private bool handoverCompleted;
    private bool transferring;

    public static bool IsNearWorker { get; private set; }

    void Start()
    {
        handoverPrompt.gameObject.SetActive(false);
        handoverMessage.gameObject.SetActive(false);
        if (sortingPanel != null)
        {
            sortingPanel.SetActive(false);
        }

    }

    void Update()
    {
        if (collectionManager == null)
            return;

        // Move worker after all rubbish is collected
        if (collectionManager.AllCollected && !workerMoving &&
            !handoverCompleted)
        {
            workerMoving = true;
        }

        if (workerMoving)
        {
            MoveWorker();
        }

        if (handoverCompleted || transferring)
            return;

        float distance = Vector3.Distance(
            boat.position,
            worker.position
        );

        IsNearWorker = distance <= interactionDistance;

        handoverPrompt.gameObject.SetActive(IsNearWorker);

        if (!IsNearWorker)
            return;

        if (!collectionManager.AllCollected)
        {
            handoverPrompt.text =
                "COLLECT ALL 10 ITEMS FIRST!";
            return;
        }

        handoverPrompt.text =
            "PRESS E TO HAND OVER GARBAGE";

        if (Keyboard.current != null &&
            Keyboard.current.eKey.wasPressedThisFrame)
        {
            StartCoroutine(TransferBag());
        }
    }

    void MoveWorker()
    {
        worker.position = Vector3.MoveTowards(
            worker.position,
            workerHandoverPoint.position,
            workerMoveSpeed * Time.deltaTime
        );

        Vector3 direction =
            workerHandoverPoint.position - worker.position;

        if (direction.sqrMagnitude > 0.001f)
        {
            worker.rotation = Quaternion.RotateTowards(
                worker.rotation,
                Quaternion.LookRotation(direction),
                180f * Time.deltaTime
            );
        }

        if (Vector3.Distance(
            worker.position,
            workerHandoverPoint.position) < 0.05f)
        {
            worker.position = workerHandoverPoint.position;
            workerMoving = false;
        }
    }

    IEnumerator TransferBag()
    {
        transferring = true;
        handoverPrompt.gameObject.SetActive(false);

        if (garbageBag == null || bagHandTarget == null)
        {
            Debug.LogError("Garbage bag or hand target is missing!");
            transferring = false;
            yield break;
        }

        Vector3 startPosition = garbageBag.position;
        Quaternion startRotation = garbageBag.rotation;
        Vector3 startScale = garbageBag.lossyScale;

        float duration = 1.5f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            garbageBag.position = Vector3.Lerp(
                startPosition,
                bagHandTarget.position,
                t
            );

            garbageBag.rotation = Quaternion.Slerp(
                startRotation,
                bagHandTarget.rotation,
                t
            );

            yield return null;
        }

        garbageBag.SetParent(bagHandTarget, true);
        garbageBag.localPosition = Vector3.zero;
        garbageBag.localRotation = Quaternion.identity;

        handoverCompleted = true;
        transferring = false;
        IsNearWorker = false;

        handoverMessage.text =
            "GARBAGE HANDED OVER SUCCESSFULLY!";

        handoverMessage.gameObject.SetActive(true);

        yield return new WaitForSeconds(2f);

        handoverMessage.gameObject.SetActive(false);
        if (sortingPanel != null)
        {
            sortingPanel.SetActive(false);
        }

        SortingManager sorting =
            FindFirstObjectByType<SortingManager>();

        if (sorting != null)
        {
            sorting.StartSorting();
        }
    }
}