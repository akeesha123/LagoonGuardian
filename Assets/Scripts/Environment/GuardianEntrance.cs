using UnityEngine;
using System.Collections;

public class GuardianEntrance : MonoBehaviour
{
    public Transform mainCamera;
    public ParticleSystem sparkles;

    public float duration = 2f;
    public float entranceDistance = 3f;
    public float turnDuration = 1f;

    private Vector3 targetPosition;
    private Quaternion frontRotation;

    void Start()
    {
        targetPosition = transform.position;

        // Final direction: face the player
        Vector3 lookDirection = mainCamera.position - transform.position;

        // Keep the character's body upright
        lookDirection.y = 0;

        frontRotation = Quaternion.LookRotation(lookDirection);

        // Initial direction: face towards the mission panel
        Quaternion sideRotation = Quaternion.LookRotation(
            -mainCamera.right,
            Vector3.up
        );

        transform.rotation = sideRotation;

        Vector3 startPosition =
            targetPosition + mainCamera.right * entranceDistance;

        transform.position = startPosition;

        if (sparkles != null)
            sparkles.Play();

        StartCoroutine(EnterScene(startPosition));
    }

    IEnumerator EnterScene(Vector3 startPosition)
    {
        float time = 0f;

        while (time < duration)
        {
            time += Time.deltaTime;

            float progress = Mathf.Clamp01(time / duration);

            transform.position = Vector3.Lerp(
                startPosition,
                targetPosition,
                Mathf.SmoothStep(0f, 1f, progress)
            );

            yield return null;
        }

        transform.position = targetPosition;

        // Turn towards the player
        float turnTime = 0f;
        Quaternion sideRotation = transform.rotation;

        while (turnTime < turnDuration)
        {
            turnTime += Time.deltaTime;

            float progress = Mathf.Clamp01(turnTime / turnDuration);

            transform.rotation = Quaternion.Slerp(
                sideRotation,
                frontRotation,
                progress
            );

            yield return null;
        }

        transform.rotation = frontRotation;
    }
}