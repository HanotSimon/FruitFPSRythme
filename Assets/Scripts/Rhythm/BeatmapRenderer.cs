using System;
using TMPro;
using UnityEngine;

/// <summary>
/// Montre les beats : un cercle par beat, qui se referme sur le viseur et touche l'anneau cible pile au moment
/// de jouer. Ce script décide quoi montrer, où et avec quelle force ; <see cref="BeatUI"/> le dessine.
/// </summary>
public class BeatmapRenderer : MonoBehaviour
{
    public static BeatmapRenderer Instance;

    [Header("Cercles (en px sur un écran 1920×1080)")]
    [Tooltip("Rayon de l'anneau cible. Un cercle le touche exactement sur son beat.")]
    [SerializeField] private float targetRadius = 46f;
    [Tooltip("Rayon d'un cercle qui vient d'apparaître. Sa durée de vie se règle dans les Options du jeu.")]
    [SerializeField] private float startRadius = 300f;
    [Tooltip("Une fois le beat passé, un cercle encore rattrapable se resserre de cette distance.")]
    [SerializeField] private float lateDepth = 14f;
    [Tooltip("Épaisseur du prochain cercle.")]
    [SerializeField] private float circleWidth = 5f;

    [Header("Lisibilité")]
    [Tooltip("Nombre de cercles visibles en même temps.")]
    [Range(1, 8)] [SerializeField] private int maxCircles = 6;
    [Tooltip("Force de chaque cercle, du prochain beat au plus lointain.")]
    [SerializeField] private float[] focusByRank = { 1f, 0.6f, 0.42f, 0.28f, 0.18f, 0.1f };

    [Header("Scène")]
    [Tooltip("L'ancienne barre horizontale : cachée au lancement. Peut rester vide.")]
    [SerializeField] private RectTransform container;

    // Un beat à peine dépassé reste « le prochain » pendant ce temps, puis laisse la vedette au suivant.
    const float StillNext = 0.05f;
    // En dessous de cet écart, deux cercles se confondraient : ils se partagent le tour.
    const float SameCircle = 7f;

    BeatUI view;
    TextMeshProUGUI holdLabel;
    PopText timingLabel;
    RhythmManager rhythm;

    // Force affichée de chaque beat : elle glisse vers la valeur de son rang au lieu de sauter.
    float[] focus = Array.Empty<float>();
    float presence;
    readonly int[] shown = new int[12];

    /// <summary>Le prochain beat à jouer, et le temps qui en sépare (null s'il n'y en a aucun à l'écran).</summary>
    public BeatEvent NextBeat { get; private set; }
    public float NextBeatIn { get; private set; }

    static float ApproachTime => Mathf.Clamp(GameSettings.Current.approachTime, 0.4f, 5f);

    // ---------- Mise en place ----------

    void Awake()
    {
        Instance = this;
        if (container != null)
            container.gameObject.SetActive(false);
    }

    void Start()
    {
        GameHud hud = GameHud.Create();
        view = hud.Circles;
        view.targetRadius = targetRadius;
        view.circleWidth = circleWidth;

        holdLabel = HudKit.Title("Maintiens", hud.Center, 27f, Color.white);
        HudKit.SetAlpha(holdLabel, 0f);
        timingLabel = new PopText(HudKit.Title("Tôt ou tard", hud.Center, 25f, NeonStyle.TextDim));

        rhythm = RhythmManager.Instance;
        if (rhythm != null)
        {
            rhythm.BeatJudged += OnBeatJudged;
            rhythm.MissedTiming += OnMissedTiming;
        }

        GameSettings.Changed += ApplySettings;
        ApplySettings();
    }

    void OnDestroy()
    {
        if (rhythm != null)
        {
            rhythm.BeatJudged -= OnBeatJudged;
            rhythm.MissedTiming -= OnMissedTiming;
        }
        GameSettings.Changed -= ApplySettings;

        if (Instance == this)
            Instance = null;
    }

    void ApplySettings()
    {
        if (view != null)
            holdLabel.text = "MAINTIENS " + GameInput.NameOf(GameAction.Hold).ToUpperInvariant();

        UpdateWindowIndicators();
    }

