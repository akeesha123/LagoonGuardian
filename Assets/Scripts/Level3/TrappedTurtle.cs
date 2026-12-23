using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A sea turtle caught in an old fishing net. Sail close to it to cut the net:
/// the net falls away, the turtle spins happily, swims off and dives. +bonus marks.
///
/// The turtle is an original design built from code-generated meshes (no external model):
/// a domed shell with hexagonal scute plates, tapered paddling flippers, a spotted head
/// with blinking eyes that turns to look at the player's boat, and a rope net that wraps
/// the curve of the shell.
/// </summary>
[RequireComponent(typeof(SphereCollider))]
public class TrappedTurtle : MonoBehaviour
{
    public float rescueRadius = 5.5f;
    public int rescueBonus = 10;
    public float turtleSize = 1.4f;
    public AudioClip rescueSound;
    [Tooltip("Floating orange marker that helps the player find the turtle")]
    public bool showMarker = true;

    public bool IsRescued { get; private set; }

    private Transform body;
    private Transform head;
    private Transform net;
    private Transform marker;
    private readonly List<Transform> eyes = new List<Transform>();
    private Flipper[] flippers;
    private Level3Manager manager;
    private float seed;
    private float headYaw;
    private float nextBlink;

    // shell shape (local units, already multiplied by turtleSize)
    private float rx, rz, h;

    private class Flipper
    {
        public Transform pivot;
        public float side;     // +1 right, -1 left
        public float baseYaw;  // how far the flipper points backwards
        public bool front;
    }

    // ---------- shared assets (made once, used by every turtle) ----------
    private static Mesh sphere, cylinder, plate, flipperFrontR, flipperFrontL, flipperBackR, flipperBackL, shellMesh, headMesh;
    private static Material shellMat, scuteMat, scuteMat2, rimMat, bellyMat, skinMat, spotMat, beakMat, eyeMat, shineMat, ropeMat, buoyMat;

    private void Awake()
    {
        SphereCollider sc = GetComponent<SphereCollider>();
        sc.isTrigger = true;
        sc.radius = rescueRadius;
        seed = Random.value * 10f;
        nextBlink = Time.time + Random.Range(1f, 3f);
        manager = FindAnyObjectByType<Level3Manager>();
        EnsureAssets();
        Build();
    }

    // =====================================================================
    // Building
    // =====================================================================
    private void Build()
    {
        float s = turtleSize;
        rx = 0.72f * s;
        rz = 0.95f * s;
        h = 0.5f * s;

        body = new GameObject("TurtleBody").transform;
        body.SetParent(transform, false);
        body.localPosition = new Vector3(0f, 0.02f * s, 0f);

        // shell: dark base dome, cream rim, pale belly
        Part("Shell", body, shellMesh, shellMat, Vector3.zero, Vector3.zero, new Vector3(rx, h, rz));
        Part("ShellRim", body, sphere, rimMat, new Vector3(0f, -0.01f * s, 0f), Vector3.zero, new Vector3(rx * 2.08f, 0.09f * s, rz * 2.06f));
        Part("Belly", body, sphere, bellyMat, new Vector3(0f, -0.05f * s, 0f), Vector3.zero, new Vector3(rx * 1.8f, 0.2f * s, rz * 1.84f));

        // scute plates that follow the dome
        for (int i = 0; i < 5; i++)
            Scute(0f, Mathf.Lerp(-0.62f, 0.62f, i / 4f) * rz, 0.38f * rx, 0.27f * rz, i % 2 == 0 ? scuteMat : scuteMat2);
        for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < 4; i++)
                Scute(side * 0.5f * rx, Mathf.Lerp(-0.5f, 0.52f, i / 3f) * rz, 0.42f * rx, 0.28f * rz, i % 2 == 0 ? scuteMat2 : scuteMat);
        for (int i = 0; i < 22; i++)
        {
            float a = (i + 0.5f) / 22f * Mathf.PI * 2f;
            Scute(Mathf.Cos(a) * 0.86f * rx, Mathf.Sin(a) * 0.88f * rz, 0.24f * rx, 0.2f * rz, i % 2 == 0 ? scuteMat : scuteMat2);
        }

