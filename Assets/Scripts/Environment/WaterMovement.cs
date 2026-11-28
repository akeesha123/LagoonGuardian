using UnityEngine;

public class WaterMovement : MonoBehaviour
{
    public float waveSpeed = 0.5f;
    public float waveHeight = 0.08f;

    private Vector3 startPosition;

    void Start()
    {
        startPosition = transform.position;
    }

    void Update()
    {
        float wave = Mathf.Sin(Time.time * waveSpeed) * waveHeight;

        transform.position = startPosition + new Vector3(0, wave, 0);
    }
}