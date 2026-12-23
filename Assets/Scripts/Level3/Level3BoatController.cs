using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Boat3 ("Mangrove Ranger") movement for Level 3 and Level 4.
/// Momentum based: the boat speeds up and glides to a stop, so it feels like a real boat.
/// Oil patches lower the speed, water currents push the boat sideways.
/// The root object moves; the visual model is a child, so the model can be rotated freely.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class Level3BoatController : MonoBehaviour
{
    [Header("Speed")]
    public float maxSpeed = 14f;
    public float acceleration = 10f;
    [Tooltip("How fast the boat glides to a stop when no key is pressed")]
    public float waterDrag = 3.5f;
    [Range(0.2f, 1f)] public float reverseSpeedFactor = 0.45f;

    [Header("Steering")]
    public float turnSpeed = 78f;
    [Tooltip("Turning power when the boat is not moving (0-1)")]
    [Range(0f, 1f)] public float turnAtRestFactor = 0.55f;

    [Header("Feel (optional)")]
    [Tooltip("The boat model child. It leans in turns and bobs on the water.")]
    public Transform visualModel;
    public float leanAngle = 3.5f;
    public float bobHeight = 0.05f;
    public float bobSpeed = 1.6f;

    public bool ControlsEnabled { get; set; } = true;
    public float CurrentSpeed => speed;
    public float SpeedFactor => maxSpeed > 0f ? Mathf.Abs(speed) / maxSpeed : 0f;
    public bool IsSlowed => slowZones > 0;

    [Header("Oil Slow-Down")]
    [Range(0.1f, 1f)] public float oilSpeedMultiplier = 0.45f;

    private Rigidbody rb;
    private float speed;
    private float turnInput;
    private float moveInput;
    private int slowZones;
    private Vector3 pushThisStep;
    private Vector3 smoothedPush;
    private Vector3 visualBasePos;
    private Quaternion visualBaseRot;
    private float lean;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.isKinematic = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.constraints = RigidbodyConstraints.FreezePositionY |
                         RigidbodyConstraints.FreezeRotationX |
                         RigidbodyConstraints.FreezeRotationZ;

        if (visualModel != null)
        {
            visualBasePos = visualModel.localPosition;
            visualBaseRot = visualModel.localRotation;
        }
    }

    private void Update()
    {
        moveInput = 0f;
        turnInput = 0f;

        Keyboard kb = Keyboard.current;
        if (kb == null || !ControlsEnabled) return;

        if (kb.wKey.isPressed || kb.upArrowKey.isPressed) moveInput += 1f;
        if (kb.sKey.isPressed || kb.downArrowKey.isPressed) moveInput -= 1f;
        if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) turnInput += 1f;
        if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) turnInput -= 1f;
    }

    private void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        float multiplier = IsSlowed ? oilSpeedMultiplier : 1f;
        float top = maxSpeed * multiplier;

        // --- throttle with momentum ---
        float target = moveInput > 0f ? top : (moveInput < 0f ? -top * reverseSpeedFactor : 0f);
        float rate = Mathf.Approximately(moveInput, 0f) ? waterDrag : acceleration;
        speed = Mathf.MoveTowards(speed, target, rate * dt);

        // --- steering, a little weaker when nearly stopped ---
        float steerPower = Mathf.Lerp(turnAtRestFactor, 1f, SpeedFactor);
        float direction = speed < -0.1f ? -1f : 1f; // natural reverse steering
        if (Mathf.Abs(turnInput) > 0.01f)
        {
            Quaternion turn = Quaternion.Euler(0f, turnInput * direction * turnSpeed * steerPower * dt, 0f);
            rb.MoveRotation(rb.rotation * turn);
        }

        // --- currents (smoothed so the push feels like water, not a wall) ---
        smoothedPush = Vector3.Lerp(smoothedPush, pushThisStep, 3f * dt);
        pushThisStep = Vector3.zero;

        Vector3 forward = transform.forward;
        forward.y = 0f;
        forward.Normalize();

        Vector3 velocity = forward * speed + smoothedPush;
        velocity.y = 0f;
        rb.linearVelocity = velocity;
        rb.angularVelocity = Vector3.zero;
    }

    private void LateUpdate()
    {
        if (visualModel == null) return;

        lean = Mathf.Lerp(lean, -turnInput * leanAngle * SpeedFactor, 4f * Time.deltaTime);
        float bob = Mathf.Sin(Time.time * bobSpeed) * bobHeight;
        float pitch = Mathf.Sin(Time.time * bobSpeed * 0.7f) * 0.8f;

        visualModel.localPosition = visualBasePos + new Vector3(0f, bob, 0f);
        visualModel.localRotation = Quaternion.Euler(pitch, 0f, lean) * visualBaseRot;
    }

    // ---------- API used by Level 3 / Level 4 objects ----------

    /// <summary>Called every physics step by a water current while the boat is inside it.</summary>
    public void AddExternalPush(Vector3 push)
    {
        pushThisStep += push;
    }

    public void EnterSlowZone() { slowZones++; }
    public void ExitSlowZone() { slowZones = Mathf.Max(0, slowZones - 1); }

    /// <summary>Bounce back after hitting a rock.</summary>
    public void Knockback(Vector3 awayDirection, float strength = 6f)
    {
        speed = -Mathf.Sign(speed) * Mathf.Min(Mathf.Abs(speed) * 0.35f, 3f);
        awayDirection.y = 0f;
        smoothedPush += awayDirection.normalized * strength;
    }

    public void StopImmediately()
    {
        speed = 0f;
        smoothedPush = Vector3.zero;
        if (rb != null) rb.linearVelocity = Vector3.zero;
    }
}
