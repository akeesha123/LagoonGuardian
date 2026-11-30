using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class BoatController : MonoBehaviour
{
    public float moveSpeed = 5f;
    public float turnSpeed = 60f;

    private Rigidbody rb;
    private float moveInput;
    private float turnInput;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();

        rb.useGravity = false;
        rb.isKinematic = false;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        rb.constraints =
            RigidbodyConstraints.FreezePositionY |
            RigidbodyConstraints.FreezeRotationX |
            RigidbodyConstraints.FreezeRotationZ;

        rb.interpolation = RigidbodyInterpolation.Interpolate;
    }

    void Update()
    {
        moveInput = 0f;
        turnInput = 0f;

        if (Keyboard.current == null) return;

        if (Keyboard.current.wKey.isPressed)
            moveInput = 1f;

        if (Keyboard.current.sKey.isPressed)
            moveInput = -1f;

        if (Keyboard.current.aKey.isPressed)
            turnInput = -1f;

        if (Keyboard.current.dKey.isPressed)
            turnInput = 1f;
    }

    void FixedUpdate()
    {
        if (moveInput == 0f)
        {
            rb.linearVelocity = Vector3.zero;
        }

        if (turnInput == 0f)
        {
            rb.angularVelocity = Vector3.zero;
        }

        Vector3 movement =
            transform.forward * moveInput * moveSpeed * Time.fixedDeltaTime;

        rb.MovePosition(rb.position + movement);

        Quaternion turn =
            Quaternion.Euler(0f, turnInput * turnSpeed * Time.fixedDeltaTime, 0f);

        rb.MoveRotation(rb.rotation * turn);
    }
}