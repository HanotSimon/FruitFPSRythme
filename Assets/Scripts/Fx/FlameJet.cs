using UnityEngine;

/// <summary>
/// Jet de flammes du « Scream » : à créer une fois, puis allumer et éteindre.
/// Un cône de feu qui sort de la bouche, traversé par des anneaux de cri. Les flammes sont surtout sur les bords
/// du cône : le centre reste assez clair pour voir ce qu'on brûle.
/// </summary>
public class FlameJet : FxPainter
{
    const float Reach = 14f;            // longueur du jet (m), la même que la zone de dégâts
    const float HalfAngle = 20f;        // demi-ouverture (degrés), pareil
    const float Drag = 2.6f;            // l'air freine les flammes : elles jaillissent, puis roulent

    const int MaxTongues = 90;
    const int MaxRings = 6;
    const float TonguesPerSecond = 175f;
    const float RingsPerSecond = 7f;
    const float EmbersPerSecond = 45f;
    const float IgniteTime = 0.13f;
    const float FadeTime = 0.3f;

    struct Tongue
    {
        public Vector3 offset;          // place par rapport à la bouche : les flammes suivent le joueur quand il court
        public Vector3 velocity;
        public Vector3 forward;         // axe du jet au moment du départ
        public float wall;              // distance du mur devant : les flammes s'y écrasent
        public float age;
        public float life;
        public float size;
        public float seed;
        public float edge;              // 0 = au centre du cône, 1 = au bord
        public bool streak;             // trait de feu, ou volute
    }

    struct Ring
    {
        public Vector3 forward;
        public float wall;
        public float age;
        public float turn;
        public bool pink;
    }

    const float RingLife = 0.42f;

    readonly Tongue[] tongues = new Tongue[MaxTongues];
    readonly Ring[] rings = new Ring[MaxRings];

    Light glow;
    Color color;
    Color hot;
    Color ember;
    bool burning;
    float level;                        // 0 = éteint, 1 = à pleine puissance
    float tongueDebt;
    float ringDebt;
    float emberDebt;
    int nextTongue;
    int nextRing;
    bool alive;                         // il reste quelque chose à dessiner

    /// <summary>Crée un jet attaché à un point (la bouche du joueur, sous la caméra).</summary>
    public static FlameJet Create(Transform parent)
    {
        GameObject go = new GameObject("FlameJet");
        go.transform.SetParent(parent, false);
        return go.AddComponent<FlameJet>();
    }

    /// <summary>Allume ou éteint. L'allumage est sec, l'extinction laisse mourir les dernières flammes.</summary>
    public void SetBurning(bool burning)
    {
        if (burning && !this.burning)
        {
            Connect();
            ringDebt = 1f;              // le premier anneau part tout de suite
        }

        this.burning = burning;
    }

    void Awake()
    {
        for (int i = 0; i < MaxTongues; i++)
            tongues[i].age = float.MaxValue;
        for (int i = 0; i < MaxRings; i++)
            rings[i].age = float.MaxValue;

        glow = new GameObject("Lueur").AddComponent<Light>();
        glow.transform.SetParent(transform, false);
        glow.transform.localPosition = new Vector3(0f, 0.3f, 3.5f);
        glow.type = LightType.Point;
        glow.range = 17f;
        glow.shadows = LightShadows.None;
        glow.enabled = false;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        burning = false;
        level = 0f;
        if (glow != null)
            glow.enabled = false;
    }

    // ---------- Simulation ----------

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        level = Mathf.MoveTowards(level, burning ? 1f : 0f, dt / (burning ? IgniteTime : FadeTime));

        if (level <= 0f && !alive)
        {
            glow.enabled = false;
            return;
        }

        color = GameSettings.ColorOf(BeatAction.Scream);
        hot = Color.Lerp(color, new Color(1f, 0.85f, 0.3f), 0.6f);
        ember = new Color(color.r * 0.8f, color.g * 0.25f, color.b * 0.4f);