    /// <summary>Nouvelle musique ou nouveaux réglages : recalcule les zones good et perfect.</summary>
    public void UpdateWindowIndicators()
    {
        if (rhythm == null || rhythm.beatmap == null || view == null)
            return;

        if (focus.Length != rhythm.Beats.Count)
            focus = new float[rhythm.Beats.Count];
        Array.Clear(focus, 0, focus.Length);

        BeatmapData map = rhythm.beatmap;
        view.showTolerance = GameSettings.Current.showTolerance;
        view.holdPerfect = rhythm.HoldPerfectShare;
        view.holdGood = rhythm.HoldGoodShare;
        view.goodOuter = RadiusAt(map.goodWindow);
        view.goodInner = RadiusAt(-map.goodWindow);
        view.perfectOuter = RadiusAt(map.perfectWindow);
        view.perfectInner = RadiusAt(-map.perfectWindow);
    }

    /// <summary>
    /// Rayon d'un cercle selon le temps qui le sépare de son beat (négatif : le beat est passé).
    /// Les zones de tolérance passent par la même formule : un cercle est dans la zone si, et seulement si,
    /// jouer à cet instant donnerait ce résultat.
    /// </summary>
    public float RadiusAt(float timeLeft)
    {
        if (timeLeft >= 0f)
            return targetRadius + timeLeft * (startRadius - targetRadius) / ApproachTime;

        return targetRadius + lateDepth * Mathf.Max(-1f, timeLeft / Mathf.Max(0.01f, rhythm.beatmap.goodWindow));
    }

    /// <summary>Secondes avant le prochain beat de cette action (énorme s'il n'y en a pas dans les prochaines secondes).</summary>
    public float TimeUntil(BeatAction action)
    {
        const float horizon = 4f;
        if (rhythm == null)
            return float.MaxValue;

        double time = rhythm.GetSongTime();
        for (int i = rhythm.nextBeatIndex; i < rhythm.Beats.Count; i++)
        {
            float left = (float)(rhythm.Beats[i].time - time);
            if (left > horizon)
                break;
            if (rhythm.Beats[i].action == action && !rhythm.IsJudged(i))
                return left;
        }

        return float.MaxValue;
    }

    // ---------- Chaque image ----------

    // Après RhythmManager.Update : les cercles suivent l'horloge de cette image, pas celle de la précédente.
    void LateUpdate()
    {
        if (rhythm != null && view != null)
            Show(rhythm.GetSongTime(), Mathf.Min(Time.unscaledDeltaTime, 0.05f));
    }

    void Show(double time, float dt)
    {
        CollectBeats(time, dt);

        presence = Mathf.MoveTowards(presence, view.circleCount > 0 ? 1f : 0f, dt * 3f);
        view.presence = presence;
        view.pulse = rhythm.BeatPulse;
        view.clock += dt;
        view.bursts.Tick(dt);
        view.Redraw();

        PlaceHoldLabel(dt);
        timingLabel.Tick(dt);
    }

    void CollectBeats(double time, float dt)
    {
        view.circleCount = 0;
        NextBeat = null;

        if (focus.Length != rhythm.Beats.Count)
            return;

        float approach = ApproachTime;
        int rank = 0;
        int count = 0;

        for (int i = rhythm.nextBeatIndex; i < rhythm.Beats.Count && count < shown.Length && rank < maxCircles; i++)
        {
            BeatEvent beat = rhythm.Beats[i];
            float left = (float)(beat.time - time);
            if (left > approach)
                break;
            if (rhythm.IsJudged(i))
                continue;

            bool current = left > -StillNext || beat.IsHold;
            if (current && NextBeat == null)
            {
                NextBeat = beat;
                NextBeatIn = left;
            }

            float target = focusByRank[Mathf.Min(rank, focusByRank.Length - 1)];
            focus[i] = focus[i] <= 0f ? target : Mathf.MoveTowards(focus[i], target, dt * 5f);
            if (current)
                rank++;

            shown[count] = i;
            view.circles[count] = Describe(beat, i, left, approach);
            count++;
        }

        ShareSameCircles(count);
        view.circleCount = count;
    }

