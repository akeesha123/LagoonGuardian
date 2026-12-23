using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Level 3 "Mangrove Rescue" game loop. Put this on the player boat (next to Level3BoatController).
///
///  - The boat net holds only <netCapacity> items, so the player makes several trips to the station.
///  - Rocks / logs (tag "Obstacle") cost a heart and -5 marks, and knock 1 item out of the net (-3).
///  - Trapped turtles give a bonus when freed.
///  - Every delivery makes the lagoon healthier: the water clears, fog lifts and oil slicks shrink.
///  - When everything is delivered: sorting screen -> summary -> Go to Level 4.
/// </summary>
[RequireComponent(typeof(Level3BoatController))]
public class Level3Manager : MonoBehaviour
{
    private enum State { Countdown, Playing, Delivering, Sorting, Finished, GameOver }

    [Header("Level 3 Rules")]
    public int targetRubbish = 24;
    public int netCapacity = 8;
    public float timeLimitSeconds = 240f;
    public int maxLives = 3;
    public int collectMarks = 5;
    public int obstaclePenalty = 5;
    public int dropPenalty = 3;
    public float obstacleHitCooldown = 1.0f;
    [Tooltip("+1 mark for every this many seconds left at the end")]
    public int secondsPerTimeBonusMark = 10;

    [Header("Tags")]
    public string rubbishTag = "Rubbish";
    public string obstacleTag = "Obstacle";
    public string stationTag = "RecyclingStation";

    [Header("Scene References")]
    [Tooltip("Rubbish bag on the boat deck. It grows as the net fills (optional)")]
    public Transform netBag;
    [Tooltip("Where delivered rubbish flies to at the recycling station")]
    public Transform recyclingDropPoint;
    [Tooltip("Glowing beacon above the station, shown when the net is full (optional)")]
    public GameObject stationBeacon;
    [Tooltip("Lagoon water renderers. Their colour goes from dirty to clean")]
    public Renderer[] waterRenderers;
    public Color dirtyWaterColor = new Color(0.36f, 0.40f, 0.22f, 1f);
    public Color dirtyFogColor = new Color(0.45f, 0.50f, 0.36f, 1f);
    public float dirtyFogDensity = 0.010f;
    public float cleanFogDensity = 0.0015f;

    [Header("Sorting Screen (3 bins in Level 3)")]
    public WasteSortingPanel.BinStyle[] bins;

    [Header("Sounds (optional)")]
    public AudioClip collectSound;
    public AudioClip hitSound;
    public AudioClip deliverSound;
    public AudioClip correctBinSound;
    public AudioClip wrongBinSound;
    public AudioClip finishSound;

    [Header("Next Level")]
    public string nextSceneName = "Level4Intro";

    // ----- public read-only state -----
    public float LagoonHealth => targetRubbish > 0 ? Mathf.Clamp01((float)delivered.Count / targetRubbish) : 0f;
    public int Marks => marks;

    private class NetItem
    {
        public GameObject obj;
        public WasteCategory category;
        public float waterY;
        public Vector3 scale;
    }

    private State state = State.Countdown;
    private Level3BoatController boat;
    private Vector3 beaconBaseScale = Vector3.one;
    private readonly Dictionary<GameObject, float> pickupBlockedUntil = new Dictionary<GameObject, float>();
    private readonly Vector3[] trail = new Vector3[8];
    private int trailHead;
    private float nextTrailTime;
    private readonly List<NetItem> net = new List<NetItem>();
    private readonly List<WasteCategory> delivered = new List<WasteCategory>();
    private readonly HashSet<GameObject> claimed = new HashSet<GameObject>();
    private int marks;
    private int lives;
    private float timeLeft;
    private float nextHitTime;
    private int turtlesFreed;
    private int totalTurtles;
    private int penaltiesTaken;
    private int sortingMarks;
    private float bannerHideTime;
    private float netFullWarnTime;
    private Vector3 netBagBaseScale = Vector3.one;
    private readonly List<Material> waterMats = new List<Material>();
    private readonly List<Color> cleanWaterColors = new List<Color>();
    private Color cleanFogColor;
    private float shownHealth;
    private AudioSource sfx;