        Move(dt);
        if (burning && dt > 0f)
            Emit(dt);
        Shine();
    }

    void Move(float dt)
    {
        alive = false;
        float slow = Mathf.Exp(-Drag * dt);

        for (int i = 0; i < MaxTongues; i++)
        {
            ref Tongue tongue = ref tongues[i];
            if (tongue.age >= tongue.life)
                continue;

            alive = true;
            tongue.age += dt;
            tongue.velocity *= slow;
            tongue.velocity.y += 5f * dt;           // la chaleur monte
            tongue.offset += tongue.velocity * dt;

            // Contre un mur, le feu s'étale au lieu de passer au travers.
            float past = Vector3.Dot(tongue.offset, tongue.forward) - tongue.wall;
            if (past > 0f)
            {
                tongue.offset -= tongue.forward * past;
                float push = Vector3.Dot(tongue.velocity, tongue.forward);
                if (push > 0f)
                    tongue.velocity = (tongue.velocity - tongue.forward * push) * 1.5f + Vector3.up * 1.5f;
            }
        }

        for (int i = 0; i < MaxRings; i++)
        {
            if (rings[i].age >= RingLife)
                continue;

            alive = true;
            rings[i].age += dt;
        }
    }

    void Emit(float dt)
    {
        Vector3 forward = transform.forward;
        float wall = Physics.Raycast(transform.position, forward, out RaycastHit hit, Reach + 2f, JuiceFx.EnvironmentMask, QueryTriggerInteraction.Ignore)
            ? Mathf.Max(0.3f, hit.distance - 0.3f)
            : float.MaxValue;

        for (tongueDebt += dt * TonguesPerSecond * level; tongueDebt >= 1f; tongueDebt--)
            AddTongue(forward, wall, Random.value * dt);

        for (ringDebt += dt * RingsPerSecond; ringDebt >= 1f; ringDebt--)
        {
            rings[nextRing] = new Ring { forward = forward, wall = wall, turn = Random.value * 6.28f, pink = nextRing % 2 == 1 };
            nextRing = (nextRing + 1) % MaxRings;
        }

        FxRunner runner = FxRunner.Get();
        for (emberDebt += dt * EmbersPerSecond; emberDebt >= 1f && runner != null; emberDebt--)
        {
            Vector3 aim = InCone(forward, Random.value, out _);
            float distance = Mathf.Min(Random.Range(3f, 8f), wall);
            runner.Sparks.Burst(transform.position + aim * distance, aim + Vector3.up * 0.25f, hot, 1, 13f, 0.4f, 0.8f);
        }
    }

    void AddTongue(Vector3 forward, float wall, float late)
    {
        Tongue tongue = new Tongue { forward = forward, wall = wall, seed = Random.value };
        tongue.streak = Random.value < 0.4f;
        tongue.life = Random.Range(0.3f, 0.5f);

        // La vitesse de départ est calculée pour s'arrêter pile à la limite de la zone de dégâts.
        float travel = (1f - Mathf.Exp(-Drag * tongue.life)) / Drag;
        Vector3 aim = InCone(forward, Mathf.Pow(Random.value, 0.4f), out tongue.edge);
        tongue.velocity = aim * (Reach * Random.Range(0.72f, 1f) / travel);
        tongue.size = tongue.streak ? Random.Range(0.14f, 0.34f) : Random.Range(0.75f, 1.35f);

        // Une partie de l'image s'est déjà écoulée : sans ce décalage, les flammes sortiraient par paquets.
        tongue.age = late;
        tongue.offset = tongue.velocity * late;

        tongues[nextTongue] = tongue;
        nextTongue = (nextTongue + 1) % MaxTongues;
    }

    // Une direction dans le cône. « wide » : 0 = dans l'axe, 1 = au bord.
    static Vector3 InCone(Vector3 forward, float wide, out float edge)
    {
        edge = wide;
        Vector3 side = Vector3.Cross(forward, Random.onUnitSphere).normalized;
        float angle = wide * HalfAngle * Mathf.Deg2Rad;
        return forward * Mathf.Cos(angle) + side * Mathf.Sin(angle);
    }

    void Shine()
    {
        glow.enabled = level > 0f;
        if (!glow.enabled)
            return;

        float flicker = 0.7f + 0.6f * Mathf.PerlinNoise(Time.time * 17f, 0.4f);
        glow.color = Color.Lerp(color, hot, 0.35f);
        glow.intensity = LightPool.StrengthFor(5.5f, glow.range) * flicker * level;
    }

    // ---------- Dessin ----------

    protected override void Paint(GlowBrush brush)
    {
        if (!alive && level <= 0f)
            return;

        Vector3 mouth = transform.position;

        for (int i = 0; i < MaxTongues; i++)
            if (tongues[i].age < tongues[i].life && !tongues[i].streak)
                Billow(brush, mouth, tongues[i]);

        for (int i = 0; i < MaxRings; i++)
            if (rings[i].age < RingLife)
                Shout(brush, mouth, rings[i]);

        brush.Style(0.22f, 0.6f, 0.2f, 1.6f);
        for (int i = 0; i < MaxTongues; i++)
            if (tongues[i].age < tongues[i].life && tongues[i].streak)
                Streak(brush, mouth, tongues[i]);

        // Le cœur du jet, juste devant les lèvres.
        float throb = 0.8f + 0.4f * Mathf.PerlinNoise(Time.time * 23f, 3.1f);
        brush.Style(0f, 0.1f, 0f, 1f);
        brush.Disc(mouth + transform.forward * 1.2f, 0.4f * throb, GlowBrush.Light(hot, 0.7f * level));
    }

    // Du jaune presque blanc à la sortie, puis la couleur de l'action, puis la braise.
    Color Heat(float progress)
    {
        return progress < 0.3f
            ? Color.Lerp(hot, color, progress / 0.3f)
            : Color.Lerp(color, ember, (progress - 0.3f) / 0.7f);
    }

    void Billow(GlowBrush brush, Vector3 mouth, in Tongue tongue)
    {
        float progress = tongue.age / tongue.life;
        float radius = tongue.size * (0.12f + 0.88f * FxEase.OutCubic(progress));
        // Discrète à la sortie (elle passe alors devant le viseur), pleine au milieu de sa course, puis dissipée.
        float visible = FxEase.Smooth((progress - 0.04f) / 0.35f) * (1f - FxEase.Smooth((progress - 0.55f) / 0.45f));
        visible *= Mathf.Lerp(0.1f, 0.92f, tongue.edge * tongue.edge);

        brush.Style(0f, 0.95f, 2.4f, 2.2f);
        brush.Grain(0.9f, tongue.seed * 10f);
        brush.Lick(mouth + tongue.offset, tongue.velocity.normalized, radius, 1.9f, GlowBrush.Fade(GlowBrush.Light(Heat(progress), Mathf.Lerp(2.4f, 1.3f, progress)), visible));
    }

    void Streak(GlowBrush brush, Vector3 mouth, in Tongue tongue)
    {
        float progress = tongue.age / tongue.life;
        float left = 1f - progress;
        Vector3 head = mouth + tongue.offset;
        // La traîne se raccourcit quand la flamme ralentit, et ne remonte jamais plus loin que la bouche.
        Vector3 tail = tongue.velocity * 0.05f;
        if (tail.sqrMagnitude > tongue.offset.sqrMagnitude)
            tail = tongue.offset;

        Color light = GlowBrush.Fade(GlowBrush.Light(Heat(progress * 0.8f), 3.4f), Mathf.Lerp(0.45f, 1f, tongue.edge) * Mathf.Min(1f, left * 2.5f));
        brush.Spike(head, head - tail, tongue.size * (0.12f + progress), light, 0.3f);
    }

    // Un anneau de cri : il file vers l'avant en s'ouvrant, dents dehors.
    void Shout(GlowBrush brush, Vector3 mouth, in Ring ring)
    {
        float progress = ring.age / RingLife;
        float distance = 0.8f + (Reach - 0.8f) * progress;
        float visible = Mathf.Min(1f, progress * 5f) * (1f - progress * progress);
        if (distance > ring.wall)
            return;

        // Il s'ouvre un peu plus vite qu'il n'avance : à l'écran, on le voit grandir.
        float radius = distance * Mathf.Tan(HalfAngle * Mathf.Deg2Rad) * Mathf.Lerp(0.3f, 1f, FxEase.OutCubic(progress)) + 0.1f;
        Vector3 center = mouth + ring.forward * distance;
        Color light = GlowBrush.Light(ring.pink ? NeonStyle.Pink : color, 3.2f);

        brush.Style(0.2f, 0.7f, 0.2f, 1f);
        brush.Ring(center, ring.forward, radius, 0.06f + distance * 0.026f, GlowBrush.Fade(light, visible * 0.85f), 52, 0.075f, 26, ring.turn);
        brush.Style(0f, 0.2f, 0.2f, 1f);
        brush.Wash(center, ring.forward, radius * 0.72f, radius, GlowBrush.Fade(light, visible * 0.2f), 40);
    }
}
