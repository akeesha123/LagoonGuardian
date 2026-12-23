using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Drag-and-drop sorting screen used at the end of Level 3 (3 bins) and Level 4 (4 bins).
/// Every drop gives instant feedback and a short recycling tip, so the player learns while sorting.
/// Built fully at runtime: call Create(...) then Open(...).
/// </summary>
public class WasteSortingPanel : MonoBehaviour
{
    [Serializable]
    public class BinStyle
    {
        public WasteCategory category;
        public Sprite binSprite;
        public Sprite itemSprite;
    }

    public int correctMarks = 5;
    public int wrongMarks = 5;

    public int CorrectCount { get; private set; }
    public int WrongCount { get; private set; }

    private Canvas canvas;
    private RectTransform itemsArea;
    private Text feedbackText;
    private Text counterText;
    private readonly Dictionary<WasteCategory, RectTransform> binRects = new Dictionary<WasteCategory, RectTransform>();
    private readonly Dictionary<WasteCategory, BinStyle> styles = new Dictionary<WasteCategory, BinStyle>();
    private readonly List<GameObject> cards = new List<GameObject>();
    private int remaining;
    private Action onFinished;
    private Action<int> onMarksChanged;
    private AudioSource audioSource;
    private AudioClip correctClip;
    private AudioClip wrongClip;
    private Coroutine feedbackRoutine;

    // ---------- Category info ----------

    public static string DisplayName(WasteCategory c)
    {
        switch (c)
        {
            case WasteCategory.Plastic: return "PLASTIC";
            case WasteCategory.Metal: return "METAL";
            default: return "GENERAL";
        }
    }

    public static Color BinColor(WasteCategory c)
    {
        switch (c)
        {
            case WasteCategory.Plastic: return new Color(0.86f, 0.27f, 0.27f, 1f); // red bin, same as Level 2
            case WasteCategory.Metal: return new Color(0.94f, 0.66f, 0.16f, 1f);
            default: return new Color(0.39f, 0.60f, 0.25f, 1f);
        }
    }

    public static string Tip(WasteCategory c)
    {
        switch (c)
        {
            case WasteCategory.Plastic: return "Plastic can take 450 years to break down. Recycled bottles become new bottles and clothes!";
            case WasteCategory.Metal: return "Cans can be recycled forever, and recycling one saves enough energy to run a TV for 3 hours!";
            default: return "General waste goes to safe disposal, so it never washes back into the lagoon.";
        }
    }

    /// <summary>Guesses the category from the rubbish object's name or tag (same rules as Level 2).</summary>
    public static WasteCategory Classify(GameObject obj)
    {
        string n = obj.name.ToLowerInvariant();
        string t = obj.tag.ToLowerInvariant();
        if (n.Contains("plastic") || n.Contains("bottle") || t.Contains("plastic")) return WasteCategory.Plastic;
        if (n.Contains("metal") || n.Contains("can") || n.Contains("tin") || n.Contains("wire") || t.Contains("metal")) return WasteCategory.Metal;
        return WasteCategory.General;
    }

    // ---------- Build ----------

    public static WasteSortingPanel Create(Canvas parentCanvas, IList<BinStyle> bins, AudioClip correct, AudioClip wrong)
    {
        RectTransform root = LagoonUI.Stretch("WasteSortingPanel", parentCanvas.transform);
        WasteSortingPanel panel = root.gameObject.AddComponent<WasteSortingPanel>();
        panel.canvas = parentCanvas;
        panel.correctClip = correct;
        panel.wrongClip = wrong;
        panel.audioSource = root.gameObject.AddComponent<AudioSource>();
        panel.audioSource.playOnAwake = false;
        panel.audioSource.spatialBlend = 0f;
        panel.Build(bins);
        root.gameObject.SetActive(false);
        return panel;
    }

    private void Build(IList<BinStyle> bins)
    {
        LagoonUI.AddImage(gameObject, new Color(0.02f, 0.07f, 0.10f, 0.86f));

        RectTransform card = LagoonUI.Rect("Card", transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                           new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500f, 880f));
        LagoonUI.AddImage(card.gameObject, LagoonUI.DeepSolid, LagoonUI.Card);

        RectTransform title = LagoonUI.Rect("Title", card, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                                            new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(1300f, 60f));
        LagoonUI.Label(title, "RECYCLING STATION  ·  SORT THE RUBBISH", 40, LagoonUI.Gold);