    BeatCircle Describe(BeatEvent beat, int index, float left, float approach)
    {
        BeatmapData map = rhythm.beatmap;

        BeatCircle circle = new BeatCircle
        {
            action = beat.action,
            radius = RadiusAt(left),
            focus = focus[index],
            shares = 1
        };

        // Il naît transparent, puis s'affirme en approchant.
        float near = 1f - Mathf.Clamp01(left / approach);
        circle.alpha = Mathf.Lerp(0.12f, 1f, circle.focus) * Mathf.SmoothStep(0f, 1f, near / 0.22f) * Mathf.Lerp(0.65f, 1f, near);

        if (beat.IsHold)
        {
            DescribeHold(beat, index, left, ref circle);
            return circle;
        }

        // Beat dépassé mais encore rattrapable : il s'efface à mesure que sa chance passe.
        if (left < 0f)
            circle.alpha *= 1f - 0.92f * Mathf.InverseLerp(map.perfectWindow * 0.5f, map.goodWindow, -left);

        // Dans la fenêtre perfect il s'embrase ; s'il y en a plusieurs, c'est le prochain qui brille le plus.
        circle.heat = Mathf.Abs(left) <= map.perfectWindow ? Mathf.Lerp(0.15f, 1f, circle.focus) : 0f;
        return circle;
    }

    void DescribeHold(BeatEvent beat, int index, float left, ref BeatCircle circle)
    {
        circle.started = left <= 0f;
        circle.radius = Mathf.Max(targetRadius, circle.radius);
        circle.endRadius = Mathf.Clamp(RadiusAt(left + beat.duration), circle.radius, startRadius + 40f);
        circle.held = circle.started && HoldAction.Instance != null && HoldAction.Instance.IsActive;
        circle.heldShare = rhythm.HeldTime(index) / Mathf.Max(0.01f, beat.duration);
        circle.heat = circle.started ? (circle.held ? 1f : 0f) : left <= rhythm.beatmap.perfectWindow ? 1f : 0f;
    }

    // Beats simultanés ou presque : au lieu de se cacher, ils prennent chacun une part du cercle.
    void ShareSameCircles(int count)
    {
        for (int i = 0; i < count; i++)
        {
            if (view.circles[i].action.IsHold())
                continue;

            for (int j = 0; j < count; j++)
            {
                if (i == j || view.circles[j].action.IsHold())
                    continue;

                float gap = Mathf.Abs(rhythm.Beats[shown[i]].time - rhythm.Beats[shown[j]].time);
                if (RadiusAt(gap) - targetRadius > SameCircle)
                    continue;

                view.circles[i].shares++;

                // Dash d'abord : ses flèches tombent ainsi à gauche et à droite.
                int mine = Order(view.circles[i].action), other = Order(view.circles[j].action);
                if (other < mine || (other == mine && j < i))
                    view.circles[i].share++;
            }
        }
    }

    static int Order(BeatAction action)
    {
        return action == BeatAction.Dash ? 0 : action == BeatAction.Shoot ? 1 : 2;
    }

    // « MAINTIENS R » : accroché en haut de la bande, il descend avec elle puis reste tant qu'on ne tient pas.
    void PlaceHoldLabel(float dt)
    {
        float alpha = 0f;

        for (int i = 0; i < view.circleCount; i++)
        {
            BeatCircle circle = view.circles[i];
            if (!circle.action.IsHold())
                continue;

            alpha = circle.held ? 0f : circle.alpha;
            holdLabel.rectTransform.anchoredPosition = new Vector2(0f, Mathf.Min(circle.radius, 150f) + 30f);
            holdLabel.color = GameSettings.ColorOf(circle.action);
            break;
        }

        HudKit.SetAlpha(holdLabel, Mathf.MoveTowards(holdLabel.canvasRenderer.GetAlpha(), alpha, dt * 8f));
    }

    // ---------- Résultats ----------

    void OnBeatJudged(BeatEvent beat, BeatResult result)
    {
        float left = (float)(beat.time - rhythm.GetSongTime());
        bool atTarget = beat.IsHold || result == BeatResult.Miss;
        view.bursts.Add(beat.action, result, atTarget ? targetRadius : RadiusAt(left));
    }

    // Hors rythme : un petit mot juste au-dessus des zones, pour corriger le prochain.
    void OnMissedTiming(BeatAction action, bool early)
    {
        timingLabel.Text.text = early ? "TÔT" : "TARD";
        timingLabel.Text.color = Color.Lerp(early ? NeonStyle.Cyan : NeonStyle.Orange, Color.white, 0.25f);
        timingLabel.Show(new Vector2(0f, Mathf.Max(view.goodOuter, 80f) + 22f), Vector2.zero, 0.5f, 1.25f);
    }
}
