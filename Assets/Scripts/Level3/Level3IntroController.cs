using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Level 3 introduction, played as a short live 3D "movie" instead of a video.
///
/// The story is a list of shots. Each shot moves the camera from one point to another while it
/// looks at a target, and the Guardian Angel says one line on the story card. The weather follows
/// the story: a storm with rain and lightning at the start, clearing to sunshine when the new boat
/// is revealed. Space / Enter / click = next, Skip or Esc jumps to the mission card.
/// All UI is created at runtime; shots and lines can be edited in the Inspector.
/// </summary>
public class Level3IntroController : MonoBehaviour
{
    [System.Serializable]
    public class Shot
    {
        public Transform from;
        public Transform to;
        public Transform lookAt;
        public Vector3 lookOffset;
        [Tooltip("Seconds for the camera to travel from 'from' to 'to'")]
        public float seconds = 12f;
        public float fov = 50f;
        [Tooltip("Turn the camera right by this many degrees, so the subject sits left of the story card")]
        public float panRight;
        [Range(0f, 1f)] public float storm = 0f;
        [Tooltip("Number of lightning flashes during this shot")]
        public int lightning;
        [TextArea(2, 4)] public string line;
    }

    [Header("Scene")]
    public string levelSceneName = "Lagoon_Level3";
    public Transform cameraRig;
    public Transform guardianAngel;
    public Transform showcaseBoat;
    public Light sun;
    public Renderer water;
    [Tooltip("Children of this object bob on the water")]
    public Transform floatingRubbish;
    [Tooltip("Material for rain drops (URP Particles Unlit)")]
    public Material rainMaterial;

    [Header("Story")]
    public string levelTag = "LEVEL 3";
    public string levelTitle = "Mangrove Rescue";
    public Shot[] shots;
    [TextArea(4, 8)]
    public string missionText =
        "•  Recycle 24 pieces of rubbish (net holds 8 at a time)\n" +
        "•  Free the 3 trapped turtles  (+10 each)\n" +
        "•  Avoid rocks and logs: -5 marks and a lost item\n" +
        "•  Oil slicks slow you down, the river current pushes you\n" +
        "•  Finish within 4 minutes";
    public string controlsText = "W / S  move     A / D  steer     sail into rubbish to collect";
    public float charactersPerSecond = 40f;

    [Header("Weather")]
    public Color sunnyColor = new Color(1f, 0.80f, 0.58f);
    public Color stormColor = new Color(0.55f, 0.62f, 0.75f);
    public float sunnyIntensity = 1.35f;
    public float stormIntensity = 0.62f;
    public Color sunnyFog = new Color(0.62f, 0.68f, 0.58f);
    public Color stormFog = new Color(0.40f, 0.45f, 0.50f);
    public Color dirtyWater = new Color(0.30f, 0.35f, 0.22f, 1f);

    private Canvas canvas;
    private CanvasGroup fader;
    private Image flash;
    private Text pageText, dotsText;
    private GameObject storyCard, missionCard, nextHint;
    private int page = -1;
    private bool typing, leaving, cutting;
    private Coroutine typeRoutine;
    private float shotStart;
    private float storm = 1f, stormTarget = 1f;
    private float sunFlash;
    private Vector3 angelBase;
    private Material waterMat;
    private Color cleanWater;
    private ParticleSystem rain;

    private Shot Current => shots != null && shots.Length > 0 ? shots[Mathf.Clamp(page, 0, shots.Length - 1)] : null;

    private void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (guardianAngel != null) angelBase = guardianAngel.position;
        if (water != null)
        {
            waterMat = water.material; // instance: the shared Level 2 material is not changed
            cleanWater = waterMat.HasProperty("_BaseColor") ? waterMat.GetColor("_BaseColor") : waterMat.color;
        }
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        BuildRain();
        BuildUI();

