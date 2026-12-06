using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.UI;

public class BeatmapRenderer : MonoBehaviour
{
    public static BeatmapRenderer Instance;

    public GameObject beatShootPrefab;
    public GameObject beatDashPrefab;
    public GameObject beatFinisherPrefab;

    public RectTransform container;
    public RectTransform hitLine;
    public float pixelsPerSecond = 400f;

    public float spawnWindow = 2f;

    public Image goodWindowIndicator;
    public Image perfectWindowIndicator;

    [Header("Options")]
    [Tooltip("Affiche les zones de tolérance good (vert) et perfect (or) sur la lane. Modifiable en Play.")]
    public bool showTolerance = true;
    private bool toleranceShown = true;

    // Constantes (et non champs sérialisés) : les valeurs de l'Inspector/scène ne peuvent
    // pas écraser le style. La lane est toujours centrée sur l'écran, au niveau du crosshair.
    private const float laneHeight = 80f;
    private const float beatSize = 44f;

    // Le beat grossit en approchant du centre
    private const float farScale = 0.8f;
    private const float nearScale = 1.35f;

    // Distance (px) au centre à laquelle un beat disparaît, pour que les beats
    // venant de gauche et de droite ne se touchent pas.
    private const float vanishDistance = 38f;
    private const float fadeLength = 45f;

    private int nextSpawnIndex = 0;
    private List<GameObject> toDestroy = new List<GameObject>();
    private Coroutine punchRoutine;

    private void Awake()
    {
        Instance = this;
        StyleLane();
        ApplyToleranceVisibility();
    }

    void ApplyToleranceVisibility()
    {
        toleranceShown = showTolerance;

        if (goodWindowIndicator != null)
            goodWindowIndicator.enabled = showTolerance;

        if (perfectWindowIndicator != null)
            perfectWindowIndicator.enabled = showTolerance;
    }

    private void Update()
    {
        if (showTolerance != toleranceShown)
            ApplyToleranceVisibility();

        var beatmap = RhythmManager.Instance.beatmap;
        double songTime = RhythmManager.Instance.GetSongTime();

        if (beatmap == null) return;

        SpawnUpcoming(beatmap, songTime);
        MoveAndCleanBeats(beatmap, songTime);
    }

    // ---------- Style de la lane ----------

    void StyleLane()
    {
        // Fond de la lane (le container lui-même, dessiné sous les beats)
        container.anchoredPosition = Vector2.zero;
        container.sizeDelta = new Vector2(container.sizeDelta.x, laneHeight);

        Image background = container.GetComponent<Image>();
        if (background == null)
            background = container.gameObject.AddComponent<Image>();

        background.sprite = UIStyle.Rounded;
        background.type = Image.Type.Sliced;
        background.color = UIStyle.LaneBackground;
        background.raycastTarget = false;

        // Fenêtres de tolérance : déplacées dans le container, placées derrière les beats
        // (perfect ajouté en premier pour qu'il soit au-dessus de good)
        StyleWindow(perfectWindowIndicator, new Color(UIStyle.Perfect.r, UIStyle.Perfect.g, UIStyle.Perfect.b, 0.55f));
        StyleWindow(goodWindowIndicator, new Color(UIStyle.Good.r, UIStyle.Good.g, UIStyle.Good.b, 0.3f));

        // Ligne de hit : fine, lumineuse
        if (hitLine != null)
        {
            hitLine.SetParent(container, false);
            hitLine.anchoredPosition = Vector2.zero;
            hitLine.sizeDelta = new Vector2(3f, laneHeight + 16f);

            Image lineImg = hitLine.GetComponent<Image>();
            if (lineImg != null)
            {
                lineImg.color = new Color(1f, 1f, 1f, 0.7f);
                lineImg.raycastTarget = false;
            }

            hitLine.SetSiblingIndex(2);
        }
    }

    void StyleWindow(Image img, Color color)
    {
        if (img == null) return;

        RectTransform rt = img.rectTransform;
        rt.SetParent(container, false);
        rt.SetAsFirstSibling();
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(rt.sizeDelta.x, laneHeight);

        img.sprite = UIStyle.Rounded;
        img.type = Image.Type.Sliced;
        img.color = color;
        img.raycastTarget = false;
    }

    // ---------- Beats ----------

    void SpawnUpcoming(BeatmapData beatmap, double songTime)
    {
        while (nextSpawnIndex < beatmap.beatEvents.Count)
        {
            BeatEvent beat = beatmap.beatEvents[nextSpawnIndex];

            if (beat.time - songTime > spawnWindow)
                break;

            if (beat.time - songTime < -1f)
            {
                nextSpawnIndex++;
                continue;
            }

            CreateBeatPair(beat, nextSpawnIndex);
            nextSpawnIndex++;
        }
    }

    void CreateBeatPair(BeatEvent beat, int index)
    {
        CreateBeatUI(beat, true, index);
        CreateBeatUI(beat, false, index);
    }

