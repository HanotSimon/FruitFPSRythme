using UnityEngine;

/// <summary>
/// Aperçu des cercles dans les options : le vrai dessin du jeu (<see cref="BeatUI"/>), nourri par de faux beats.
/// Ce qu'on règle est donc exactement ce qu'on verra en jouant.
/// </summary>
public class CirclePreview : MonoBehaviour
{
    const float TargetRadius = 46f;
    const float PerfectWindow = 0.12f;      // celles d'une map en Normal
    const float GoodWindow = 0.22f;

    /// <summary>Rayon d'un cercle à sa naissance.</summary>
    public float startRadius = 190f;
    /// <summary>Secondes entre deux faux beats.</summary>
    public float gap = 0.75f;
    /// <summary>L'action montrée (null : elles passent chacune leur tour).</summary>
    public BeatAction? only;
    /// <summary>Faux : la zone de tolérance suit les options.</summary>
    public bool hideTolerance;

    BeatUI view;
    float clock;

    static readonly BeatAction[] Order =
        { BeatAction.Shoot, BeatAction.Shoot, BeatAction.Dash, BeatAction.Shoot, BeatAction.Finisher, BeatAction.Shoot, BeatAction.Dash };

    public static CirclePreview Create(Component parent, float startRadius)
    {
        RectTransform area = NeonUI.NewRect("Aperçu des cercles", parent);
        CirclePreview preview = area.gameObject.AddComponent<CirclePreview>();
        preview.startRadius = startRadius;
        preview.view = NeonGraphic.Create<BeatUI>("Cercles", area);
        preview.view.targetRadius = TargetRadius;
        return preview;
    }

    void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        clock += dt;

        SettingsData settings = GameSettings.Current;
        float approach = Mathf.Clamp(settings.approachTime, 0.4f, 5f);
        view.clock = clock;
        view.showTolerance = settings.showTolerance && !hideTolerance;
        view.goodOuter = RadiusAt(GoodWindow, approach);
        view.goodInner = RadiusAt(-GoodWindow, approach);
        view.perfectOuter = RadiusAt(PerfectWindow, approach);
        view.perfectInner = RadiusAt(-PerfectWindow, approach);

        int next = Mathf.CeilToInt(clock / gap);
        float sinceBeat = clock - (next - 1) * gap;
        view.pulse = Mathf.Clamp01(1f - sinceBeat / 0.3f);

        view.circleCount = 0;
        for (int i = 0; i < 6; i++)
        {
            float left = (next + i) * gap - clock;
            if (left > approach)
                break;

            float near = 1f - left / approach;
            float focus = i == 0 ? 1f : i == 1 ? 0.6f : i == 2 ? 0.42f : 0.28f;
            view.circles[view.circleCount++] = new BeatCircle
            {
                action = only ?? Order[(next + i) % Order.Length],
                radius = RadiusAt(left, approach),
                focus = focus,
                alpha = Mathf.Lerp(0.12f, 1f, focus) * Mathf.SmoothStep(0f, 1f, near / 0.22f),
                heat = left <= PerfectWindow ? 1f : 0f,
                shares = 1
            };
        }

        view.Redraw();
    }

    // La même formule que BeatmapRenderer.RadiusAt.
    float RadiusAt(float timeLeft, float approach)
    {
        if (timeLeft >= 0f)
            return TargetRadius + timeLeft * (startRadius - TargetRadius) / approach;
        return TargetRadius + 24f * Mathf.Max(-1f, timeLeft / GoodWindow);
    }
}

/// <summary>Un cercle immobile, pour voir la couleur et la forme d'une action.</summary>
public class CircleSample : MonoBehaviour
{
    BeatUI view;
    BeatAction action;

    public static CircleSample Create(Component parent, BeatAction action, float size = 1f)
    {
        RectTransform area = NeonUI.NewRect("Cercle " + action.Label(), parent);
        CircleSample sample = area.gameObject.AddComponent<CircleSample>();
        sample.action = action;
        sample.view = NeonGraphic.Create<BeatUI>("Cercle", area);
        sample.view.showTolerance = false;
        sample.view.targetRadius = 20f;
        sample.view.transform.localScale = Vector3.one * size;
        return sample;
    }

    void Update()
    {
        view.clock += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        view.circles[0] = new BeatCircle
        {
            action = action, radius = 40f, endRadius = 56f, focus = 0.9f, alpha = 1f, shares = 1
        };
        view.circleCount = 1;
        view.Redraw();
    }
}
