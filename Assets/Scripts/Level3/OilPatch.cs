using UnityEngine;

/// <summary>
/// A shiny black oil slick on the water. Inside it the boat is slowed down.
/// As the lagoon gets cleaner (Level3Manager.LagoonHealth) the slick shrinks away.
/// The visual is built at runtime, so only this component + a trigger is needed in the scene.
/// </summary>
[RequireComponent(typeof(SphereCollider))]
public class OilPatch : MonoBehaviour
{
    public float radius = 9f;
    [Tooltip("Size left when the lagoon is fully clean (0-1)")]
    [Range(0f, 1f)] public float cleanScale = 0.25f;
    public float spinSpeed = 4f;

    private Transform visual;
    private Material oilMat;
    private Level3Manager manager;
    private float currentScale = 1f;
    private bool warned;

    private void Awake()
    {
        SphereCollider sc = GetComponent<SphereCollider>();
        sc.isTrigger = true;
        sc.radius = radius;
        manager = FindAnyObjectByType<Level3Manager>();
        BuildVisual();
    }

    private void BuildVisual()
    {
        visual = new GameObject("OilVisual").transform;
        visual.SetParent(transform, false);
        visual.localPosition = new Vector3(0f, 0.04f, 0f);

        oilMat = LagoonUI.MakeMaterial(new Color(0.02f, 0.02f, 0.035f, 1f), 0.45f, 0.05f);
        Material sheen = LagoonUI.MakeMaterial(new Color(0.16f, 0.10f, 0.26f, 1f), 0.55f, 0.2f);

        // a main blob plus a few lobes, so it does not look like a perfect circle
        LagoonUI.Primitive(PrimitiveType.Cylinder, visual, Vector3.zero, new Vector3(radius * 1.6f, 0.01f, radius * 1.35f), oilMat);
        for (int i = 0; i < 5; i++)
        {
            float a = i * 72f * Mathf.Deg2Rad + 0.4f;
            Vector3 p = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius * 0.55f;
            float s = radius * Random.Range(0.55f, 0.9f);
            LagoonUI.Primitive(PrimitiveType.Cylinder, visual, p + Vector3.up * 0.002f, new Vector3(s, 0.01f, s * 0.8f), oilMat);
        }
        // purple rainbow sheen spots
        for (int i = 0; i < 3; i++)
        {
            Vector3 p = new Vector3(Random.Range(-0.4f, 0.4f), 0.012f, Random.Range(-0.4f, 0.4f)) * radius;
            float s = radius * Random.Range(0.25f, 0.45f);
            LagoonUI.Primitive(PrimitiveType.Cylinder, visual, p, new Vector3(s, 0.005f, s * 0.6f), sheen, new Vector3(0f, Random.Range(0f, 180f), 0f));
        }
    }

    private void Update()
    {
        visual.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.Self);

        float health = manager != null ? manager.LagoonHealth : 0f;
        float target = Mathf.Lerp(1f, cleanScale, health);
        currentScale = Mathf.MoveTowards(currentScale, target, 0.25f * Time.deltaTime);
        transform.localScale = new Vector3(currentScale, 1f, currentScale);

        // gentle shimmer
        float k = 0.03f + Mathf.Sin(Time.time * 1.3f + transform.position.x) * 0.015f;
        Color c = new Color(k, k * 0.9f, k * 1.4f, 1f);
        if (oilMat.HasProperty("_BaseColor")) oilMat.SetColor("_BaseColor", c);
    }

    private void OnTriggerEnter(Collider other)
    {
        Level3BoatController boat = other.GetComponentInParent<Level3BoatController>();
        if (boat == null) return;
        boat.EnterSlowZone();
        if (!warned && manager != null)
        {
            warned = true;
            manager.ShowBanner("Oil slick! Your boat slows down. Clean the lagoon to shrink the oil.", LagoonUI.Coral);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        Level3BoatController boat = other.GetComponentInParent<Level3BoatController>();
        if (boat != null) boat.ExitSlowZone();
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.1f, 0.05f, 0.2f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, radius * transform.lossyScale.x);
    }
}
