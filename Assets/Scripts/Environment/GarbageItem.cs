using UnityEngine;
using UnityEngine.InputSystem;

public class GarbageItem : MonoBehaviour
{
    public string itemName;
    public float collectDistance = 12f;

    private Transform boat;
    private GarbageCollectionManager manager;
    private bool collected;

    void Start()
    {
        BoatController controller = FindFirstObjectByType<BoatController>();

        if (controller != null)
            boat = controller.transform;

        manager = FindFirstObjectByType<GarbageCollectionManager>();
    }

    void Update()
    {
        if (collected || boat == null || manager == null)
            return;

        if (!manager.CanCollect)
            return;

        float distance = Vector3.Distance(
            boat.position,
            transform.position
        );

        if (distance <= collectDistance)
        {
            if (Keyboard.current != null &&
                Keyboard.current.eKey.wasPressedThisFrame)
            {
                collected = true;

                manager.CollectGarbage(itemName, gameObject);

                Debug.Log("Collected: " + itemName);
            }
        }
    }
}