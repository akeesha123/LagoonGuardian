using UnityEngine;

public class WaterCleaningEffect : MonoBehaviour
{
    public GarbageCollectionManager collectionManager;
    public Renderer waterRenderer;

    public Color muddyColor = new Color32(65, 65, 45, 255);
    public Color cleanColor = new Color32(45, 185, 195, 255);

    public float changeSpeed = 0.5f;

    private Material waterMaterial;

    void Start()
    {
        if (waterRenderer == null)
            waterRenderer = GetComponent<Renderer>();

        waterMaterial = waterRenderer.material;
        waterMaterial.color = muddyColor;
    }

    void Update()
    {
        if (collectionManager == null || waterMaterial == null)
            return;

        float progress = (float)collectionManager.Collected /
                         collectionManager.total;

        progress = Mathf.Clamp01(progress);

        Color targetColor = Color.Lerp(
            muddyColor,
            cleanColor,
            progress
        );

        waterMaterial.color = Color.Lerp(
            waterMaterial.color,
            targetColor,
            Time.deltaTime * changeSpeed
        );
    }
}