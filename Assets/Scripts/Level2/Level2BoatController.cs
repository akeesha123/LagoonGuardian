using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class Level2BoatController : MonoBehaviour
{
    [Header("First-Person Boat Controls")]
    public float moveSpeed = 14f;
    public float turnSpeed = 80f;

    [Tooltip("Boat model eka X:-90 rotate wela thiyena nisa forward axis eka ganna")]
    public bool useUpAsForward = true;

    [Tooltip("W ebuwama passata yanawa nam tick karanna")]
    public bool invertForward = true;

    private Rigidbody rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.constraints = RigidbodyConstraints.FreezePositionY |
                         RigidbodyConstraints.FreezeRotationX |
                         RigidbodyConstraints.FreezeRotationZ;
    }

    private void FixedUpdate()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        float moveInput = 0f;
        if (kb.wKey.isPressed || kb.upArrowKey.isPressed) moveInput += 1f;
        if (kb.sKey.isPressed || kb.downArrowKey.isPressed) moveInput -= 1f;

        float turnInput = 0f;
        if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) turnInput += 1f;
        if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) turnInput -= 1f;

        rb.angularVelocity = Vector3.zero;
        rb.linearVelocity = Vector3.zero;

        if (Mathf.Abs(turnInput) > 0.01f)
        {
            Quaternion turnOffset = Quaternion.Euler(0f, turnInput * turnSpeed * Time.fixedDeltaTime, 0f);
            rb.MoveRotation(turnOffset * rb.rotation);
        }

        Vector3 forwardDir = useUpAsForward ? transform.up : transform.forward;
        forwardDir.y = 0f;
        forwardDir.Normalize();

        if (invertForward)
        {
            forwardDir = -forwardDir;
        }

        Vector3 nextPos = rb.position + forwardDir * (moveInput * moveSpeed * Time.fixedDeltaTime);
        rb.MovePosition(nextPos);
    }
}