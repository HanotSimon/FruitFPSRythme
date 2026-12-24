using UnityEngine;

/// <summary>Lance-flammes de scène : crache une colonne de feu sur le beat. Pour le spectacle, il ne brûle personne.</summary>
public class StageFlame : FxPainter
{
    [Tooltip("Hauteur de la buse au-dessus du sol, en mètres.")]
    [SerializeField] private float nozzle = 1.1f;
    [Tooltip("Hauteur de la flamme, en mètres.")]
    [SerializeField] private float height = 7f;
    [Tooltip("Temps minimum entre deux flammes, en secondes : sans lui, un riff rapide donnerait un feu continu.")]
    [SerializeField] private float rest = 1.4f;
    [SerializeField] private Color hot = new Color32(255, 214, 110, 255);
    [SerializeField] private Color middle = new Color32(255, 105, 25, 255);
    [SerializeField] private Color ember = new Color32(190, 25, 30, 255);

    const int Tongues = 16;
    const float Spread = 0.3f;          // temps entre la première et la dernière langue de feu
    const float TongueLife = 0.5f;
    const float MaxDistance = 140f;

    BeatWatch beats;
    float age = float.MaxValue;
    float seed;

    void Update()
    {
        age = Mathf.Min(age + Time.deltaTime, 1000f);
        if (!beats.Tick() || age < rest)
            return;

        age = 0f;
        seed = Random.value * 10f;
        float size = transform.lossyScale.y;
        Vector3 mouth = Mouth(size);
        // De loin, la lumière et les étincelles ne se voient pas : on les garde pour les flammes proches.
        PlayerController player = PlayerController.Instance;
        if (player == null || (player.transform.position - mouth).sqrMagnitude > 45f * 45f)
            return;

        Fx.Flash(mouth + transform.up * (height * 0.4f * size), middle, 16f * size, 4f, 0.45f);
        Fx.Sparks(mouth, transform.up, hot, 8, 13f);
    }

    Vector3 Mouth(float size)
    {
        return transform.position + transform.up * (nozzle * size);
    }

    protected override void Paint(GlowBrush brush)
    {
        if (age > Spread + TongueLife || (brush.Eye - transform.position).sqrMagnitude > MaxDistance * MaxDistance)
            return;

        float size = transform.lossyScale.y;
        Vector3 mouth = Mouth(size), up = transform.up, side = transform.right, front = transform.forward;

        // Les langues de feu se suivent : le jet monte, tient, puis se détache de la buse et se dissipe.
        brush.Style(0f, 0.75f, 1.2f, 2f);
        for (int i = 0; i < Tongues; i++)
        {
            float t = (age - Spread * i / Tongues) / TongueLife;
            if (t <= 0f || t >= 1f)
                continue;

            float wobble = seed + i * 2.4f;
            float rise = FxEase.OutCubic(t) * height * (0.72f + 0.28f * Mathf.Abs(Mathf.Sin(wobble * 3.1f)));
            float drift = t * 0.55f;
            Vector3 center = mouth + (up * rise + side * (Mathf.Sin(wobble) * drift) + front * (Mathf.Cos(wobble * 1.3f) * drift)) * size;
            float radius = (0.3f + 0.85f * FxEase.OutCubic(t)) * size;
            float visible = Mathf.Min(1f, t * 8f) * (1f - FxEase.Smooth((t - 0.45f) / 0.55f));
            Color color = t < 0.35f ? Color.Lerp(hot, middle, t / 0.35f) : Color.Lerp(middle, ember, (t - 0.35f) / 0.65f);

            brush.Grain(0.85f, wobble);
            brush.Lick(center, up, radius, 2.1f, GlowBrush.Fade(GlowBrush.Light(color, Mathf.Lerp(3f, 1.4f, t)), visible * 0.75f));
        }

        // Le cœur du jet, blanc et serré, tant que la buse crache.
        float core = 1f - Mathf.Clamp01(age / (Spread + 0.12f));
        if (core > 0f)
        {
            Color light = GlowBrush.Light(hot, 3.2f * core);
            brush.Style(0.5f, 0.3f, 0.3f, 1.5f);
            brush.Grain(0f, 0f);
            brush.Spike(mouth, mouth + up * (height * 0.6f * FxEase.OutCubic(age / 0.16f) * size + 0.05f), 0.7f * size, light, 0.3f);
        }
    }
}
