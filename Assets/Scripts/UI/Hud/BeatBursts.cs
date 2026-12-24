using UnityEngine;

/// <summary>
/// Ce que devient un cercle une fois jugé. Réussi, il éclate vers l'extérieur dans la couleur de son action
/// (double onde, étincelles et éclairs sur un Perfect). Raté, il se brise et tombe.
/// Dessiné par <see cref="BeatUI"/>, avec les cercles.
/// </summary>
public class BeatBursts
{
    struct Burst
    {
        public bool alive;
        public BeatAction action;
        public BeatResult result;
        public float radius;
        public float age;
        public int seed;
    }

    const float PerfectTime = 0.55f;
    const float GoodTime = 0.38f;
    const float MissTime = 0.6f;

    static readonly Color BrokenColor = new Color(0.78f, 0.05f, 0.13f);

    // Une réserve fixe : le plus ancien éclat laisse sa place au nouveau.
    readonly Burst[] bursts = new Burst[10];
    int next;
    int counter;

    public bool Any { get; private set; }

    public void Add(BeatAction action, BeatResult result, float radius)
    {
        bursts[next] = new Burst
        {
            alive = true, action = action, result = result, radius = radius, seed = counter * 101
        };
        next = (next + 1) % bursts.Length;
        counter++;
        Any = true;
    }

    public void Clear()
    {
        for (int i = 0; i < bursts.Length; i++)
            bursts[i].alive = false;
        Any = false;
    }

    public void Tick(float dt)
    {
        Any = false;
        for (int i = 0; i < bursts.Length; i++)
        {
            if (!bursts[i].alive)
                continue;

            bursts[i].age += dt;
            bursts[i].alive = bursts[i].age < Duration(bursts[i].result);
            Any |= bursts[i].alive;
        }
    }

    static float Duration(BeatResult result)
    {
        return result == BeatResult.Perfect ? PerfectTime : result == BeatResult.Good ? GoodTime : MissTime;
    }

    public void Draw(NeonPen pen)
    {
        foreach (Burst burst in bursts)
        {
            if (!burst.alive)
                continue;

            switch (burst.result)
            {
                case BeatResult.Perfect: DrawPerfect(pen, burst); break;
                case BeatResult.Good: DrawGood(pen, burst); break;
                default: DrawBroken(pen, burst); break;
            }
        }

        pen.Alpha = 1f;
        pen.Place(Vector2.zero);
    }

    // ---------- Réussi ----------

    static void DrawGood(NeonPen pen, Burst b)
    {
        Color color = GameSettings.ColorOf(b.action);
        pen.Shadow(0.25f);
        pen.Glow(12f, 0.5f);
        Wave(pen, b, b.age, GoodTime, 58f, 6f, color);
        Sparks(pen, b, GoodTime, 8, 90f, 2.2f, color, color);
    }

    static void DrawPerfect(NeonPen pen, Burst b)
    {
        Color color = GameSettings.ColorOf(b.action);
        Color bright = Color.Lerp(color, Color.white, 0.55f);

        // Flash : très bref, pour ne jamais cacher ce qu'on vise.
        float flash = 1f - b.age / 0.13f;
        if (flash > 0f)
        {
            pen.Alpha = 1f;
            pen.Halo(Vector2.zero, b.radius + 130f, NeonStyle.Fade(bright, 0.55f * flash));
        }

        pen.Shadow(0.25f);
        pen.Glow(18f, 0.7f);
        Wave(pen, b, b.age, 0.42f, 150f, 11f, color);
        Wave(pen, b, b.age - 0.07f, 0.4f, 92f, 6f, bright);

        // Éclairs : ils changent de forme plusieurs fois avant de s'éteindre.
        const float boltTime = 0.24f;
        if (b.age < boltTime)
        {
            int shape = b.seed + Mathf.FloorToInt(b.age / 0.06f) * 17;
            pen.Alpha = 1f - b.age / boltTime * 0.7f;
            pen.Glow(12f, 0.8f);
            for (int i = 0; i < 5; i++)
            {
                float angle = (i + NeonPen.Noise(b.seed + i)) * 72f * Mathf.Deg2Rad;
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                float reach = Mathf.Lerp(70f, 135f, NeonPen.Noise(shape + i * 3));
                pen.Bolt(direction * (b.radius + 6f), direction * (b.radius + reach), 11f, shape + i * 31, 4.5f, bright);
            }
        }

        Sparks(pen, b, PerfectTime, 18, 190f, 3.6f, color, NeonStyle.Perfect);
    }

