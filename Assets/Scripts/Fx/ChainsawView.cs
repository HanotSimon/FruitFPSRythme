using UnityEngine;

/// <summary>
/// La tronçonneuse tenue par le joueur : modèle généré par code, chaîne qui tourne, vibrations.
/// Elle surgit d'en bas à droite, balaie l'air, et plonge en avant quand elle découpe un fruit.
/// </summary>
public class ChainsawView : FxPainter
{
    [Header("Position devant la caméra")]
    [SerializeField] private Vector3 holdPosition = new Vector3(0.47f, -0.3f, 0.66f);
    [SerializeField] private Vector3 holdRotation = new Vector3(-7f, -30f, -18f);
    [Tooltip("Écart de position et de rotation quand elle est rangée.")]
    [SerializeField] private Vector3 awayPosition = new Vector3(0.28f, -0.62f, -0.12f);
    [SerializeField] private Vector3 awayRotation = new Vector3(42f, 24f, -30f);
    [Tooltip("Secondes pour sortir, puis pour ranger.")]
    [SerializeField] private float drawTime = 0.25f;
    [SerializeField] private float stowTime = 0.22f;

    [Header("Moteur")]
    [Tooltip("Vitesse de la chaîne, en m/s. Bien plus vite, l'œil la verrait tourner à l'envers.")]
    [SerializeField] private float chainSpeed = 3f;
    [SerializeField] private float vibration = 0.0035f;

    // Guide : de l'arrondi arrière (caché dans le corps) à l'arrondi avant.
    const float BarBack = 0.13f;
    const float BarFront = 0.86f;
    const float BarHalfHeight = 0.058f;
    const float ChainRadius = BarHalfHeight + 0.008f;

    const float BiteTime = 0.3f;
    const int MaxPuffs = 10;
    const float PuffLife = 0.55f;
    const int Dashes = 5;
    const int MaxDrops = 22;
    const float DropLife = 0.5f;

    static Mesh shellMesh;
    static Mesh paintMesh;
    static Mesh gripMesh;
    static Mesh barMesh;
    static Mesh neonMesh;

    struct Puff
    {
        public Vector3 position;
        public Vector3 velocity;
        public float age;
        public float seed;
    }

    struct Drop
    {
        public Vector3 position;
        public Vector3 velocity;
        public Color color;
        public float size;
        public float age;
    }

    readonly Puff[] puffs = new Puff[MaxPuffs];
    readonly Drop[] drops = new Drop[MaxDrops];
    readonly Vector3[] glowPath = new Vector3[33];

    Transform model;
    SawChain chain;
    MeshRenderer paint;
    MeshRenderer neon;
    MeshRenderer chainNeon;
    Light glow;
    Color color;