        // head on a neck pivot so it can look around
        head = new GameObject("HeadPivot").transform;
        head.SetParent(body, false);
        head.localPosition = new Vector3(0f, 0.04f * s, rz * 0.82f);
        Part("Neck", head, sphere, skinMat, new Vector3(0f, 0f, 0.12f * s), Vector3.zero, new Vector3(0.3f, 0.24f, 0.42f) * s);
        Transform skull = Part("Head", head, headMesh, skinMat, new Vector3(0f, 0.05f * s, 0.38f * s), new Vector3(-6f, 0f, 0f), new Vector3(0.21f, 0.18f, 0.27f) * s);
        Part("Beak", skull, sphere, beakMat, new Vector3(0f, -0.28f, 0.78f), Vector3.zero, new Vector3(0.62f, 0.42f, 0.4f));
        for (int side = -1; side <= 1; side += 2)
        {
            Transform eye = Part("Eye", skull, sphere, eyeMat, new Vector3(side * 0.72f, 0.25f, 0.4f), Vector3.zero, new Vector3(0.36f, 0.4f, 0.36f));
            Part("Shine", eye, sphere, shineMat, new Vector3(side * 0.12f, 0.22f, 0.32f), Vector3.zero, Vector3.one * 0.32f);
            eyes.Add(eye);
        }
        Part("Spot", skull, sphere, spotMat, new Vector3(0f, 0.97f, 0.05f), new Vector3(8f, 0f, 0f), new Vector3(0.5f, 0.16f, 0.42f));
        Part("Spot", skull, sphere, spotMat, new Vector3(0.4f, 0.84f, -0.32f), new Vector3(0f, 0f, -30f), new Vector3(0.3f, 0.12f, 0.28f));
        Part("Spot", skull, sphere, spotMat, new Vector3(-0.4f, 0.84f, -0.32f), new Vector3(0f, 0f, 30f), new Vector3(0.3f, 0.12f, 0.28f));

        // tail
        Part("Tail", body, sphere, skinMat, new Vector3(0f, -0.02f * s, -rz * 0.98f), new Vector3(-8f, 0f, 0f), new Vector3(0.14f, 0.1f, 0.34f) * s);

        // four flippers on shoulder / hip pivots
        flippers = new[]
        {
            MakeFlipper(true, 1f, new Vector3(rx * 0.78f, -0.03f * s, rz * 0.5f), 28f),
            MakeFlipper(true, -1f, new Vector3(-rx * 0.78f, -0.03f * s, rz * 0.5f), 28f),
            MakeFlipper(false, 1f, new Vector3(rx * 0.62f, -0.04f * s, -rz * 0.72f), 52f),
            MakeFlipper(false, -1f, new Vector3(-rx * 0.62f, -0.04f * s, -rz * 0.72f), 52f)
        };

        BuildNet(s);