        RectTransform sub = LagoonUI.Rect("Subtitle", card, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                                          new Vector2(0.5f, 1f), new Vector2(0f, -92f), new Vector2(1300f, 40f));
        counterText = LagoonUI.Label(sub, "", 24, LagoonUI.Mint, TextAnchor.MiddleCenter, FontStyle.Normal);

        // area that holds the draggable rubbish cards
        itemsArea = LagoonUI.Rect("Items", card, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                                  new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(1400f, 280f));
        LagoonUI.AddImage(itemsArea.gameObject, new Color(1f, 1f, 1f, 0.05f), LagoonUI.Card);

        // bins along the bottom
        float binW = 300f, gap = 40f;
        float total = bins.Count * binW + (bins.Count - 1) * gap;
        for (int i = 0; i < bins.Count; i++)
        {
            BinStyle s = bins[i];
            styles[s.category] = s;
            float x = -total * 0.5f + binW * 0.5f + i * (binW + gap);
            RectTransform bin = LagoonUI.Rect("Bin_" + s.category, card, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                                              new Vector2(0.5f, 0f), new Vector2(x, 40f), new Vector2(binW, 300f));
            LagoonUI.AddImage(bin.gameObject, new Color(BinColor(s.category).r, BinColor(s.category).g, BinColor(s.category).b, 0.22f), LagoonUI.Card);

            RectTransform icon = LagoonUI.Rect("Icon", bin, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                               new Vector2(0.5f, 0.5f), new Vector2(0f, 24f), new Vector2(190f, 190f));
            Image iconImg = icon.gameObject.AddComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
            if (s.binSprite != null) iconImg.sprite = s.binSprite;
            else { iconImg.sprite = LagoonUI.Card; iconImg.type = Image.Type.Sliced; iconImg.color = BinColor(s.category); }

            RectTransform lbl = LagoonUI.Rect("Name", bin, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                                              new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(binW, 50f));
            LagoonUI.Label(lbl, DisplayName(s.category), 30, LagoonUI.White);
            binRects[s.category] = bin;
        }

