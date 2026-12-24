using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Le chef de chantier des effets : un seul objet par scène, créé tout seul au premier effet.
/// À chaque image, il redessine tous les effets en cours avec le pinceau, puis les fait vieillir.
/// On ne l'utilise pas directement : tout passe par <see cref="Fx"/>.
/// </summary>
[DefaultExecutionOrder(1000)]       // après la caméra et le joueur : les effets sont dessinés à leur place de cette image
public class FxRunner : MonoBehaviour
{
    const int WarmupFrames = 3;

    static FxRunner instance;
    static bool quitting;

    /// <summary>Appelé à chaque image pour dessiner avec le pinceau (flammes, tronçonneuse...).</summary>
    public event System.Action<GlowBrush> Painting;

    public LightPool Lights { get; private set; }
    public SparkFx Sparks { get; private set; }
    public WorldTexts Texts { get; private set; }
    public ScreenFx Screen { get; private set; }
    public HitStop HitStop { get; private set; }

    readonly GlowBrush brush = new GlowBrush();
    readonly FxPool<ExplosionFx> explosions = new FxPool<ExplosionFx>(12);
    readonly FxPool<RingFx> rings = new FxPool<RingFx>(24);
    readonly FxPool<TracerFx> tracers = new FxPool<TracerFx>(16);
    readonly FxPool<LightningFx> bolts = new FxPool<LightningFx>(28);
    readonly FxPool<MuzzleFx> muzzles = new FxPool<MuzzleFx>(4);

    Camera view;
    Mesh mesh;
    MeshRenderer meshRenderer;
    MaterialPropertyBlock sphereLook;
    int warmup = WarmupFrames;