        page = 0;
        shotStart = Time.time;
        if (Current != null) { storm = stormTarget = Current.storm; PlaceCamera(0f); }
        ApplyWeather();
        StartCoroutine(Fade(1f, 0f, 1.4f));
        StartCoroutine(BeginAfter(1.2f));
    }

    private IEnumerator BeginAfter(float s)
    {
        yield return new WaitForSeconds(s);
        page = -1;
        NextPage();
    }

    // =====================================================================
    private void Update()
    {
        float t = Time.time;

        if (!cutting && Current != null) PlaceCamera(Time.time - shotStart);

        storm = Mathf.MoveTowards(storm, stormTarget, 0.45f * Time.deltaTime);
        sunFlash = Mathf.MoveTowards(sunFlash, 0f, 6f * Time.deltaTime);
        ApplyWeather();

        if (guardianAngel != null)
        {
            guardianAngel.position = angelBase + new Vector3(0f, Mathf.Sin(t * 1.4f) * 0.22f, 0f);
            if (cameraRig != null)
            {
                Vector3 look = cameraRig.position - guardianAngel.position;
                look.y = 0f;
                if (look.sqrMagnitude > 0.01f)
                    guardianAngel.rotation = Quaternion.Slerp(guardianAngel.rotation, Quaternion.LookRotation(look), 2.5f * Time.deltaTime);
            }
        }
        if (showcaseBoat != null) showcaseBoat.Rotate(0f, 7f * Time.deltaTime, 0f, Space.World);
        if (floatingRubbish != null)
        {
            int i = 0;
            foreach (Transform r in floatingRubbish)
            {
                float p = i++ * 1.7f;
                Vector3 pos = r.localPosition;
                pos.y = Mathf.Sin(t * 1.6f + p) * 0.08f;
                r.localPosition = pos;
                r.Rotate(Mathf.Sin(t + p) * 6f * Time.deltaTime, 12f * Time.deltaTime, 0f, Space.Self);
            }
        }
        if (nextHint != null && nextHint.activeSelf)
            nextHint.transform.localScale = Vector3.one * (1f + Mathf.Sin(t * 4f) * 0.05f);

        if (leaving) return;
        Keyboard kb = Keyboard.current;
        bool keyAdvance = kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame);
        Mouse mouse = Mouse.current;
        bool clickAdvance = mouse != null && mouse.leftButton.wasPressedThisFrame && !PointerOverUI();
        if (missionCard.activeSelf)
        {
            if (keyAdvance) StartLevel(); // the mission card needs the button or a key, not a stray click
        }
        else if (keyAdvance || clickAdvance)
        {
            NextPage();
        }
        if (kb != null && kb.escapeKey.wasPressedThisFrame) Skip();
    }

    private void PlaceCamera(float elapsed)
    {
        Shot s = Current;
        if (cameraRig == null || s == null || s.from == null) return;
        float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / Mathf.Max(0.1f, s.seconds)));
        Vector3 pos = s.to != null ? Vector3.Lerp(s.from.position, s.to.position, k) : s.from.position;
        pos.y += Mathf.Sin(Time.time * 0.6f) * 0.06f; // gentle hand-held float
        cameraRig.position = pos;
        Vector3 target = (s.lookAt != null ? s.lookAt.position : pos + cameraRig.forward) + s.lookOffset;
        cameraRig.rotation = Quaternion.LookRotation(target - pos) * Quaternion.Euler(0f, s.panRight, 0f);
        Camera cam = cameraRig.GetComponent<Camera>();
        if (cam != null) cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, s.fov, elapsed < 0.05f ? 1f : 4f * Time.deltaTime);
    }

    private void ApplyWeather()
    {
        if (sun != null)
        {
            sun.color = Color.Lerp(sunnyColor, stormColor, storm);
            sun.intensity = Mathf.Lerp(sunnyIntensity, stormIntensity, storm) + sunFlash * 1.6f;
        }
        RenderSettings.fogColor = Color.Lerp(sunnyFog, stormFog, storm);
        RenderSettings.fogDensity = Mathf.Lerp(0.012f, 0.022f, storm);
        if (waterMat != null)
        {
            Color c = Color.Lerp(Color.Lerp(cleanWater, dirtyWater, 0.75f), dirtyWater * 0.75f, storm);
            c.a = cleanWater.a;
            if (waterMat.HasProperty("_BaseColor")) waterMat.SetColor("_BaseColor", c);
            else waterMat.color = c;
        }
        if (rain != null)
        {
            ParticleSystem.EmissionModule em = rain.emission;
            em.rateOverTime = storm > 0.3f ? Mathf.Lerp(0f, 1400f, (storm - 0.3f) / 0.7f) : 0f;
        }
    }

    private static bool PointerOverUI()
    {
        // only buttons are raycast targets in this UI, so this means "clicked a button"
        UnityEngine.EventSystems.EventSystem es = UnityEngine.EventSystems.EventSystem.current;
        return es != null && es.IsPointerOverGameObject();
    }

    // =====================================================================
    // Story flow
    // =====================================================================
    private void NextPage()
    {
        if (cutting) return;
        if (typing)
        {
            // first press finishes the current line
            if (typeRoutine != null) StopCoroutine(typeRoutine);
            pageText.text = Current.line;
            typing = false;
            nextHint.SetActive(true);
            return;
        }
        if (page + 1 >= shots.Length)
        {
            ShowMission();
            return;
        }
        StartCoroutine(CutTo(page + 1, page >= 0));
    }

    private IEnumerator CutTo(int next, bool dip)
    {
        cutting = true;
        nextHint.SetActive(false);
        if (dip) yield return Fade(0f, 1f, 0.3f);
        page = next;
        shotStart = Time.time;
        stormTarget = Current.storm;
        PlaceCamera(0f);
        dotsText.text = Dots(page, shots.Length);
        pageText.text = "";
        cutting = false;
        if (dip) StartCoroutine(Fade(1f, 0f, 0.4f));
        if (Current.lightning > 0) StartCoroutine(Lightning(Current.lightning));
        typeRoutine = StartCoroutine(TypePage(Current.line));
    }

    private IEnumerator TypePage(string text)
    {
        typing = true;
        nextHint.SetActive(false);
        pageText.text = "";
        float shown = 0f;
        while (shown < text.Length)
        {
            shown += charactersPerSecond * Time.deltaTime;
            pageText.text = text.Substring(0, Mathf.Min(text.Length, Mathf.FloorToInt(shown)));
            yield return null;
        }
        pageText.text = text;
        typing = false;
        nextHint.SetActive(true);
    }

    private IEnumerator Lightning(int count)
    {
        int myPage = page;
        for (int i = 0; i < count && page == myPage; i++)
        {
            yield return new WaitForSeconds(Random.Range(1.2f, 3.5f));
            if (page != myPage) yield break;
            // a double flicker, like real lightning
            for (int f = 0; f < 2; f++)
            {
                sunFlash = 1f;
                flash.color = new Color(1f, 1f, 1f, f == 0 ? 0.55f : 0.35f);
                float e = 0f;
                while (e < 0.12f)
                {
                    e += Time.deltaTime;
                    flash.color = new Color(1f, 1f, 1f, Mathf.Lerp(f == 0 ? 0.55f : 0.35f, 0f, e / 0.12f));
                    yield return null;
                }
                yield return new WaitForSeconds(0.06f);
            }
            flash.color = Color.clear;
        }
    }

    private static string Dots(int current, int total)
    {
        string s = "";
        for (int i = 0; i < total; i++) s += i == current ? "●  " : "○  ";
        return s.TrimEnd();
    }

    private void Skip()
    {
        if (leaving || missionCard.activeSelf) return;
        StopAllCoroutines();
        typing = false;
        cutting = false;
        fader.alpha = 0f;
        flash.color = Color.clear;
        page = shots.Length - 1;
        shotStart = Time.time - Current.seconds; // land on the final framing
        stormTarget = storm = Current.storm;
        ShowMission();
    }

    private void ShowMission()
    {
        storyCard.SetActive(false);
        missionCard.SetActive(true);
        StartCoroutine(PopIn(missionCard.transform));
    }

    private void StartLevel()
    {
        if (leaving) return;
        leaving = true;
        StartCoroutine(LeaveRoutine());
    }

    private IEnumerator LeaveRoutine()
    {
        yield return Fade(0f, 1f, 0.8f);
        if (Application.CanStreamedLevelBeLoaded(levelSceneName)) SceneManager.LoadScene(levelSceneName);
        else Debug.LogError("Level3Intro: scene '" + levelSceneName + "' is not in Build Profiles > Scene List.");
    }

    // =====================================================================
    // Rain + UI
    // =====================================================================
    private void BuildRain()
    {
        if (cameraRig == null) return;
        GameObject g = new GameObject("Rain");
        g.transform.SetParent(cameraRig, false);
        g.transform.localPosition = new Vector3(0f, 9f, 8f);
        rain = g.AddComponent<ParticleSystem>();
        rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = rain.main;
        main.duration = 5f;
        main.loop = true;
        main.startLifetime = 0.9f;
        main.startSpeed = 0f;
        main.startSize = 0.035f;
        main.startColor = new Color(0.82f, 0.88f, 0.98f, 0.45f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 3000;

        ParticleSystem.VelocityOverLifetimeModule vel = rain.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(-2.5f);
        vel.y = new ParticleSystem.MinMaxCurve(-22f);
        vel.z = new ParticleSystem.MinMaxCurve(0f);

        ParticleSystem.ShapeModule shape = rain.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(34f, 1f, 26f);

        ParticleSystemRenderer pr = g.GetComponent<ParticleSystemRenderer>();
        pr.renderMode = ParticleSystemRenderMode.Stretch;
        pr.lengthScale = 1f;
        pr.velocityScale = 0.045f;
        if (rainMaterial != null) pr.sharedMaterial = rainMaterial;

        rain.Play();
    }

    private void BuildUI()
    {
        canvas = LagoonUI.CreateCanvas("Level3IntroUI", 10);
        Transform root = canvas.transform;

        // soft dark bars top and bottom for a film look
        RectTransform topBar = LagoonUI.Rect("FilmBarTop", root, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 70f));
        LagoonUI.AddImage(topBar.gameObject, new Color(0f, 0f, 0f, 0.55f)).raycastTarget = false;
        RectTransform botBar = LagoonUI.Rect("FilmBarBottom", root, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 40f));
        LagoonUI.AddImage(botBar.gameObject, new Color(0f, 0f, 0f, 0.55f)).raycastTarget = false;

        // level tag + title (top left)
        RectTransform tag = LagoonUI.Rect("LevelTag", root, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                                          new Vector2(60f, -95f), new Vector2(220f, 52f));
        LagoonUI.AddImage(tag.gameObject, LagoonUI.Teal, LagoonUI.Pill).raycastTarget = false;
        LagoonUI.Label(tag, levelTag, 26, LagoonUI.White);

        RectTransform title = LagoonUI.Rect("Title", root, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                                            new Vector2(56f, -155f), new Vector2(1000f, 110f));
        Text tt = LagoonUI.Label(title, levelTitle, 84, LagoonUI.White, TextAnchor.UpperLeft);
        Shadow sh = tt.gameObject.AddComponent<Shadow>();
        sh.effectColor = new Color(0f, 0f, 0f, 0.55f);
        sh.effectDistance = new Vector2(4f, -4f);

        // skip (top right)
        LagoonUI.Button(root, "SKIP  »", new Vector2(-150f, -115f), new Vector2(200f, 64f),
                        new Color(0f, 0f, 0f, 0.45f), LagoonUI.White, Skip, new Vector2(1f, 1f));

        // story card (bottom right)
        RectTransform card = LagoonUI.Rect("StoryCard", root, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                                           new Vector2(-70f, 80f), new Vector2(900f, 300f));
        LagoonUI.AddImage(card.gameObject, LagoonUI.Deep, LagoonUI.Card).raycastTarget = false;
        storyCard = card.gameObject;

        RectTransform speaker = LagoonUI.Rect("Speaker", card, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                                              new Vector2(40f, -24f), new Vector2(600f, 44f));
        LagoonUI.Label(speaker, "GUARDIAN ANGEL", 26, LagoonUI.Gold, TextAnchor.MiddleLeft);

        RectTransform body = LagoonUI.Rect("Body", card, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                                           new Vector2(40f, -76f), new Vector2(820f, 170f));
        pageText = LagoonUI.Label(body, "", 31, LagoonUI.White, TextAnchor.UpperLeft, FontStyle.Normal);
        pageText.lineSpacing = 1.2f;

        RectTransform dots = LagoonUI.Rect("Dots", card, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                                           new Vector2(40f, 22f), new Vector2(300f, 40f));
        dotsText = LagoonUI.Label(dots, "", 24, LagoonUI.Mint, TextAnchor.MiddleLeft);

        RectTransform hint = LagoonUI.Rect("NextHint", card, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                                           new Vector2(-36f, 22f), new Vector2(360f, 40f));
        LagoonUI.Label(hint, "click / space  ▶", 24, LagoonUI.Sky, TextAnchor.MiddleRight, FontStyle.Italic);
        nextHint = hint.gameObject;
        nextHint.SetActive(false);

        // mission card (centre), shown after the story
        RectTransform mission = LagoonUI.Rect("MissionCard", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                              new Vector2(0f, -40f), new Vector2(1060f, 700f));
        LagoonUI.AddImage(mission.gameObject, LagoonUI.DeepSolid, LagoonUI.Card);
        missionCard = mission.gameObject;

        RectTransform mt = LagoonUI.Rect("MissionTitle", mission, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                                         new Vector2(0f, -36f), new Vector2(980f, 64f));
        LagoonUI.Label(mt, "YOUR MISSION", 46, LagoonUI.Gold);

        RectTransform ml = LagoonUI.Rect("MissionList", mission, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                                         new Vector2(0f, -125f), new Vector2(900f, 300f));
        Text list = LagoonUI.Label(ml, missionText, 32, LagoonUI.White, TextAnchor.UpperLeft, FontStyle.Normal);
        list.lineSpacing = 1.35f;

        RectTransform ctrl = LagoonUI.Rect("Controls", mission, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                                           new Vector2(0f, 190f), new Vector2(940f, 60f));
        LagoonUI.AddImage(ctrl.gameObject, new Color(1f, 1f, 1f, 0.08f), LagoonUI.Pill);
        LagoonUI.Label(ctrl, controlsText, 26, LagoonUI.Sky);

        LagoonUI.Button(mission, "START LEVEL 3", new Vector2(0f, 76f), new Vector2(420f, 92f),
                        LagoonUI.Teal, LagoonUI.White, StartLevel, new Vector2(0.5f, 0f));
        missionCard.SetActive(false);

        // lightning flash and the full-screen fader on top
        RectTransform fl = LagoonUI.Stretch("LightningFlash", root);
        flash = LagoonUI.AddImage(fl.gameObject, Color.clear);
        flash.raycastTarget = false;

        RectTransform fade = LagoonUI.Stretch("Fader", root);
        Image fi = LagoonUI.AddImage(fade.gameObject, Color.black);
        fi.raycastTarget = false;
        fader = fade.gameObject.AddComponent<CanvasGroup>();
        fader.blocksRaycasts = false;
        fader.alpha = 1f;
    }

    private IEnumerator Fade(float from, float to, float seconds)
    {
        float e = 0f;
        while (e < seconds)
        {
            e += Time.deltaTime;
            fader.alpha = Mathf.Lerp(from, to, e / seconds);
            yield return null;
        }
        fader.alpha = to;
    }

    private IEnumerator PopIn(Transform t)
    {
        float e = 0f;
        while (e < 0.35f)
        {
            e += Time.deltaTime;
            float k = e / 0.35f;
            t.localScale = Vector3.one * (Mathf.Lerp(0.7f, 1f, k) + Mathf.Sin(k * Mathf.PI) * 0.06f);
            yield return null;
        }
        t.localScale = Vector3.one;
    }
}