    // ----- UI -----
    private Canvas canvas;
    private Text marksText, cleanedText, timeText, netText, turtleText, bannerText, bigText, healthText;
    private Image netPill, healthFill;
    private GameObject bannerObj;
    private readonly List<Image> hearts = new List<Image>();
    private WasteSortingPanel sorting;
    private RectTransform popupLayer;

    // =====================================================================
    private void Start()
    {
        boat = GetComponent<Level3BoatController>();
        boat.ControlsEnabled = false;
        lives = maxLives;
        timeLeft = timeLimitSeconds;

        int available = GameObject.FindGameObjectsWithTag(rubbishTag).Length;
        if (available < targetRubbish)
        {
            Debug.LogWarning($"Level 3: only {available} rubbish objects in the scene, target lowered from {targetRubbish}.");
            targetRubbish = Mathf.Max(1, available);
        }
        totalTurtles = FindObjectsByType<TrappedTurtle>(FindObjectsSortMode.None).Length;

        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        sfx.spatialBlend = 0f;

        if (netBag != null)
        {
            netBagBaseScale = netBag.localScale;
            netBag.localScale = Vector3.zero;
        }
        if (stationBeacon != null)
        {
            beaconBaseScale = stationBeacon.transform.localScale;
            stationBeacon.SetActive(false);
        }
        for (int i = 0; i < trail.Length; i++) trail[i] = transform.position;

        SetupWaterAndFog();
        BuildHud();
        sorting = WasteSortingPanel.Create(canvas, bins, correctBinSound, wrongBinSound);
        RefreshHud();
        StartCoroutine(CountdownRoutine());
    }

    private void SetupWaterAndFog()
    {
        if (waterRenderers != null)
        {
            foreach (Renderer r in waterRenderers)
            {
                if (r == null) continue;
                Material m = r.material; // instance, so the asset is not changed
                Color clean = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color;
                waterMats.Add(m);
                cleanWaterColors.Add(clean);
            }
        }
        cleanFogColor = RenderSettings.fogColor;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        ApplyHealthVisuals(0f);
    }

    private void ApplyHealthVisuals(float h)
    {
        for (int i = 0; i < waterMats.Count; i++)
        {
            Color c = Color.Lerp(dirtyWaterColor, cleanWaterColors[i], h);
            c.a = cleanWaterColors[i].a;
            if (waterMats[i].HasProperty("_BaseColor")) waterMats[i].SetColor("_BaseColor", c);
            else waterMats[i].color = c;
            // dirty water is dull; clean water gets a gentle shine (kept soft to avoid sun glare)
            if (waterMats[i].HasProperty("_Smoothness")) waterMats[i].SetFloat("_Smoothness", Mathf.Lerp(0.15f, 0.38f, h));
        }
        RenderSettings.fogColor = Color.Lerp(dirtyFogColor, cleanFogColor, h);
        RenderSettings.fogDensity = Mathf.Lerp(dirtyFogDensity, cleanFogDensity, h);
    }

    private IEnumerator CountdownRoutine()
    {
        yield return new WaitForSeconds(0.6f);
        string[] steps = { "3", "2", "1", "GO!" };
        foreach (string s in steps)
        {
            bigText.text = s;
            bigText.color = s == "GO!" ? LagoonUI.Gold : LagoonUI.White;
            float t = 0f;
            while (t < 0.75f)
            {
                t += Time.deltaTime;
                bigText.transform.localScale = Vector3.one * Mathf.Lerp(1.6f, 1f, Mathf.Clamp01(t / 0.25f));
                yield return null;
            }
        }
        bigText.text = "";
        state = State.Playing;
        boat.ControlsEnabled = true;
        ShowBanner("Collect rubbish! Your net holds " + netCapacity + " items, then return to the station.", LagoonUI.Mint, 4.5f);
    }