    bool running;
    float shown;                        // 0 = rangée, 1 = en main
    float rev;                          // régime du moteur
    float bite = BiteTime;              // temps depuis la dernière morsure
    float biteSide = 1f;
    float swing;
    float travelled;
    float puffDebt;
    float sparkDebt;
    int nextPuff;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        shellMesh = paintMesh = gripMesh = barMesh = neonMesh = null;
    }

    /// <summary>Crée la tronçonneuse, rangée hors de l'écran, attachée à la caméra.</summary>
    public static ChainsawView Create(Transform cameraTransform)
    {
        GameObject go = new GameObject("ChainsawView");
        go.transform.SetParent(cameraTransform, false);
        return go.AddComponent<ChainsawView>();
    }

    /// <summary>Sort ou range la tronçonneuse.</summary>
    public void SetRunning(bool running)
    {
        if (running && !this.running)
        {
            Connect();
            Recolor();
            swing = 0f;
            bite = BiteTime;
            model.gameObject.SetActive(true);
        }

        this.running = running;
    }

    /// <summary>Un fruit vient d'être découpé : secousse et étincelles.</summary>
    public void Bite()
    {
        bite = 0f;
        biteSide = -biteSide;
        rev = 0.55f;                    // la lame force, puis le moteur repart de plus belle

        FxRunner runner = FxRunner.Get();
        if (runner == null || shown < 0.3f)
            return;

        // Des étincelles vers le joueur, et du jus qui gicle du côté où la lame bascule.
        Vector3 cut = model.TransformPoint(new Vector3(0f, 0f, BarFront - 0.08f));
        Vector3 back = -transform.forward;
        runner.Sparks.Burst(cut, back * 0.5f + transform.up, NeonStyle.Gold, 14, 5f, 0.8f, 0.3f);
        for (int i = 0; i < MaxDrops; i++)
        {
            Vector3 aim = transform.right * (biteSide * Random.Range(-0.4f, 1.3f)) + transform.up * Random.Range(0.4f, 1.3f) + back * Random.Range(-0.3f, 0.3f);
            drops[i] = new Drop
            {
                position = cut + Random.insideUnitSphere * 0.06f,
                velocity = aim * Random.Range(1.6f, 3.6f),
                size = Random.Range(0.012f, 0.034f),
                color = Color.Lerp(NeonStyle.Pink, NeonStyle.Orange, Random.value)
            };
        }
        runner.Lights.Flash(cut, NeonStyle.Gold, 7f, 6f, 0.12f);
    }

    // ---------- Construction ----------

    void Awake()
    {
        for (int i = 0; i < MaxPuffs; i++)
            puffs[i].age = PuffLife;
        for (int i = 0; i < MaxDrops; i++)
            drops[i].age = DropLife;

        if (shellMesh == null)
            BuildMeshes();
        chain = new SawChain(BarBack, BarFront, ChainRadius);

        model = new GameObject("Modèle").transform;
        model.SetParent(transform, false);

        Color dark = new Color(0.13f, 0.1f, 0.2f);
        Color steel = new Color(0.72f, 0.75f, 0.85f);
        ProceduralModels.AddSolid(model, "Corps", shellMesh, dark);
        ProceduralModels.AddSolid(model, "Poignées", gripMesh, new Color(0.05f, 0.04f, 0.08f));
        ProceduralModels.AddSolid(model, "Guide", barMesh, steel);
        ProceduralModels.AddSolid(model, "Chaîne", chain.SteelMesh, new Color(0.4f, 0.42f, 0.52f));
        paint = ProceduralModels.AddSolid(model, "Capot", paintMesh, Color.white);
        neon = ProceduralModels.AddNeon(model, "Néons", neonMesh, Color.white, 1f);
        chainNeon = ProceduralModels.AddNeon(model, "Dents", chain.NeonMesh, Color.white, 1f);

        // Elle s'éclaire elle-même : on la voit même dans une arène plongée dans le noir.
        glow = new GameObject("Lueur").AddComponent<Light>();
        glow.transform.SetParent(model, false);
        glow.transform.localPosition = new Vector3(-0.28f, 0.3f, 0.35f);
        glow.type = LightType.Point;
        glow.range = 5f;
        glow.shadows = LightShadows.None;

        Recolor();
        model.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        // La chaîne est animée : ses maillages n'appartiennent qu'à cet objet.
        if (chain != null)
        {
            Destroy(chain.SteelMesh);
            Destroy(chain.NeonMesh);
        }
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        running = false;
        shown = 0f;
        if (model != null)
            model.gameObject.SetActive(false);
    }

    void Recolor()
    {
        color = GameSettings.ColorOf(BeatAction.Chainsaw);
        Color.RGBToHSV(color, out float hue, out float saturation, out float value);
        ProceduralModels.Paint(paint, Color.HSVToRGB(hue, Mathf.Clamp01(saturation * 1.15f), value * 0.62f));
        ProceduralModels.Paint(neon, NeonStyle.Glow(color, 2.4f));
        ProceduralModels.Paint(chainNeon, NeonStyle.Glow(color, 2f));
        glow.color = Color.Lerp(color, Color.white, 0.5f);
    }

    // Vue de côté : x = vers l'avant, y = vers le haut. Tout est taillé à 45°, comme le reste du jeu.
    static void BuildMeshes()
    {
        MeshSketch shell = new MeshSketch();
        shell.Extrude(new[]
        {
            new Vector2(-0.17f, -0.105f), new Vector2(0.1f, -0.105f), new Vector2(0.16f, -0.05f), new Vector2(0.16f, 0.03f),
            new Vector2(0.1f, 0.09f), new Vector2(-0.12f, 0.09f), new Vector2(-0.17f, 0.04f)
        }, 0.17f, 0.018f);
        // Carter qui tient le guide, côté joueur.
        shell.Extrude(new[]
        {
            new Vector2(-0.03f, -0.075f), new Vector2(0.17f, -0.075f), new Vector2(0.235f, -0.03f), new Vector2(0.235f, 0.03f),
            new Vector2(0.17f, 0.066f), new Vector2(0f, 0.066f), new Vector2(-0.03f, 0.036f)
        }, 0.034f, 0.01f, -0.095f);
        // Ailettes de refroidissement et pot d'échappement.
        for (int i = 0; i < 5; i++)
            shell.Box(new Vector3(-0.088f, -0.012f, -0.145f + i * 0.021f), new Vector3(0.016f, 0.095f, 0.009f));
        shell.Box(new Vector3(0.1f, 0f, 0.05f), new Vector3(0.05f, 0.07f, 0.09f), Quaternion.Euler(0f, 0f, 45f));
        // Griffes : elles s'accrochent dans la peau du fruit.
        for (int i = 0; i < 3; i++)
        {
            float y = -0.05f + i * 0.045f;
            shell.Extrude(new[] { new Vector2(0.14f, y - 0.018f), new Vector2(0.14f, y + 0.018f), new Vector2(0.215f, y) }, 0.026f, 0f, 0.05f);
        }
        shellMesh = shell.ToMesh("Tronçonneuse : corps");

        MeshSketch paint = new MeshSketch();
        paint.Extrude(new[]
        {
            new Vector2(-0.16f, 0.012f), new Vector2(0.168f, 0.012f), new Vector2(0.168f, 0.045f), new Vector2(0.105f, 0.115f),
            new Vector2(-0.115f, 0.115f), new Vector2(-0.18f, 0.05f)
        }, 0.182f, 0.022f);
        // Protège-main, penché vers l'avant.
        paint.Extrude(new[]
        {
            new Vector2(0.118f, 0.1f), new Vector2(0.142f, 0.1f), new Vector2(0.196f, 0.2f), new Vector2(0.19f, 0.225f), new Vector2(0.172f, 0.215f)
        }, 0.2f, 0.004f);
        paintMesh = paint.ToMesh("Tronçonneuse : capot");

        MeshSketch grip = new MeshSketch();
        grip.Tube(new[]
        {
            new Vector3(0f, 0.075f, -0.13f), new Vector3(0f, 0.092f, -0.22f), new Vector3(0f, 0.07f, -0.3f), new Vector3(0f, 0f, -0.335f),
            new Vector3(0f, -0.07f, -0.3f), new Vector3(0f, -0.085f, -0.14f)
        }, 0.019f, 8);
        grip.Tube(new[]
        {
            new Vector3(-0.1f, -0.05f, 0.02f), new Vector3(-0.142f, 0.03f, 0.03f), new Vector3(-0.136f, 0.13f, 0.05f), new Vector3(-0.08f, 0.185f, 0.06f),
            new Vector3(0.08f, 0.185f, 0.06f), new Vector3(0.136f, 0.13f, 0.05f), new Vector3(0.142f, 0.03f, 0.03f), new Vector3(0.1f, -0.05f, 0.02f)
        }, 0.015f, 8);
        gripMesh = grip.ToMesh("Tronçonneuse : poignées");

        MeshSketch bar = new MeshSketch();
        bar.Extrude(Oval(BarHalfHeight, 9), 0.012f, 0.004f);
        barMesh = bar.ToMesh("Tronçonneuse : guide");

        // Néons : une boucle sur chaque face du guide, le contour du carter, deux bandes sur le capot.
        MeshSketch neon = new MeshSketch();
        Vector2[] inlay = Oval(0.026f, 6);
        for (int side = -1; side <= 1; side += 2)
        {
            Vector3[] loop = new Vector3[inlay.Length];
            for (int i = 0; i < loop.Length; i++)
                loop[i] = new Vector3(side * 0.0065f, inlay[i].y, Mathf.Max(0.2f, inlay[i].x));
            neon.Tube(loop, 0.0032f, 4, true);
            neon.Box(new Vector3(side * 0.0915f, 0.062f, -0.02f), new Vector3(0.004f, 0.008f, 0.17f));
            neon.Box(new Vector3(side * 0.0915f, 0.045f, -0.035f), new Vector3(0.004f, 0.005f, 0.14f));
        }
        neon.Tube(new[]
        {
            new Vector3(-0.113f, -0.068f, -0.02f), new Vector3(-0.113f, -0.068f, 0.166f), new Vector3(-0.113f, -0.027f, 0.227f), new Vector3(-0.113f, 0.027f, 0.227f),
            new Vector3(-0.113f, 0.059f, 0.166f), new Vector3(-0.113f, 0.059f, 0.003f), new Vector3(-0.113f, 0.033f, -0.022f)
        }, 0.0035f, 5, true);
        neon.Tube(new[] { new Vector3(-0.1f, 0.226f, 0.192f), new Vector3(0.1f, 0.226f, 0.192f) }, 0.004f, 5);
        neonMesh = neon.ToMesh("Tronçonneuse : néons");
    }

    // Contour du guide : deux arrondis reliés par des lignes droites.
    static Vector2[] Oval(float halfHeight, int steps)
    {
        Vector2[] points = new Vector2[(steps + 1) * 2];
        for (int i = 0; i <= steps; i++)
        {
            float angle = Mathf.PI * i / steps;
            Vector2 around = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * halfHeight;
            points[i] = new Vector2(BarFront, 0f) + around;
            points[steps + 1 + i] = new Vector2(BarBack, 0f) - around;
        }
        return points;
    }

    // ---------- Animation ----------

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f)
            return;

        MoveBits(dt);

        if (!running && shown <= 0f)
        {
            if (model.gameObject.activeSelf)
                model.gameObject.SetActive(false);
            return;
        }

        shown = Mathf.MoveTowards(shown, running ? 1f : 0f, dt / Mathf.Max(0.01f, running ? drawTime : stowTime));
        rev = Mathf.MoveTowards(rev, running ? 1f : 0f, dt * (running ? 5f : 3f));
        bite += dt;
        swing += dt;

        Pose();

        travelled = Mathf.Repeat(travelled + chainSpeed * rev * dt, chain.Length);
        chain.Turn(travelled);
        glow.intensity = LightPool.StrengthFor(2.2f, glow.range) * shown * (0.75f + 0.5f * Mathf.PerlinNoise(Time.time * 19f, 0.7f));

        if (running)
            Smoke(dt);
    }

    void Pose()
    {
        // Elle dépasse un peu sa place en arrivant, puis se cale : on sent son poids.
        float raised = running ? FxEase.OutBack(shown, 1.9f) : FxEase.Smooth(shown);
        float away = 1f - raised;

        // De grands balayages, comme pour tailler dans un buisson.
        float sweep = Mathf.Sin(swing * 4.6f);
        float dip = Mathf.Sin(swing * 9.2f + 0.6f);
        float beat = RhythmManager.Instance != null ? RhythmManager.Instance.BeatPulse : 0f;
        float push = FxEase.Bump(bite / BiteTime, 0.22f);

        float shiver = vibration * rev * (1f + push * 2.5f);
        Vector3 shake = new Vector3(Shiver(1.7f), Shiver(5.1f), Shiver(9.3f)) * shiver;

        model.localPosition = holdPosition + awayPosition * away + shake
            + new Vector3(sweep * 0.035f - push * 0.07f, dip * 0.012f - push * 0.03f, beat * beat * 0.03f + push * 0.17f);

        model.localRotation = Quaternion.Euler(holdRotation + awayRotation * away)
            * Quaternion.Euler(dip * 1.6f + push * 8f, sweep * 5f, sweep * -7f + push * 14f * biteSide)
            * Quaternion.Euler(shake.y * 160f, shake.x * 160f, shake.z * 220f);
    }

    // Tremblement rapide mais continu : tiré au hasard à chaque image, il dépendrait de la fluidité du jeu.
    static float Shiver(float row)
    {
        return Mathf.PerlinNoise(Time.time * 47f, row) * 2f - 1f;
    }

    void Smoke(float dt)
    {
        for (puffDebt += dt * 14f; puffDebt >= 1f; puffDebt--)
        {
            puffs[nextPuff] = new Puff
            {
                position = model.TransformPoint(new Vector3(0.14f, 0.02f, 0.05f)),
                velocity = transform.right * Random.Range(0.3f, 0.7f) + Vector3.up * Random.Range(0.5f, 0.9f),
                seed = Random.value
            };
            nextPuff = (nextPuff + 1) % MaxPuffs;
        }

        // Quelques étincelles s'échappent du bout du guide. Petites : elles naissent tout près des yeux.
        FxRunner runner = FxRunner.Get();
        for (sparkDebt += dt * 9f; sparkDebt >= 1f; sparkDebt--)
        {
            chain.At(Random.value * chain.Length, out Vector3 point, out Vector3 along, out Vector3 outward);
            if (point.z > 0.5f && runner != null)
                runner.Sparks.Burst(model.TransformPoint(point), model.TransformDirection(along + outward * 0.6f), color, 1, 3f, 0.6f, 0.3f);
        }
    }

    // Fumée et gouttes de jus.
    void MoveBits(float dt)
    {
        for (int i = 0; i < MaxPuffs; i++)
        {
            if (puffs[i].age >= PuffLife)
                continue;

            puffs[i].age += dt;
            puffs[i].position += puffs[i].velocity * dt;
        }

        for (int i = 0; i < MaxDrops; i++)
        {
            if (drops[i].age >= DropLife)
                continue;

            drops[i].age += dt;
            drops[i].velocity += Vector3.down * (9f * dt);
            drops[i].position += drops[i].velocity * dt;
        }
    }

    // ---------- Dessin ----------

    protected override void Paint(GlowBrush brush)
    {
        for (int i = 0; i < MaxPuffs; i++)
        {
            if (puffs[i].age >= PuffLife)
                continue;

            float progress = puffs[i].age / PuffLife;
            brush.Style(0f, 0.6f, 0f, 0.35f);
            brush.Grain(0.8f, puffs[i].seed * 10f);
            brush.Disc(puffs[i].position, Mathf.Lerp(0.05f, 0.24f, FxEase.OutCubic(progress)),
                GlowBrush.Light(NeonStyle.Fade(Color.Lerp(NeonStyle.PanelLight, NeonStyle.TextDim, 0.35f), 0.42f * (1f - progress) * Mathf.Min(1f, progress * 6f)), 0.5f), puffs[i].seed * 6f);
        }

        // Le jus : des gouttes pleines, étirées par leur vitesse.
        brush.Style(0.25f, 1f, 0f, 0.3f);
        for (int i = 0; i < MaxDrops; i++)
        {
            if (drops[i].age >= DropLife)
                continue;

            float size = drops[i].size * Mathf.Min(1f, (1f - drops[i].age / DropLife) * 3f);
            Vector3 stretch = drops[i].velocity * 0.012f;
            Color juice = GlowBrush.Light(drops[i].color, 1.8f);
            brush.Line(drops[i].position - stretch, drops[i].position + stretch, size * 1.4f, size * 2.4f, juice, juice);
        }

        if (shown <= 0f || rev <= 0.02f)
            return;

        // Un voile de néon autour de la chaîne, qui bat avec le moteur...
        int last = glowPath.Length - 1;
        for (int i = 0; i <= last; i++)
        {
            chain.At(chain.Length * i / last, out Vector3 point, out _, out Vector3 outward);
            glowPath[i] = model.TransformPoint(point + outward * 0.012f);
        }
        float throb = 0.75f + 0.25f * Mathf.Sin(Time.time * 40f);
        Color halo = GlowBrush.Fade(GlowBrush.Light(color, 0.9f), rev * throb * 0.7f);
        brush.Style(0f, 0.1f, 0f, 0f);
        brush.Ribbon(glowPath, glowPath.Length, 0.075f, 0.075f, halo, halo);

        // ... et des traits de lumière qui filent dessus : l'œil voit la vitesse que les dents ne peuvent pas montrer.
        brush.Style(0.45f, 0.4f, 0f, 0f);
        Color dash = GlowBrush.Light(color, 4f);
        for (int i = 0; i < Dashes; i++)
        {
            float place = Time.time * chainSpeed * 2.6f + chain.Length * i / Dashes;
            chain.At(place, out Vector3 head, out _, out Vector3 headOut);
            chain.At(place - 0.13f * rev, out Vector3 tail, out _, out Vector3 tailOut);
            brush.Line(model.TransformPoint(tail + tailOut * 0.02f), model.TransformPoint(head + headOut * 0.02f), 0.004f, 0.016f,
                GlowBrush.Fade(dash, 0f), GlowBrush.Fade(dash, rev));
        }
    }
}