        RectTransform fb = LagoonUI.Rect("Feedback", card, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                                         new Vector2(0.5f, 0f), new Vector2(0f, 360f), new Vector2(1400f, 64f));
        feedbackText = LagoonUI.Label(fb, "Drag each item into the correct bin.", 24, LagoonUI.Sky, TextAnchor.MiddleCenter, FontStyle.Italic);
    }

    // ---------- Open / sort ----------

    public void Open(IList<WasteCategory> items, Action<int> marksChanged, Action finished)
    {
        foreach (GameObject c in cards) if (c != null) Destroy(c);
        cards.Clear();
        CorrectCount = 0;
        WrongCount = 0;
        onFinished = finished;
        onMarksChanged = marksChanged;
        remaining = items.Count;

        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // lay the cards out in up to 2 rows inside the items area
        int perRow = Mathf.Max(1, Mathf.CeilToInt(items.Count / 2f));
        perRow = Mathf.Min(perRow, 12);
        int rows = Mathf.CeilToInt(items.Count / (float)perRow);
        float cardSize = Mathf.Min(120f, 1340f / perRow - 12f, 260f / Mathf.Max(1, rows) - 14f);
        for (int i = 0; i < items.Count; i++)
        {
            int row = i / perRow;
            int col = i % perRow;
            int inRow = Mathf.Min(perRow, items.Count - row * perRow);
            float x = (col - (inRow - 1) * 0.5f) * (cardSize + 12f);
            float y = ((rows - 1) * 0.5f - row) * (cardSize + 14f);
            cards.Add(CreateCard(items[i], new Vector2(x, y), cardSize));
        }
        UpdateCounter();
    }

    private GameObject CreateCard(WasteCategory category, Vector2 pos, float size)
    {
        RectTransform rt = LagoonUI.Rect("Rubbish_" + category, itemsArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                         new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
        LagoonUI.AddImage(rt.gameObject, new Color(1f, 1f, 1f, 0.92f), LagoonUI.Card);

        RectTransform icon = LagoonUI.Stretch("Icon", rt, 12f);
        Image img = icon.gameObject.AddComponent<Image>();
        img.preserveAspect = true;
        img.raycastTarget = false;
        BinStyle s;
        if (styles.TryGetValue(category, out s) && s.itemSprite != null) img.sprite = s.itemSprite;
        else
        {
            img.sprite = LagoonUI.Circle;
            img.color = BinColor(category);
        }

        DragCard drag = rt.gameObject.AddComponent<DragCard>();
        drag.Init(this, category);
        return rt.gameObject;
    }

    private WasteCategory? BinAt(Vector2 screenPos)
    {
        foreach (KeyValuePair<WasteCategory, RectTransform> kv in binRects)
        {
            if (RectTransformUtility.RectangleContainsScreenPoint(kv.Value, screenPos, null)) return kv.Key;
        }
        return null;
    }

    private bool TryDrop(DragCard card, Vector2 screenPos)
    {
        WasteCategory? bin = BinAt(screenPos);
        if (!bin.HasValue) return false;

        bool right = bin.Value == card.Category;
        if (right)
        {
            CorrectCount++;
            onMarksChanged?.Invoke(correctMarks);
            ShowFeedback("Correct!  " + Tip(card.Category), new Color(0.55f, 0.95f, 0.62f, 1f));
            Play(correctClip);
        }
        else
        {
            WrongCount++;
            onMarksChanged?.Invoke(-wrongMarks);
            ShowFeedback("Oops! That was " + DisplayName(card.Category).ToLowerInvariant() + " waste.  " + Tip(card.Category), LagoonUI.Coral);
            Play(wrongClip);
        }

        StartCoroutine(PulseBin(binRects[bin.Value], right));
        remaining--;
        UpdateCounter();
        if (remaining <= 0) StartCoroutine(FinishSoon());
        return true;
    }

    private IEnumerator FinishSoon()
    {
        yield return new WaitForSeconds(1.4f);
        gameObject.SetActive(false);
        onFinished?.Invoke();
    }

    private IEnumerator PulseBin(RectTransform bin, bool right)
    {
        Image img = bin.GetComponent<Image>();
        Color baseColor = img.color;
        Color flash = right ? new Color(0.3f, 0.95f, 0.5f, 0.55f) : new Color(0.95f, 0.3f, 0.3f, 0.55f);
        float t = 0f;
        while (t < 0.45f)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Sin(t / 0.45f * Mathf.PI);
            bin.localScale = Vector3.one * (1f + 0.06f * k);
            img.color = Color.Lerp(baseColor, flash, k);
            yield return null;
        }
        bin.localScale = Vector3.one;
        img.color = baseColor;
    }

    private void UpdateCounter()
    {
        if (counterText != null)
            counterText.text = remaining > 0
                ? "Items left: " + remaining + "     Correct: " + CorrectCount + "     Wrong: " + WrongCount
                : "All sorted!  Correct: " + CorrectCount + "   Wrong: " + WrongCount;
    }

    private void ShowFeedback(string msg, Color color)
    {
        if (feedbackRoutine != null) StopCoroutine(feedbackRoutine);
        feedbackRoutine = StartCoroutine(FeedbackRoutine(msg, color));
    }

    private IEnumerator FeedbackRoutine(string msg, Color color)
    {
        feedbackText.text = msg;
        feedbackText.color = color;
        feedbackText.transform.localScale = Vector3.one * 1.08f;
        float t = 0f;
        while (t < 0.2f)
        {
            t += Time.unscaledDeltaTime;
            feedbackText.transform.localScale = Vector3.one * Mathf.Lerp(1.08f, 1f, t / 0.2f);
            yield return null;
        }
    }

    private void Play(AudioClip clip)
    {
        if (clip != null && audioSource != null) audioSource.PlayOneShot(clip);
    }

    // ---------- Draggable card ----------

    private class DragCard : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public WasteCategory Category { get; private set; }
        private WasteSortingPanel owner;
        private RectTransform rt;
        private Vector2 startPos;
        private Transform startParent;
        private bool done;

        public void Init(WasteSortingPanel panel, WasteCategory cat)
        {
            owner = panel;
            Category = cat;
            rt = (RectTransform)transform;
        }

        public void OnBeginDrag(PointerEventData e)
        {
            if (done) return;
            startPos = rt.anchoredPosition;
            startParent = rt.parent;
            rt.SetParent(owner.transform, true); // draw on top of everything while dragging
            rt.localScale = Vector3.one * 1.12f;
        }

        public void OnDrag(PointerEventData e)
        {
            if (done) return;
            rt.anchoredPosition += e.delta / owner.canvas.scaleFactor;
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (done) return;
            rt.localScale = Vector3.one;
            if (owner.TryDrop(this, e.position))
            {
                done = true;
                gameObject.SetActive(false);
            }
            else
            {
                rt.SetParent(startParent, true);
                rt.anchoredPosition = startPos;
            }
        }
    }
}