    // =====================================================================
    private void Update()
    {
        // smooth lagoon restoration visuals
        float h = LagoonHealth;
        if (!Mathf.Approximately(shownHealth, h))
        {
            shownHealth = Mathf.MoveTowards(shownHealth, h, 0.35f * Time.deltaTime);
            ApplyHealthVisuals(shownHealth);
            RefreshHealthBar();
        }

        if (bannerObj.activeSelf && Time.time > bannerHideTime) bannerObj.SetActive(false);

        if (stationBeacon != null && stationBeacon.activeSelf)
        {
            float p = 1f + Mathf.Sin(Time.time * 4f) * 0.08f;
            stationBeacon.transform.localScale = Vector3.Scale(beaconBaseScale, new Vector3(p, 1f, p));
        }

        Keyboard kb = Keyboard.current;
        if (state == State.GameOver)
        {
            if (kb != null && kb.rKey.wasPressedThisFrame) Restart();
            return;
        }

        if (state != State.Playing && state != State.Delivering) return;

        // remember where the boat has safely been, so dropped items land in open water
        if (state == State.Playing && Time.time >= nextTrailTime)
        {
            nextTrailTime = Time.time + 0.4f;
            trailHead = (trailHead + 1) % trail.Length;
            trail[trailHead] = transform.position;
        }

        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0f)
        {
            timeLeft = 0f;
            GameOver("Time is up! The rubbish is still in the mangroves.");
            return;
        }
        RefreshTime();
    }

    // =====================================================================
    // Collision handling (this script sits on the boat)
    private void OnTriggerEnter(Collider other) { HandleContact(other.transform, Vector3.zero, false); }

    // Stay catches items the boat is already touching (drifting rubbish, net emptied, etc.)
    private void OnTriggerStay(Collider other)
    {
        if (state != State.Playing) return;
        Transform tagged = FindTagged(other.transform, rubbishTag);
        if (tagged != null) { TryCollect(tagged.gameObject); return; }
        if (net.Count > 0 && FindTagged(other.transform, stationTag) != null) ArriveAtStation();
    }

    private void OnCollisionEnter(Collision c)
    {
        Vector3 normal = c.contactCount > 0 ? c.GetContact(0).normal : (transform.position - c.transform.position).normalized;
        HandleContact(c.transform, normal, true);
    }

    private void HandleContact(Transform t, Vector3 normal, bool solid)
    {
        if (state != State.Playing) return;

        Transform tagged;
        if ((tagged = FindTagged(t, rubbishTag)) != null) { TryCollect(tagged.gameObject); return; }
        if ((tagged = FindTagged(t, stationTag)) != null) { ArriveAtStation(); return; }
        if (solid && FindTagged(t, obstacleTag) != null) HitObstacle(normal);
    }

    private static Transform FindTagged(Transform t, string tag)
    {
        while (t != null)
        {
            if (t.CompareTag(tag)) return t;
            t = t.parent;
        }
        return null;
    }

    // ---------------------------------------------------------------------
    private void TryCollect(GameObject rubbish)
    {
        if (claimed.Contains(rubbish)) return;
        float blocked;
        if (pickupBlockedUntil.TryGetValue(rubbish, out blocked) && Time.time < blocked) return;

        if (net.Count >= netCapacity)
        {
            if (Time.time > netFullWarnTime)
            {
                netFullWarnTime = Time.time + 2.5f;
                ShowBanner("Net is full! Return to the recycling station first.", LagoonUI.Gold);
                StartCoroutine(Shake(netPill.rectTransform));
            }
            return;
        }

        claimed.Add(rubbish);
        NetItem item = new NetItem
        {
            obj = rubbish,
            category = WasteSortingPanel.Classify(rubbish),
            waterY = rubbish.transform.position.y,
            scale = rubbish.transform.localScale
        };
        net.Add(item);
        marks += collectMarks;
        Play(collectSound);
        Popup("+" + collectMarks, LagoonUI.Gold);
        SetColliders(rubbish, false);
        StartCoroutine(FlyInto(rubbish.transform, NetTarget(), 0.45f, true));

        if (net.Count >= netCapacity)
            ShowBanner("Net full! Head back to the recycling station.", LagoonUI.Gold);
        RefreshHud();
    }

    private Vector3 NetTarget()
    {
        return netBag != null ? netBag.position : transform.position + Vector3.up * 1.2f;
    }

    private void HitObstacle(Vector3 normal)
    {
        if (Time.time < nextHitTime) return;
        nextHitTime = Time.time + obstacleHitCooldown;

        lives = Mathf.Max(0, lives - 1);
        marks = Mathf.Max(0, marks - obstaclePenalty);
        penaltiesTaken += obstaclePenalty;
        Play(hitSound);
        Popup("-" + obstaclePenalty, LagoonUI.Coral);
        boat.Knockback(normal.sqrMagnitude > 0.01f ? normal : -transform.forward);
        StartCoroutine(Shake(hearts[0].rectTransform.parent as RectTransform));

        if (net.Count > 0) DropOneItem();

        RefreshHud();
        if (lives <= 0) GameOver("Your boat is too damaged! Steer around the rocks.");
    }

    private void DropOneItem()
    {
        NetItem item = net[net.Count - 1];
        net.RemoveAt(net.Count - 1);
        claimed.Remove(item.obj);
        marks = Mathf.Max(0, marks - dropPenalty);
        penaltiesTaken += dropPenalty;

        // ~1.6 s back along the boat's own path: always open water the boat could reach
        Vector3 pos = trail[(trailHead - 4 + trail.Length) % trail.Length];
        pos.y = item.waterY;
        pickupBlockedUntil[item.obj] = Time.time + 2f;
        item.obj.transform.position = pos;
        item.obj.transform.localScale = item.scale;
        item.obj.SetActive(true);
        SetColliders(item.obj, true);
        foreach (WaterCurrentZone z in FindObjectsByType<WaterCurrentZone>(FindObjectsSortMode.None)) z.TryAdopt(item.obj.transform);

        ShowBanner("An item fell out of the net! (-" + dropPenalty + ")", LagoonUI.Coral);
    }

    // ---------------------------------------------------------------------
    private void ArriveAtStation()
    {
        if (net.Count == 0)
        {
            int left = targetRubbish - delivered.Count;
            ShowBanner("Your net is empty. " + left + " items are still floating in the lagoon.", LagoonUI.Sky);
            return;
        }
        StartCoroutine(DeliverRoutine());
    }

    private IEnumerator DeliverRoutine()
    {
        state = State.Delivering;
        boat.ControlsEnabled = false;
        boat.StopImmediately();
        ShowBanner("Unloading the net...", LagoonUI.Mint, 10f);

        Vector3 drop = recyclingDropPoint != null ? recyclingDropPoint.position : transform.position + transform.forward * 6f;
        int count = net.Count;
        foreach (NetItem item in net)
        {
            Transform t = item.obj.transform;
            t.position = NetTarget();
            t.localScale = item.scale * 0.6f;
            item.obj.SetActive(true);
            StartCoroutine(FlyInto(t, drop, 0.55f, false));
            delivered.Add(item.category);
            Play(deliverSound != null ? deliverSound : collectSound);
            RefreshHud();
            yield return new WaitForSeconds(0.18f);
        }
        net.Clear();
        RefreshHud();
        yield return new WaitForSeconds(0.6f);

        if (delivered.Count >= targetRubbish)
        {
            StartCoroutine(LagoonRestoredRoutine());
            yield break;
        }

        int left = targetRubbish - delivered.Count;
        ShowBanner("Trip done! " + count + " items recycled. " + left + " still floating. Lagoon health " +
                   Mathf.RoundToInt(LagoonHealth * 100f) + "%", LagoonUI.Mint, 4f);
        state = State.Playing;
        boat.ControlsEnabled = true;
    }

    private IEnumerator LagoonRestoredRoutine()
    {
        state = State.Sorting;
        Play(finishSound);
        bigText.text = "The mangroves can breathe again!";
        bigText.color = LagoonUI.Mint;
        bigText.fontSize = 64;
        yield return new WaitForSeconds(2.8f);
        bigText.text = "";

        sorting.Open(delivered, delta =>
        {
            sortingMarks += delta;
            marks = Mathf.Max(0, marks + delta);
            RefreshHud();
        }, ShowSummary);
    }

    // =====================================================================
    // Turtles / external API
    public void OnTurtleRescued(TrappedTurtle turtle)
    {
        turtlesFreed++;
        marks += turtle.rescueBonus;
        Popup("+" + turtle.rescueBonus + " Turtle saved!", new Color(0.6f, 1f, 0.7f, 1f));
        ShowBanner("You freed a sea turtle! Turtles often mistake plastic bags for jellyfish.", new Color(0.6f, 1f, 0.7f, 1f), 4.5f);
        RefreshHud();
    }

    public void ShowBanner(string msg, Color color, float seconds = 3f)
    {
        if (bannerObj == null) return;
        bannerText.text = msg;
        bannerText.color = color;
        bannerObj.SetActive(true);
        bannerHideTime = Time.time + seconds;
    }

    // =====================================================================
    private void GameOver(string reason)
    {
        state = State.GameOver;
        boat.ControlsEnabled = false;
        boat.StopImmediately();

        RectTransform card = Overlay("GameOverCard", new Vector2(900f, 520f));
        Title(card, "MISSION FAILED", LagoonUI.Coral, -40f);
        Line(card, reason, 30, LagoonUI.White, -150f, 100f);
        Line(card, "Marks: " + marks + "     Recycled: " + delivered.Count + "/" + targetRubbish, 28, LagoonUI.Gold, -250f, 50f);
        LagoonUI.Button(card, "TRY AGAIN", new Vector2(0f, 110f), new Vector2(360f, 84f), LagoonUI.Teal, LagoonUI.White, Restart,
                        new Vector2(0.5f, 0f));
        Line(card, "or press R", 22, LagoonUI.Sky, -470f, 30f);
    }

    private void ShowSummary()
    {
        state = State.Finished;
        boat.ControlsEnabled = false;

        int timeBonus = secondsPerTimeBonusMark > 0 ? Mathf.FloorToInt(timeLeft / secondsPerTimeBonusMark) : 0;
        marks += timeBonus;
        int maxPossible = targetRubbish * collectMarks * 2 + totalTurtles * 10;
        float ratio = maxPossible > 0 ? (float)marks / maxPossible : 0f;
        int stars = ratio >= 0.85f ? 3 : ratio >= 0.65f ? 2 : ratio >= 0.45f ? 1 : 0;

        SaveProgress(stars);
        RefreshHud();

        RectTransform card = Overlay("SummaryCard", new Vector2(1000f, 860f));
        Title(card, "LEVEL 3 COMPLETE!", LagoonUI.Gold, -36f);
        Line(card, "The mangroves are clean and the turtles are free.", 26, LagoonUI.Mint, -104f, 40f);

        for (int i = 0; i < 3; i++)
        {
            RectTransform s = LagoonUI.Rect("Star" + i, card, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
                                            new Vector2((i - 1) * 130f, -215f - (i == 1 ? 14f : 0f)), Vector2.one * (i == 1 ? 130f : 110f));
            Image img = s.gameObject.AddComponent<Image>();
            img.sprite = LagoonUI.Star;
            img.color = i < stars ? LagoonUI.Gold : new Color(1f, 1f, 1f, 0.15f);
            StartCoroutine(PopIn(s, 0.3f + i * 0.25f));
        }

        int sortedRight = sorting.CorrectCount, sortedWrong = sorting.WrongCount;
        string labels = "Rubbish recycled\nSorted correctly\nTurtles freed\nPenalties\nTime bonus";
        string values =
            delivered.Count + " x " + collectMarks + "\n" +
            sortedRight + "  (wrong: " + sortedWrong + ")\n" +
            turtlesFreed + " / " + totalTurtles + "\n" +
            "-" + penaltiesTaken + "\n" +
            "+" + timeBonus + "  (" + Mathf.CeilToInt(timeLeft) + "s left)";
        Column(card, labels, -330f, new Vector2(-200f, 0f), TextAnchor.MiddleRight, LagoonUI.Sky);
        Column(card, values, -330f, new Vector2(200f, 0f), TextAnchor.MiddleLeft, LagoonUI.White);
        Line(card, "FINAL MARKS: " + marks, 52, LagoonUI.Gold, -600f, 70f);

        bool hasNext = !string.IsNullOrEmpty(nextSceneName) && Application.CanStreamedLevelBeLoaded(nextSceneName);
        if (hasNext)
            LagoonUI.Button(card, "GO TO LEVEL 4  »", new Vector2(170f, 70f), new Vector2(400f, 86f), LagoonUI.Teal, LagoonUI.White,
                            () => SceneManager.LoadScene(nextSceneName), new Vector2(0.5f, 0f));
        else
            Line(card, "Level 4 is coming soon!", 26, LagoonUI.Mint, -790f, 40f);

        LagoonUI.Button(card, "PLAY AGAIN", new Vector2(hasNext ? -230f : 0f, hasNext ? 70f : 150f), new Vector2(300f, 86f),
                        new Color(1f, 1f, 1f, 0.15f), LagoonUI.White, Restart, new Vector2(0.5f, 0f));
    }

    private void SaveProgress(int stars)
    {
        if (marks > PlayerPrefs.GetInt("LG_Level3_BestMarks", 0)) PlayerPrefs.SetInt("LG_Level3_BestMarks", marks);
        if (stars > PlayerPrefs.GetInt("LG_Level3_Stars", 0)) PlayerPrefs.SetInt("LG_Level3_Stars", stars);
        if (PlayerPrefs.GetInt("LG_UnlockedLevel", 1) < 4) PlayerPrefs.SetInt("LG_UnlockedLevel", 4);
        PlayerPrefs.Save();
    }

    private void Restart()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // =====================================================================
    // HUD
    private void BuildHud()
    {
        canvas = LagoonUI.CreateCanvas("Level3HUD", 20);
        Transform root = canvas.transform;

        marksText = LagoonUI.HudPill(root, "Marks", new Vector2(24f, -20f), new Vector2(230f, 62f), LagoonUI.Gold);
        cleanedText = LagoonUI.HudPill(root, "Cleaned", new Vector2(266f, -20f), new Vector2(270f, 62f), LagoonUI.Mint);
        timeText = LagoonUI.HudPill(root, "Time", new Vector2(548f, -20f), new Vector2(210f, 62f), LagoonUI.Sky);

        RectTransform heartRow = LagoonUI.Rect("Hearts", root, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                                               new Vector2(24f, -94f), new Vector2(200f, 58f));
        LagoonUI.AddImage(heartRow.gameObject, LagoonUI.Deep, LagoonUI.Pill);
        for (int i = 0; i < maxLives; i++)
        {
            RectTransform h = LagoonUI.Rect("Heart" + i, heartRow, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f),
                                            new Vector2(42f + i * 58f, 0f), new Vector2(42f, 42f));
            Image img = h.gameObject.AddComponent<Image>();
            img.sprite = LagoonUI.Heart;
            hearts.Add(img);
        }

        netText = LagoonUI.HudPill(root, "Net", new Vector2(236f, -94f), new Vector2(200f, 58f), LagoonUI.White);
        netPill = netText.transform.parent.GetComponent<Image>();
        turtleText = LagoonUI.HudPill(root, "Turtles", new Vector2(448f, -94f), new Vector2(250f, 58f), new Color(0.6f, 1f, 0.7f, 1f));

        // lagoon health bar (bottom centre)
        RectTransform bar = LagoonUI.Rect("LagoonHealth", root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                                          new Vector2(0f, 28f), new Vector2(720f, 46f));
        LagoonUI.AddImage(bar.gameObject, LagoonUI.Deep, LagoonUI.Pill);
        RectTransform fillRt = LagoonUI.Stretch("Fill", bar, 6f);
        fillRt.pivot = new Vector2(0f, 0.5f);
        healthFill = LagoonUI.AddImage(fillRt.gameObject, LagoonUI.Teal, LagoonUI.Pill);
        healthText = LagoonUI.Label(bar, "", 22, LagoonUI.White);

        // banner (top centre)
        RectTransform banner = LagoonUI.Rect("Banner", root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                                             new Vector2(0f, -176f), new Vector2(1100f, 62f));
        LagoonUI.AddImage(banner.gameObject, LagoonUI.Deep, LagoonUI.Pill);
        bannerText = LagoonUI.Label(banner, "", 25, LagoonUI.White);
        bannerObj = banner.gameObject;
        bannerObj.SetActive(false);

        // big centre text (countdown, celebration)
        RectTransform big = LagoonUI.Rect("BigText", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                          new Vector2(0f, 80f), new Vector2(1600f, 220f));
        bigText = LagoonUI.Label(big, "", 150, LagoonUI.White);
        Outline o = bigText.gameObject.AddComponent<Outline>();
        o.effectColor = new Color(0f, 0f, 0f, 0.6f);
        o.effectDistance = new Vector2(3f, -3f);

        popupLayer = LagoonUI.Stretch("Popups", root);
    }

    private void RefreshHud()
    {
        marksText.text = "MARKS  " + marks;
        cleanedText.text = "RECYCLED  " + delivered.Count + "/" + targetRubbish;
        netText.text = "NET  " + net.Count + "/" + netCapacity;
        turtleText.text = "TURTLES  " + turtlesFreed + "/" + totalTurtles;
        netPill.color = net.Count >= netCapacity ? new Color(0.62f, 0.38f, 0.05f, 0.95f) : LagoonUI.Deep;
        for (int i = 0; i < hearts.Count; i++)
            hearts[i].color = i < lives ? new Color(0.96f, 0.25f, 0.32f, 1f) : new Color(1f, 1f, 1f, 0.18f);

        bool needStation = net.Count >= netCapacity ||
                           (net.Count > 0 && delivered.Count + net.Count >= targetRubbish);
        if (stationBeacon != null) stationBeacon.SetActive(needStation && state == State.Playing);

        RefreshTime();
        RefreshHealthBar();
    }

    private void RefreshTime()
    {
        int s = Mathf.CeilToInt(timeLeft);
        timeText.text = "TIME  " + (s / 60) + ":" + (s % 60).ToString("00");
        bool low = timeLeft < 30f && state == State.Playing;
        timeText.color = low ? LagoonUI.Coral : LagoonUI.Sky;
        timeText.transform.localScale = low ? Vector3.one * (1f + Mathf.Abs(Mathf.Sin(Time.time * 4f)) * 0.08f) : Vector3.one;
    }

    private void RefreshHealthBar()
    {
        if (healthFill == null) return;
        healthFill.rectTransform.anchorMax = new Vector2(Mathf.Max(0.06f, shownHealth), 1f);
        healthFill.color = Color.Lerp(new Color(0.55f, 0.55f, 0.2f, 1f), LagoonUI.Teal, shownHealth);
        healthText.text = "LAGOON HEALTH  " + Mathf.RoundToInt(shownHealth * 100f) + "%";
    }

    private void Popup(string text, Color color)
    {
        RectTransform rt = LagoonUI.Rect("Popup", popupLayer, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                         new Vector2(Random.Range(-60f, 60f), -40f), new Vector2(700f, 90f));
        Text t = LagoonUI.Label(rt, text, 56, color);
        Outline o = t.gameObject.AddComponent<Outline>();
        o.effectColor = new Color(0f, 0f, 0f, 0.55f);
        StartCoroutine(PopupRoutine(rt, t));
    }

    private IEnumerator PopupRoutine(RectTransform rt, Text t)
    {
        Vector2 start = rt.anchoredPosition;
        float d = 1.1f, e = 0f;
        Color c = t.color;
        while (e < d)
        {
            e += Time.deltaTime;
            float k = e / d;
            rt.anchoredPosition = start + new Vector2(0f, 180f * (1f - (1f - k) * (1f - k)));
            c.a = 1f - k * k;
            t.color = c;
            yield return null;
        }
        Destroy(rt.gameObject);
    }

    // ---------- overlay card helpers ----------
    private RectTransform Overlay(string name, Vector2 size)
    {
        RectTransform dim = LagoonUI.Stretch(name, canvas.transform);
        LagoonUI.AddImage(dim.gameObject, new Color(0f, 0.03f, 0.05f, 0.72f));
        RectTransform card = LagoonUI.Rect("Card", dim, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                           Vector2.zero, size);
        LagoonUI.AddImage(card.gameObject, LagoonUI.DeepSolid, LagoonUI.Card);
        StartCoroutine(PopIn(card, 0f));
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        return card;
    }

    private void Title(RectTransform card, string text, Color color, float y)
    {
        RectTransform rt = LagoonUI.Rect("Title", card, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                                         new Vector2(0f, y), new Vector2(card.sizeDelta.x - 60f, 70f));
        LagoonUI.Label(rt, text, 44, color);
    }

    private void Column(RectTransform card, string text, float y, Vector2 offset, TextAnchor anchor, Color color)
    {
        RectTransform rt = LagoonUI.Rect("Column", card, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                                         new Vector2(offset.x, y), new Vector2(370f, 260f));
        LagoonUI.Label(rt, text, 30, color, anchor, FontStyle.Bold).lineSpacing = 1.15f;
    }

    private void Line(RectTransform card, string text, int size, Color color, float y, float height,
                      TextAnchor anchor = TextAnchor.MiddleCenter)
    {
        RectTransform rt = LagoonUI.Rect("Line", card, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                                         new Vector2(0f, y), new Vector2(card.sizeDelta.x - 80f, height));
        LagoonUI.Label(rt, text, size, color, anchor, FontStyle.Bold).lineSpacing = 1.15f;
    }

    // =====================================================================
    // Small animations
    private IEnumerator FlyInto(Transform t, Vector3 target, float duration, bool hideAtEnd)
    {
        if (t == null) yield break;
        Vector3 start = t.position;
        Vector3 startScale = t.localScale;
        float e = 0f;
        while (e < duration && t != null)
        {
            // the item was knocked out of the net while still flying in: stop here
            if (hideAtEnd && !claimed.Contains(t.gameObject)) { t.localScale = startScale; yield break; }
            e += Time.deltaTime;
            float k = Mathf.Clamp01(e / duration);
            Vector3 p = Vector3.Lerp(start, hideAtEnd ? NetTarget() : target, k);
            p.y += Mathf.Sin(k * Mathf.PI) * 2.2f;
            t.position = p;
            t.localScale = Vector3.Lerp(startScale, startScale * 0.2f, k);
            t.Rotate(0f, 540f * Time.deltaTime, 0f, Space.World);
            yield return null;
        }
        if (t == null) yield break;
        if (hideAtEnd)
        {
            t.localScale = startScale;
            t.gameObject.SetActive(false);
            GrowNetBag();
        }
        else
        {
            Destroy(t.gameObject);
        }
    }

    private void GrowNetBag()
    {
        if (netBag == null) return;
        float fill = Mathf.Clamp01((float)net.Count / netCapacity);
        netBag.localScale = fill <= 0f ? Vector3.zero : netBagBaseScale * Mathf.Lerp(0.45f, 1.15f, fill);
    }

    private void LateUpdate()
    {
        if (netBag != null && net.Count == 0 && netBag.localScale != Vector3.zero) netBag.localScale = Vector3.zero;
    }

    private IEnumerator Shake(RectTransform rt)
    {
        if (rt == null) yield break;
        Vector2 basePos = rt.anchoredPosition;
        float e = 0f;
        while (e < 0.35f)
        {
            e += Time.deltaTime;
            rt.anchoredPosition = basePos + new Vector2(Mathf.Sin(e * 70f) * 9f * (1f - e / 0.35f), 0f);
            yield return null;
        }
        rt.anchoredPosition = basePos;
    }

    private IEnumerator PopIn(RectTransform rt, float delay)
    {
        rt.localScale = Vector3.zero;
        yield return new WaitForSeconds(delay);
        float e = 0f;
        while (e < 0.35f)
        {
            e += Time.deltaTime;
            float k = e / 0.35f;
            float s = 1f + Mathf.Sin(k * Mathf.PI) * 0.12f;
            rt.localScale = Vector3.one * Mathf.Lerp(0f, 1f, k) * s;
            yield return null;
        }
        rt.localScale = Vector3.one;
    }

    private static void SetColliders(GameObject go, bool on)
    {
        foreach (Collider c in go.GetComponentsInChildren<Collider>(true)) c.enabled = on;
    }

    private void Play(AudioClip clip)
    {
        if (clip != null) sfx.PlayOneShot(clip);
    }
}