    // L'onde garde la forme de l'action : les deux arcs d'un dash s'écartent, un finisher part en croix.
    static void Wave(NeonPen pen, Burst b, float age, float duration, float reach, float width, Color color)
    {
        if (age <= 0f || age >= duration)
            return;

        float k = age / duration;
        float grown = 1f - (1f - k) * (1f - k) * (1f - k);
        float radius = b.radius + reach * grown;
        float w = Mathf.Lerp(width, 1f, k);
        pen.Alpha = Mathf.Pow(1f - k, 1.4f);

        switch (b.action)
        {
            case BeatAction.Dash:
                Vector2 side = new Vector2(reach * grown * 0.55f, 0f);
                float arc = b.radius + reach * grown * 0.45f;
                pen.Arc(side, arc, w, color, -52f, 104f);
                pen.Arc(-side, arc, w, color, 128f, 104f);
                break;

            case BeatAction.Finisher:
                for (int i = 0; i < 4; i++)
                    pen.Arc(Vector2.zero, radius, w, color, i * 90f + 12f, 66f);
                break;

            default:
                pen.Ring(Vector2.zero, radius, w, color);
                break;
        }
    }

    static void Sparks(NeonPen pen, Burst b, float duration, int amount, float reach, float width, Color color, Color other)
    {
        float k = Mathf.Clamp01(b.age / duration);
        float slowed = 1f - (1f - k) * (1f - k) * (1f - k);
        pen.Alpha = 1f - k * k;
        pen.Shadow(0f);
        pen.Glow(7f, 0.5f);

        for (int i = 0; i < amount; i++)
        {
            float angle = (i + NeonPen.Noise(b.seed + i * 5) * 0.8f) / amount * Mathf.PI * 2f;
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            float distance = b.radius + reach * slowed * Mathf.Lerp(0.45f, 1.15f, NeonPen.Noise(b.seed + i * 11));
            float length = Mathf.Lerp(8f, 26f, NeonPen.Noise(b.seed + i * 19)) * (1f - k);

            Vector2 tip = direction * distance + new Vector2(0f, -70f * k * k);
            pen.Line(tip, tip - direction * length, width * (1f - k * 0.6f), i % 3 == 0 ? other : color, 0.4f);
        }
    }

    // ---------- Raté ----------

    static void DrawBroken(NeonPen pen, Burst b)
    {
        const int pieces = 9;
        float k = b.age / MissTime;
        pen.Alpha = 1f - k * k;
        pen.Shadow(0.5f);
        pen.Glow(8f, 0.35f);

        for (int i = 0; i < pieces; i++)
        {
            float angle = (i + 0.5f) * 360f / pieces;
            float sweep = 360f / pieces * Mathf.Lerp(0.55f, 0.9f, NeonPen.Noise(b.seed + i));
            float radians = angle * Mathf.Deg2Rad;
            Vector2 home = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * b.radius;

            // Chaque morceau s'écarte un peu, tombe, et tourne sur lui-même.
            float weight = Mathf.Lerp(0.7f, 1.3f, NeonPen.Noise(b.seed + i * 3));
            Vector2 drift = home.normalized * (26f * k * weight) + new Vector2(0f, -520f * b.age * b.age * weight);
            float spin = Mathf.Lerp(-150f, 150f, NeonPen.Noise(b.seed + i * 7)) * k;

            pen.Place(home + drift, spin);
            pen.Arc(-home, b.radius, Mathf.Lerp(4.5f, 2f, k), BrokenColor, angle - sweep * 0.5f, sweep);
        }

        pen.Place(Vector2.zero);
    }
}
