using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A river current. The boat is pushed along the zone's forward (blue) axis,
/// rubbish inside the zone drifts downstream, and white foam streaks show the flow.
/// Needs a BoxCollider (set as trigger) on the same object.
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class WaterCurrentZone : MonoBehaviour
{
    [Tooltip("Push on the boat (units per second)")]
    public float boatPush = 4.5f;
    [Tooltip("How fast floating rubbish drifts inside the current")]
    public float rubbishDriftSpeed = 1.6f;
    public string rubbishTag = "Rubbish";

    [Header("Foam streaks")]
    public int foamStreaks = 26;
    public float foamSpeed = 3.2f;
    public Color foamColor = new Color(0.85f, 0.95f, 1f, 1f);

    private BoxCollider box;
    private readonly List<Transform> drifting = new List<Transform>();
    private readonly List<Transform> foam = new List<Transform>();

    private void Awake()
    {
        box = GetComponent<BoxCollider>();
        box.isTrigger = true;
    }

    private void Start()
    {
        foreach (GameObject r in GameObject.FindGameObjectsWithTag(rubbishTag))
        {
            if (Contains(r.transform.position)) drifting.Add(r.transform);
        }
        BuildFoam();
    }

    private void BuildFoam()
    {
        Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
        Material mat = unlit != null ? new Material(unlit) : LagoonUI.MakeMaterial(foamColor, 0.9f);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", foamColor);
        mat.color = foamColor;

        Vector3 size = box.size;
        for (int i = 0; i < foamStreaks; i++)
        {
            Vector3 local = new Vector3(Random.Range(-0.5f, 0.5f) * size.x, 0.06f, Random.Range(-0.5f, 0.5f) * size.z);
            float len = Random.Range(1.2f, 3.2f);
            GameObject s = LagoonUI.Primitive(PrimitiveType.Cube, transform, box.center + local,
                                              new Vector3(0.12f / transform.lossyScale.x, 0.02f, len / transform.lossyScale.z),
                                              mat, null, "Foam");
            foam.Add(s.transform);
        }
    }

    private bool Contains(Vector3 worldPos)
    {
        Vector3 p = transform.InverseTransformPoint(worldPos) - box.center;
        Vector3 h = box.size * 0.5f;
        return Mathf.Abs(p.x) <= h.x && Mathf.Abs(p.z) <= h.z;
    }

    private void FixedUpdate()
    {
        Vector3 dir = transform.forward;
        dir.y = 0f;
        dir.Normalize();
        float halfLen = box.size.z * 0.5f;

        for (int i = drifting.Count - 1; i >= 0; i--)
        {
            Transform r = drifting[i];
            if (r == null) { drifting.RemoveAt(i); continue; }
            if (!r.gameObject.activeInHierarchy) continue;

            r.position += dir * rubbishDriftSpeed * Time.fixedDeltaTime;

            // wrap back upstream so the current keeps carrying it around
            Vector3 local = transform.InverseTransformPoint(r.position) - box.center;
            if (local.z > halfLen)
            {
                local.z = -halfLen;
                r.position = transform.TransformPoint(local + box.center);
            }
        }
    }

    private void Update()
    {
        float halfLen = box.size.z * 0.5f;
        float step = foamSpeed * Time.deltaTime / Mathf.Max(0.001f, transform.lossyScale.z);
        foreach (Transform f in foam)
        {
            Vector3 p = f.localPosition;
            p.z += step;
            if (p.z > box.center.z + halfLen) p.z = box.center.z - halfLen;
            f.localPosition = p;
        }
    }

    private void OnTriggerStay(Collider other)
    {
        Level3BoatController boat = other.GetComponentInParent<Level3BoatController>();
        if (boat == null) return;
        Vector3 dir = transform.forward;
        dir.y = 0f;
        boat.AddExternalPush(dir.normalized * boatPush);
    }

    /// <summary>Lets a dropped item join the current again.</summary>
    public void TryAdopt(Transform rubbish)
    {
        if (rubbish != null && Contains(rubbish.position) && !drifting.Contains(rubbish)) drifting.Add(rubbish);
    }

    private void OnDrawGizmos()
    {
        BoxCollider b = GetComponent<BoxCollider>();
        if (b == null) return;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(0.4f, 0.8f, 1f, 0.25f);
        Gizmos.DrawCube(b.center, new Vector3(b.size.x, 0.2f, b.size.z));
        Gizmos.color = new Color(0.4f, 0.8f, 1f, 1f);
        Gizmos.DrawLine(b.center - Vector3.forward * b.size.z * 0.4f, b.center + Vector3.forward * b.size.z * 0.4f);
    }
}
