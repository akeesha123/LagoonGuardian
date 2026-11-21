using UnityEngine;

public class WaterMovement : MonoBehaviour
{
    public float waveSpeed = 0.15f;
    public float waveAmount = 0.03f;

    private Vector3 startPosition;

    void Start()
    {
        startPosition = transform.position;
    }

    void Update()
    {
        float wave = Mathf.Sin(Time.time * waveSpeed) * waveAmount;

        transform.position = new Vector3(
            startPosition.x,
            startPosition.y + wave,
            startPosition.z
        );
    }
}