    // ---------- Vie de l'objet ----------

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        instance = null;
        quitting = false;
        Application.quitting -= OnQuitting;
        Application.quitting += OnQuitting;
    }

    static void OnQuitting()
    {
        quitting = true;
    }

    /// <summary>L'objet de la scène en cours, créé au besoin. Null quand le jeu se ferme.</summary>
    public static FxRunner Get()
    {
        if (instance != null)
            return instance;
        if (quitting || !Application.isPlaying)
            return null;
        return instance = new GameObject("Effets").AddComponent<FxRunner>();
    }

    void Awake()
    {
        instance = this;
        sphereLook = new MaterialPropertyBlock();

        mesh = new Mesh { name = "Effets" };
        GlowBrush.Prepare(mesh);
        gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        meshRenderer = gameObject.AddComponent<MeshRenderer>();
        meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
        meshRenderer.receiveShadows = false;
        meshRenderer.lightProbeUsage = LightProbeUsage.Off;
        meshRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;

        Material glow = GlowMaterials.Get(GlowShape.Auto);
        if (glow != null)
        {
            Material material = new Material(glow) { name = "Pinceau", renderQueue = GlowMaterials.BrushQueue };
            meshRenderer.sharedMaterial = material;
        }
        meshRenderer.enabled = glow != null;

        Lights = new LightPool(transform);
        Sparks = new SparkFx(transform, glow);
        Texts = new WorldTexts(transform);
        Screen = ScreenFx.Create(transform);
        HitStop = new HitStop();
    }

    void OnDestroy()
    {
        HitStop?.End();
        if (mesh != null)
            Destroy(mesh);
        if (instance == this)
            instance = null;
    }

    // ---------- Départ des effets ----------

    public void StartBolt(Vector3 from, Vector3 to, Color color, float width, float duration)
    {
        bolts.Start(duration).Set(from, to, color, width);

        // Une lueur brève aux deux bouts, surtout là où ça frappe.
        Lights.Flash(to, color, 6f + width * 14f, 4f + width * 9f, duration);
        Lights.Flash(from, color, 4f + width * 8f, 2.5f + width * 4f, duration * 0.7f);
    }

    public void StartExplosion(Vector3 center, float radius, Color color)
    {
        // Plus il y en a déjà, plus la suivante est simple : une réaction en chaîne reste fluide et lisible.
        int busy = 0;
        for (int i = 0; i < explosions.Count; i++)
            if (explosions[i].Age < 0.7f)
                busy++;

        int detail = busy >= 6 ? 0 : busy >= 3 ? 1 : 2;
        explosions.Start(ExplosionFx.TimeFor(detail)).Set(this, center, radius, color, detail);

        Lights.Flash(center + Vector3.up * 0.5f, color, radius * 3.2f, 9f, 0.35f);
        Sparks.Burst(center, Vector3.zero, color, detail == 2 ? 36 : detail == 1 ? 18 : 8, 6f + radius * 2f, 1f, 1.5f);
    }

    public void StartRing(Vector3 center, Vector3 normal, Color color, float startRadius, float endRadius, float duration)
    {
        rings.Start(duration).Set(center, normal, color, startRadius, endRadius);
    }

    public void StartTracer(Vector3 from, Vector3 to, Color color, float width, float duration)
    {
        tracers.Start(duration).Set(Anchor(from), to, color, width);
    }

    public void StartMuzzle(Vector3 position, Vector3 direction, Color color, float size)
    {
        muzzles.Start(0.045f + 0.018f * size).Set(Anchor(position), direction, color, size);
    }

    FxAnchor Anchor(Vector3 world)
    {
        FindCamera();
        return new FxAnchor(world, view != null ? view.transform : null);
    }

    // ---------- Boucle ----------

    void Update()
    {
        HitStop.Tick(Time.unscaledDeltaTime);
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        Lights.Tick(dt);

        if (!FindCamera() || mesh == null)
            return;

        Transform eye = view.transform;
        brush.Begin(eye.position, eye.rotation, view.fieldOfView, view.pixelHeight);

        // L'ordre compte un peu : ce qui est dessiné en dernier passe devant.
        explosions.Draw(brush, dt);
        rings.Draw(brush, dt);
        Painting?.Invoke(brush);
        tracers.Draw(brush, dt);
        bolts.Draw(brush, dt);
        muzzles.Draw(brush, dt);

        if (warmup > 0)
            Warmup(eye);

        brush.Upload(mesh);
        Texts.Tick(dt, eye);
    }

    bool FindCamera()
    {
        if (view == null || !view.isActiveAndEnabled)
            view = Camera.main;
        return view != null;
    }

    // Les premières images, on dessine chaque effet en invisible : la carte graphique prépare ses programmes
    // maintenant, et pas au milieu du premier combat (ce qui ferait un à-coup).
    void Warmup(Transform eye)
    {
        warmup--;
        Vector3 point = eye.position + eye.forward * 2f;
        brush.Disc(point, 0.02f, new Color(0f, 0f, 0f, 0f));
        DrawSphere(GlowShape.Ball, point, 0.02f, Color.black, 0f, 0f, 0f);
        DrawSphere(GlowShape.Wave, point, 0.02f, Color.black, 0f, 0f, 0f);
        if (warmup == WarmupFrames - 1)
            Sparks.Burst(point, Vector3.up, Color.black, 1, 0.01f, 0f, 0.01f);
    }

    /// <summary>Dessine une sphère de lumière pour cette image (boule de feu ou onde de choc).</summary>
    /// <param name="progress">Boule : 0 = naît, 1 = dissipée. Onde : position du front, 1 = au rayon.</param>
    /// <param name="visible">Opacité, de 0 à 1.</param>
    public void DrawSphere(GlowShape shape, Vector3 center, float radius, Color color, float intensity, float progress, float visible)
    {
        const float waveMargin = 1.15f;     // même valeur que WAVE_MARGIN dans le shader

        Material material = GlowMaterials.Get(shape);
        if (material == null)
            return;

        color.a = visible;
        sphereLook.SetColor(GlowMaterials.BaseColor, color);
        sphereLook.SetFloat(GlowMaterials.Intensity, intensity);
        sphereLook.SetFloat(GlowMaterials.Progress, progress);

        float size = shape == GlowShape.Wave ? radius * waveMargin : radius;
        RenderParams look = new RenderParams(material)
        {
            matProps = sphereLook,
            worldBounds = new Bounds(center, Vector3.one * (size * 2.8f)),
            shadowCastingMode = ShadowCastingMode.Off,
            receiveShadows = false,
            layer = gameObject.layer
        };
        Graphics.RenderMesh(look, ProceduralModels.Sphere, 0, Matrix4x4.TRS(center, Quaternion.identity, Vector3.one * size));
    }
}