        // floating "help" marker, visible from far away
        marker = new GameObject("HelpMarker").transform;
        marker.SetParent(transform, false);
        marker.localPosition = new Vector3(0f, 3.6f, 0f);
        Part("Diamond", marker, cube, buoyMat, Vector3.zero, new Vector3(45f, 0f, 45f), new Vector3(0.7f, 0.7f, 0.7f));
        Part("Pole", marker, cylinder, buoyMat, new Vector3(0f, -0.95f, 0f), Vector3.zero, new Vector3(0.06f, 0.6f, 0.06f));
        marker.gameObject.SetActive(showMarker);
    }

    private void Scute(float x, float z, float w, float l, Material mat)
    {
        // point on the dome surface and the dome normal there
        float k = 1f - (x * x) / (rx * rx) - (z * z) / (rz * rz);
        float y = h * Mathf.Sqrt(Mathf.Max(0.02f, k));
        Vector3 n = new Vector3(x / (rx * rx), y / (h * h), z / (rz * rz)).normalized;
        Transform t = Part("Scute", body, plate, mat, new Vector3(x, y, z) + n * 0.012f * turtleSize, Vector3.zero, new Vector3(w, 0.06f * turtleSize, l));
        t.localRotation = Quaternion.FromToRotation(Vector3.up, n);
    }

    private Flipper MakeFlipper(bool front, float side, Vector3 pos, float baseYaw)
    {
        Transform pivot = new GameObject(front ? "FrontFlipper" : "BackFlipper").transform;
        pivot.SetParent(body, false);
        pivot.localPosition = pos;
        float len = (front ? 1.05f : 0.5f) * turtleSize;
        Mesh m = front ? (side > 0 ? flipperFrontR : flipperFrontL) : (side > 0 ? flipperBackR : flipperBackL);
        Transform f = Part("Flipper", pivot, m, skinMat, Vector3.zero, Vector3.zero, Vector3.one * len);
        if (front)
        {
            Part("Spot", f, sphere, spotMat, new Vector3(side * 0.4f, 0.035f, -0.04f), Vector3.zero, new Vector3(0.14f, 0.03f, 0.1f));
            Part("Spot", f, sphere, spotMat, new Vector3(side * 0.62f, 0.028f, -0.12f), Vector3.zero, new Vector3(0.1f, 0.025f, 0.07f));
        }
        Flipper fl = new Flipper { pivot = pivot, side = side, baseYaw = baseYaw, front = front };
        PoseFlipper(fl, 0f, 0f);
        return fl;
    }

    private static void PoseFlipper(Flipper f, float flap, float sweep)
    {
        // +X (right) rotated by +yaw points backwards, so mirror both angles for the left side
        f.pivot.localRotation = Quaternion.Euler(0f, f.side * (f.baseYaw + sweep), f.side * flap);
    }

    private void BuildNet(float s)
    {
        net = new GameObject("FishingNet").transform;
        net.SetParent(body, false);

        List<CombineInstance> ropes = new List<CombineInstance>();
        float lift = 0.03f * s, r = 0.013f * s;
        // ropes running front-to-back and side-to-side over the dome
        for (int i = -2; i <= 2; i++)
        {
            float x = i * 0.3f * rx;
            List<Vector3> line = new List<Vector3>();
            for (int j = 0; j <= 12; j++) line.Add(OnShell(x, Mathf.Lerp(-0.92f, 0.92f, j / 12f) * rz, lift));
            AddRope(ropes, line, r);
        }
        for (int i = -2; i <= 2; i++)
        {
            float z = i * 0.3f * rz;
            List<Vector3> line = new List<Vector3>();
            for (int j = 0; j <= 12; j++) line.Add(OnShell(Mathf.Lerp(-0.95f, 0.95f, j / 12f) * rx, z, lift));
            AddRope(ropes, line, r);
        }
        // a loose strand caught round the right front flipper, and a line trailing to a float
        AddRope(ropes, new List<Vector3> { OnShell(rx * 0.6f, rz * 0.5f, lift), new Vector3(rx * 1.25f, -0.01f * s, rz * 0.32f), new Vector3(rx * 1.6f, -0.02f * s, rz * 0.1f) }, r);
        Vector3 floatPos = new Vector3(-rx * 2.3f, 0.02f * s, -rz * 1.6f);
        AddRope(ropes, new List<Vector3> { OnShell(-rx * 0.6f, -rz * 0.6f, lift), new Vector3(-rx * 1.4f, -0.02f * s, -rz * 1.1f), floatPos }, r);

        Mesh m = new Mesh { name = "NetRopes" };
        m.CombineMeshes(ropes.ToArray(), true, true);
        Part("Ropes", net, m, ropeMat, Vector3.zero, Vector3.zero, Vector3.one);

        Part("Float", net, sphere, buoyMat, floatPos, Vector3.zero, new Vector3(0.36f, 0.26f, 0.36f) * s);
        Part("Float", net, sphere, buoyMat, OnShell(rx * 0.9f, -rz * 0.3f, lift), Vector3.zero, new Vector3(0.2f, 0.15f, 0.2f) * s);
        Part("Float", net, sphere, buoyMat, OnShell(-rx * 0.85f, rz * 0.35f, lift), Vector3.zero, new Vector3(0.2f, 0.15f, 0.2f) * s);
    }

    private Vector3 OnShell(float x, float z, float lift)
    {
        // a little noise so the net looks tangled and saggy instead of a neat cage
        float nx = (Mathf.PerlinNoise(x * 3.1f + seed, z * 2.7f) - 0.5f) * 0.09f * turtleSize;
        float nz = (Mathf.PerlinNoise(z * 3.3f, x * 2.9f + seed) - 0.5f) * 0.09f * turtleSize;
        x += nx; z += nz;
        float k = 1f - (x * x) / (rx * rx) - (z * z) / (rz * rz);
        float y = h * Mathf.Sqrt(Mathf.Max(0f, k));
        return new Vector3(x, y + lift, z);
    }

    private static void AddRope(List<CombineInstance> list, List<Vector3> pts, float radius)
    {
        for (int i = 0; i < pts.Count - 1; i++)
        {
            Vector3 a = pts[i], b = pts[i + 1];
            Vector3 d = b - a;
            if (d.sqrMagnitude < 1e-6f) continue;
            list.Add(new CombineInstance
            {
                mesh = cylinder,
                transform = Matrix4x4.TRS((a + b) * 0.5f, Quaternion.FromToRotation(Vector3.up, d),
                                          new Vector3(radius * 2f, d.magnitude * 0.5f + radius, radius * 2f))
            });
        }
    }

    private static Transform Part(string name, Transform parent, Mesh mesh, Material mat, Vector3 pos, Vector3 euler, Vector3 scale)
    {
        GameObject g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localRotation = Quaternion.Euler(euler);
        g.transform.localScale = scale;
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        g.AddComponent<MeshRenderer>().sharedMaterial = mat;
        return g.transform;
    }

    // =====================================================================
    // Animation
    // =====================================================================
    private void Update()
    {
        if (IsRescued) return;
        float t = Time.time + seed;

        // struggling inside the net: rocking body, quick uneven flipper kicks
        body.localRotation = Quaternion.Euler(Mathf.Sin(t * 4.2f) * 3f, Mathf.Sin(t * 1.7f) * 8f, Mathf.Sin(t * 5.3f) * 4f);
        for (int i = 0; i < flippers.Length; i++)
        {
            Flipper f = flippers[i];
            float kick = Mathf.Sin(t * (f.front ? 8f : 10f) + i * 1.9f);
            PoseFlipper(f, kick * (f.front ? 22f : 14f), Mathf.Sin(t * 3f + i) * 8f);
        }

        // look at the boat when it comes close ("please help!"), otherwise look around
        float targetYaw = Mathf.Sin(t * 0.9f) * 35f;
        if (manager != null)
        {
            Vector3 to = manager.transform.position - head.position;
            if (to.sqrMagnitude < 35f * 35f)
            {
                Vector3 local = body.InverseTransformDirection(to);
                targetYaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -60f, 60f);
            }
        }
        headYaw = Mathf.Lerp(headYaw, targetYaw, 3f * Time.deltaTime);
        head.localRotation = Quaternion.Euler(-8f + Mathf.Sin(t * 2.6f) * 6f, headYaw, 0f);

        Blink();

        marker.localPosition = new Vector3(0f, 3.6f + Mathf.Sin(t * 2f) * 0.3f, 0f);
        marker.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);
    }

    private void Blink()
    {
        float since = Time.time - nextBlink;
        float squash = since >= 0f && since < 0.14f ? 0.12f : 1f;
        if (since >= 0.14f) nextBlink = Time.time + Random.Range(1.8f, 4.2f);
        foreach (Transform e in eyes) e.localScale = new Vector3(0.36f, 0.4f * squash, 0.36f);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (IsRescued) return;
        if (other.GetComponentInParent<Level3BoatController>() == null) return;
        IsRescued = true;
        if (rescueSound != null && Camera.main != null)
            AudioSource.PlayClipAtPoint(rescueSound, Camera.main.transform.position, 1f);
        if (manager != null) manager.OnTurtleRescued(this);
        StartCoroutine(RescueRoutine(other.transform.position));
    }

    private IEnumerator RescueRoutine(Vector3 boatPos)
    {
        marker.gameObject.SetActive(false);
        foreach (Transform e in eyes) e.localScale = new Vector3(0.36f, 0.4f, 0.36f);

        // 1. net lifts off, shrinks away; the turtle does a happy spin and a little hop
        net.SetParent(transform, true);
        Vector3 netStart = net.localPosition;
        float t = 0f;
        while (t < 0.9f)
        {
            t += Time.deltaTime;
            float k = t / 0.9f;
            net.localPosition = netStart + new Vector3(0f, k * 2.8f, 0f);
            net.localRotation = Quaternion.Euler(k * 40f, k * 90f, 0f);
            net.localScale = Vector3.one * (1f - k);
            body.localRotation = Quaternion.Euler(0f, k * 720f, 0f);
            body.localPosition = new Vector3(0f, 0.02f * turtleSize + Mathf.Sin(k * Mathf.PI) * 0.45f, 0f);
            head.localRotation = Quaternion.Euler(-22f * Mathf.Sin(k * Mathf.PI), 0f, 0f);
            foreach (Flipper f in flippers) PoseFlipper(f, Mathf.Sin(k * Mathf.PI) * 40f, 0f);
            yield return null;
        }
        net.gameObject.SetActive(false);

        // 2. swim away from the boat with real strokes, then dive
        Vector3 away = transform.position - boatPos;
        away.y = 0f;
        if (away.sqrMagnitude < 0.01f) away = transform.forward;
        away.Normalize();
        Quaternion startRot = transform.rotation, endRot = Quaternion.LookRotation(away);
        body.localRotation = Quaternion.identity;

        t = 0f;
        while (t < 3.4f)
        {
            t += Time.deltaTime;
            transform.rotation = Quaternion.Slerp(startRot, endRot, Mathf.Clamp01(t / 0.5f));
            float stroke = Mathf.Sin(t * 5.5f);
            foreach (Flipper f in flippers)
            {
                if (f.front) PoseFlipper(f, stroke * 32f, Mathf.Cos(t * 5.5f) * 22f);
                else PoseFlipper(f, Mathf.Sin(t * 5.5f + 1f) * 10f, 6f);
            }
            float dive = t > 1.8f ? (t - 1.8f) * 1.3f : 0f;
            body.localRotation = Quaternion.Euler(Mathf.Min(dive * 14f, 20f), 0f, stroke * 3f);
            head.localRotation = Quaternion.Euler(Mathf.Min(dive * 10f, 15f), Mathf.Sin(t * 2f) * 6f, 0f);
            transform.position += (away * (3.5f + stroke * 1.2f) + Vector3.down * dive) * Time.deltaTime;
            yield return null;
        }
        gameObject.SetActive(false);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.5f, 0.1f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, rescueRadius);
        Gizmos.DrawSphere(transform.position + Vector3.up * 3f, 0.4f);
    }

    // =====================================================================
    // Procedural meshes and materials (shared)
    // =====================================================================
    private static Mesh cube;

    private static void EnsureAssets()
    {
        if (sphere != null) return;

        sphere = BuiltIn(PrimitiveType.Sphere);
        cylinder = BuiltIn(PrimitiveType.Cylinder);
        cube = BuiltIn(PrimitiveType.Cube);

        // unit dome: full-height top, almost flat underside; slightly narrower towards the tail
        shellMesh = Deform("TurtleShell", v =>
        {
            float x = v.x * 2f, y = v.y * 2f, z = v.z * 2f;
            x *= 1f - 0.16f * Mathf.Max(0f, -z);
            return new Vector3(x, y > 0f ? y : y * 0.12f, z);
        }, false);

        // hexagonal plate (scute) of unit width/length
        plate = Deform("TurtleScute", v =>
        {
            float a = Mathf.Atan2(v.z, v.x);
            float seg = Mathf.PI / 3f;
            float rel = Mathf.Repeat(a, seg) - seg * 0.5f;
            float k = Mathf.Cos(seg * 0.5f) / Mathf.Cos(rel);
            float y = v.y > 0f ? v.y : v.y * 0.3f;
            return new Vector3(v.x * k, y, v.z * k);
        }, false);

        // head: rounded at the back, a little pointed and lower at the front
        headMesh = Deform("TurtleHead", v =>
        {
            float z = v.z * 2f;
            float front = Mathf.Max(0f, z);
            return new Vector3(v.x * 2f * (1f - 0.28f * front), v.y * 2f * (1f - 0.2f * front) - 0.12f * front, z * 1.1f);
        }, false);

        flipperFrontR = FlipperMesh("FrontFlipperR", 1f, 0.21f, 0.05f, 0.34f);
        flipperFrontL = FlipperMesh("FrontFlipperL", -1f, 0.21f, 0.05f, 0.34f);
        flipperBackR = FlipperMesh("BackFlipperR", 1f, 0.32f, 0.08f, 0.18f);
        flipperBackL = FlipperMesh("BackFlipperL", -1f, 0.32f, 0.08f, 0.18f);

        shellMat = LagoonUI.MakeMaterial(new Color(0.24f, 0.17f, 0.09f), 0.5f);
        scuteMat = LagoonUI.MakeMaterial(new Color(0.58f, 0.40f, 0.17f), 0.62f);
        scuteMat2 = LagoonUI.MakeMaterial(new Color(0.49f, 0.33f, 0.15f), 0.62f);
        rimMat = LagoonUI.MakeMaterial(new Color(0.80f, 0.70f, 0.42f), 0.45f);
        bellyMat = LagoonUI.MakeMaterial(new Color(0.86f, 0.80f, 0.56f), 0.35f);
        skinMat = LagoonUI.MakeMaterial(new Color(0.42f, 0.58f, 0.44f), 0.42f);
        spotMat = LagoonUI.MakeMaterial(new Color(0.66f, 0.76f, 0.50f), 0.4f);
        beakMat = LagoonUI.MakeMaterial(new Color(0.30f, 0.40f, 0.30f), 0.5f);
        eyeMat = LagoonUI.MakeMaterial(new Color(0.04f, 0.04f, 0.05f), 0.95f);
        shineMat = LagoonUI.MakeMaterial(Color.white, 0.9f, 0f, new Color(1.4f, 1.4f, 1.4f));
        ropeMat = LagoonUI.MakeMaterial(new Color(0.83f, 0.80f, 0.70f), 0.15f);
        buoyMat = LagoonUI.MakeMaterial(new Color(1f, 0.45f, 0.12f), 0.6f, 0f, new Color(1.2f, 0.45f, 0.1f));
    }

    /// Tapered paddle of unit length running from the pivot outwards (+X for side 1, -X for side -1),
    /// widest a third of the way out and swept back towards the tip.
    private static Mesh FlipperMesh(string name, float side, float width, float thickness, float sweep)
    {
        return Deform(name, v =>
        {
            float u = v.x + 0.5f;                         // 0 at the shoulder, 1 at the tip
            float profile = Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.7f)) * (1f - 0.35f * u) + 0.15f * (1f - u);
            float x = side * u;
            float z = v.z * 2f * width * profile - sweep * u * u;
            float y = v.y * 2f * thickness * (1f - 0.55f * u);
            return new Vector3(x, y, z);
        }, side < 0f);
    }

    private static Mesh BuiltIn(PrimitiveType type)
    {
        GameObject g = GameObject.CreatePrimitive(type);
        Mesh m = g.GetComponent<MeshFilter>().sharedMesh;
        if (Application.isPlaying) Destroy(g); else DestroyImmediate(g);
        return m;
    }

    private static Mesh Deform(string name, System.Func<Vector3, Vector3> f, bool flipWinding)
    {
        Vector3[] v = sphere.vertices;
        for (int i = 0; i < v.Length; i++) v[i] = f(v[i]);
        int[] tri = sphere.triangles;
        if (flipWinding)
            for (int i = 0; i < tri.Length; i += 3) { int x = tri[i + 1]; tri[i + 1] = tri[i + 2]; tri[i + 2] = x; }
        Mesh m = new Mesh { name = name, vertices = v, triangles = tri, uv = sphere.uv };
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }
}