    void CreateBeatUI(BeatEvent beat, bool fromLeft, int index)
    {
        GameObject obj = beat.action switch
        {
            BeatAction.Shoot => Instantiate(beatShootPrefab, container),
            BeatAction.Dash => Instantiate(beatDashPrefab, container),
            BeatAction.Finisher => Instantiate(beatFinisherPrefab, container),
            _ => Instantiate(beatShootPrefab, container)
        };

        BeatUI ui = obj.GetComponent<BeatUI>();
        RectTransform rt = obj.GetComponent<RectTransform>();

        ui.beatTime = beat.time;
        ui.action = beat.action;
        ui.beatIndex = index;
        ui.fromLeft = fromLeft;

        rt.anchoredPosition = new Vector2(
            fromLeft ? -spawnWindow * pixelsPerSecond
                     : spawnWindow * pixelsPerSecond,
            0
        );

        rt.localScale = new Vector3(
            fromLeft ? 1 : -1,
            1,
            1
        );

        rt.sizeDelta = new Vector2(beatSize, beatSize);

        // Apparence : disque coloré par action
        Image img = obj.GetComponent<Image>();
        if (img != null)
        {
            img.sprite = UIStyle.Circle;
            img.type = Image.Type.Simple;
            img.color = UIStyle.ColorFor(beat.action);
            img.raycastTarget = false;
        }
    }

    void MoveAndCleanBeats(BeatmapData beatmap, double songTime)
    {
        toDestroy.Clear();

        foreach (Transform child in container)
        {
            BeatUI ui = child.GetComponent<BeatUI>();
            if (ui == null) continue;

            RectTransform rt = child.GetComponent<RectTransform>();
            float timeToBeat = ui.beatTime - (float)songTime;

            float direction = ui.fromLeft ? 1f : -1f;
            rt.anchoredPosition = new Vector2(direction * timeToBeat * pixelsPerSecond, 0);

            // Le beat grossit en approchant du centre (le signe X gère le miroir de droite)
            float k = Mathf.Clamp01(timeToBeat / spawnWindow);
            float scale = Mathf.Lerp(nearScale, farScale, k);
            rt.localScale = new Vector3(direction * scale, scale, 1f);

            // Distance restante avant le centre (en px, négative si le beat l'a dépassé)
            float distance = timeToBeat * pixelsPerSecond;

            // Léger fondu juste avant de disparaître
            Image img = child.GetComponent<Image>();
            if (img != null)
            {
                Color c = img.color;
                c.a = Mathf.Lerp(0.35f, 1f, Mathf.InverseLerp(vanishDistance, vanishDistance + fadeLength, distance));
                img.color = c;
            }

            // Le beat disparaît un peu avant le centre, touché ou non
            if (distance <= vanishDistance && ui.TryMarkDestroyed())
                toDestroy.Add(child.gameObject);
        }

        foreach (var go in toDestroy)
            Destroy(go);
    }

    public void OnPlayerHit(float hitThreshold)
    {
        var rhythm = RhythmManager.Instance;
        int targetIndex = rhythm.nextBeatIndex;
        toDestroy.Clear();

        foreach (Transform child in container)
        {
            BeatUI ui = child.GetComponent<BeatUI>();
            if (ui == null) continue;

            if (ui.beatIndex == targetIndex && ui.TryMarkDestroyed())
                toDestroy.Add(child.gameObject);
        }

        // L'effet de hit part toujours du centre, même si le beat est déjà passé (hit tardif)
        if (targetIndex < rhythm.beatmap.beatEvents.Count)
            SpawnHitBurst(UIStyle.ColorFor(rhythm.beatmap.beatEvents[targetIndex].action));

        foreach (var go in toDestroy)
            Destroy(go);

        // Ligne de hit qui "pulse"
        if (hitLine != null)
        {
            if (punchRoutine != null) StopCoroutine(punchRoutine);
            punchRoutine = StartCoroutine(PunchRoutine());
        }
    }

    // ---------- Effets ----------

    void SpawnHitBurst(Color color)
    {
        var go = new GameObject("HitBurst", typeof(RectTransform), typeof(Image));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(container, false);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(beatSize, beatSize);

        Image img = go.GetComponent<Image>();
        img.sprite = UIStyle.Circle;
        img.color = color;
        img.raycastTarget = false;

        StartCoroutine(BurstRoutine(rt, img, color));
    }

    IEnumerator BurstRoutine(RectTransform rt, Image img, Color color)
    {
        const float duration = 0.3f;
        float t = 0f;

        while (t < duration)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duration);
            float ease = 1f - (1f - k) * (1f - k);

            rt.localScale = Vector3.one * Mathf.Lerp(1f, 3.2f, ease);
            img.color = new Color(color.r, color.g, color.b, Mathf.Lerp(0.9f, 0f, k));
            yield return null;
        }

        Destroy(rt.gameObject);
    }

    IEnumerator PunchRoutine()
    {
        const float duration = 0.15f;
        float t = 0f;

        while (t < duration)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duration);
            float scale = Mathf.Lerp(1.8f, 1f, 1f - (1f - k) * (1f - k));
            hitLine.localScale = new Vector3(scale, 1f, 1f);
            yield return null;
        }

        hitLine.localScale = Vector3.one;
        punchRoutine = null;
    }

    public void UpdateWindowIndicators()
    {
        var beatmap = RhythmManager.Instance.beatmap;
        if (beatmap == null) return;

        float goodWidth = (float)beatmap.goodWindow * pixelsPerSecond * 2f;
        float perfectWidth = (float)beatmap.perfectWindow * pixelsPerSecond * 2f;

        if (goodWindowIndicator)
            goodWindowIndicator.rectTransform.sizeDelta =
                new Vector2(goodWidth, goodWindowIndicator.rectTransform.sizeDelta.y);

        if (perfectWindowIndicator)
            perfectWindowIndicator.rectTransform.sizeDelta =
                new Vector2(perfectWidth, perfectWindowIndicator.rectTransform.sizeDelta.y);
    }
}
