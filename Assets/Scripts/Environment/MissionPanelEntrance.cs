using UnityEngine;
using System.Collections;

public class MissionPanelEntrance : MonoBehaviour
{
    public float delay = 0f;
    public float slideDuration = 1.5f;
    public float slideDistance = 1600f;

    private RectTransform panel;
    private Vector2 finalPosition;

    void Start()
    {
        panel = GetComponent<RectTransform>();
        finalPosition = panel.anchoredPosition;

        panel.anchoredPosition =
            finalPosition + Vector2.right * slideDistance;

        StartCoroutine(ShowPanel());
    }

    IEnumerator ShowPanel()
    {
        yield return new WaitForSeconds(delay);

        float time = 0f;

        while (time < slideDuration)
        {
            time += Time.deltaTime;

            float progress = Mathf.Clamp01(time / slideDuration);

            panel.anchoredPosition = Vector2.Lerp(
                finalPosition + Vector2.right * slideDistance,
                finalPosition,
                Mathf.SmoothStep(0f, 1f, progress)
            );

            yield return null;
        }

        panel.anchoredPosition = finalPosition;
    }
}