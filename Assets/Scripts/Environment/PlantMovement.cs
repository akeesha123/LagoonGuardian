using UnityEngine;

public class PlantMovement : MonoBehaviour
{
    public float speed = 1f;
    public float angle = 2f;

    private Quaternion startRotation;

    void Start()
    {
        startRotation = transform.localRotation;
    }

    void Update()
    {
        float movement = Mathf.Sin(Time.time * speed) * angle;

        transform.localRotation =
            startRotation * Quaternion.Euler(0, 0, movement);
    }
}