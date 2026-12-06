using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.UI;

// Fait défiler les beats vers le centre de la lane et gère les effets de hit.
// L'apparence (couleurs, tailles, sprites) est définie dans la scène et les prefabs :
// ce script ne contient que le comportement.
public class BeatmapRenderer : MonoBehaviour
{
    public static BeatmapRenderer Instance;

    [Header("Prefabs")]
    public GameObject beatShootPrefab;
    public GameObject beatDashPrefab;
    public GameObject beatFinisherPrefab;
    [Tooltip("Anneau qui s'élargit au centre à chaque hit (il prend la couleur du beat touché).")]
    public GameObject hitBurstPrefab;

    [Header("Lane")]
    public RectTransform container;
    public RectTransform hitLine;
    public float pixelsPerSecond = 400f;
    public float spawnWindow = 2f;

    [Header("Tolérance")]
    public Image goodWindowIndicator;
    public Image perfectWindowIndicator;
    [Tooltip("Affiche les zones de tolérance good et perfect sur la lane. Modifiable en Play.")]
    public bool showTolerance = true;

    [Header("Lecture des beats")]
    [Tooltip("Échelle d'un beat qui vient d'apparaître (loin du centre).")]
    public float farScale = 0.8f;
    [Tooltip("Échelle d'un beat arrivé au centre : il grossit en approchant.")]
    public float nearScale = 1.35f;
    [Tooltip("Distance (px) au centre à laquelle un beat disparaît, pour que les beats de gauche et de droite ne se touchent pas.")]
    public float vanishDistance = 38f;
    [Tooltip("Longueur (px) du fondu avant la disparition.")]
    public float fadeLength = 45f;

    private int nextSpawnIndex = 0;
    private List<GameObject> toDestroy = new List<GameObject>();
    private Coroutine punchRoutine;
    private bool toleranceShown = true;

    private void Awake()
    {
        Instance = this;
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
        MoveAndCleanBeats(songTime);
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

    GameObject PrefabFor(BeatAction action)
    {
        switch (action)
        {
            case BeatAction.Dash: return beatDashPrefab;
            case BeatAction.Finisher: return beatFinisherPrefab;
            default: return beatShootPrefab;
        }
    }

    void CreateBeatUI(BeatEvent beat, bool fromLeft, int index)
    {
        GameObject obj = Instantiate(PrefabFor(beat.action), container);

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

    }

    void MoveAndCleanBeats(double songTime)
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

            // Le beat grossit en approchant du centre. Le signe X inverse le sprite
            // d'un côté : les chevrons pointent vers l'extérieur (sens de la fuite).
            float k = Mathf.Clamp01(timeToBeat / spawnWindow);
            float scale = Mathf.Lerp(nearScale, farScale, k);
            rt.localScale = new Vector3(direction * scale, scale, 1f);

            // Distance restante avant le centre (en px, négative si le beat l'a dépassé)
            float distance = timeToBeat * pixelsPerSecond;

            // Léger fondu juste avant de disparaître
            Image img = child.GetComponentInChildren<Image>();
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
            SpawnHitBurst(rhythm.beatmap.beatEvents[targetIndex].action);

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

    Color BeatColor(BeatAction action)
    {
        GameObject prefab = PrefabFor(action);
        Image img = prefab != null ? prefab.GetComponentInChildren<Image>() : null;
        return img != null ? img.color : Color.white;
    }

    void SpawnHitBurst(BeatAction action)
    {
        if (hitBurstPrefab == null) return;

        GameObject go = Instantiate(hitBurstPrefab, container);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = Vector2.zero;

        Image img = go.GetComponent<Image>();
        StartCoroutine(BurstRoutine(rt, img, BeatColor(action)));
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

    // Largeur des zones = fenêtre de la beatmap (x2 pour les deux côtés du centre) en pixels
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
