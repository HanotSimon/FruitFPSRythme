using UnityEngine;

/// <summary>
/// Projecteurs de concert : les têtes balaient lentement l'espace, leur faisceau s'embrase sur le beat.
/// Le faisceau prend la couleur du néon de la tête et s'arrête au premier mur.
/// </summary>
public class StageLight : FxPainter
{
    [Tooltip("Les têtes. La lumière sort par leur avant (+Z).")]
    [SerializeField] private Transform[] heads;
    [Tooltip("Le bras qui tourne sur lui-même (lyre posée au sol). Vide : chaque tête balaie de son côté.")]
    [SerializeField] private Transform arm;

    [Header("Balayage")]
    [Range(0f, 180f)] [SerializeField] private float sweep = 55f;
    [Range(0f, 60f)] [SerializeField] private float tilt = 16f;
    [Tooltip("Secondes pour un aller-retour.")]
    [SerializeField] private float period = 7f;

    [Header("Faisceau")]
    [SerializeField] private float lens = 0.8f;
    [SerializeField] private float startWidth = 1f;
    [SerializeField] private float endWidth = 5f;
    [SerializeField] private float length = 28f;
    [Range(0f, 2f)] [SerializeField] private float brightness = 0.32f;

    const float MaxDistance = 140f;     // au-delà, on ne dessine plus rien
    static readonly int NeonColorId = Shader.PropertyToID("_NeonColor");

    Quaternion[] rest;
    float[] reach;
    Renderer source;
    Quaternion armRest;
    float phase;
    int nextRay;

    void Awake()
    {
        int count = heads != null ? heads.Length : 0;
        rest = new Quaternion[count];
        reach = new float[count];
        for (int i = 0; i < count; i++)
        {
            rest[i] = heads[i] != null ? heads[i].localRotation : Quaternion.identity;
            reach[i] = length;
            if (source == null && heads[i] != null)
                source = heads[i].GetComponent<Renderer>();
        }

        if (arm != null)
            armRest = arm.localRotation;
    }

    void Start()
    {
        // Selon la place dans la map : deux projecteurs voisins ne bougent pas pareil, mais toujours de la même façon.
        phase = Mathf.Repeat(transform.position.x * 0.37f + transform.position.z * 0.61f, 1f) * Mathf.PI * 2f;
    }

    void Update()
    {
        float t = Time.time * Mathf.PI * 2f / Mathf.Max(0.5f, period) + phase;
        if (arm != null)
            arm.localRotation = armRest * Quaternion.Euler(0f, Mathf.Sin(t) * sweep, 0f);

        for (int i = 0; i < heads.Length; i++)
        {
            if (heads[i] == null)
                continue;

            float shift = i * 0.9f;
            float turn = arm != null ? 0f : Mathf.Sin(t + shift) * sweep;
            heads[i].localRotation = rest[i] * Quaternion.Euler(Mathf.Sin(t * 1.7f + shift * 1.6f) * tilt, turn, 0f);
        }

        Aim();
    }

    // Une seule tête par image cherche son mur : bien assez pour un mouvement aussi lent.
    void Aim()
    {
        if (heads.Length == 0)
            return;

        nextRay = (nextRay + 1) % heads.Length;
        Transform head = heads[nextRay];
        if (head == null)
            return;

        float size = head.lossyScale.y;
        float far = length * size;
        reach[nextRay] = Physics.Raycast(head.position + head.forward * (lens * size), head.forward, out RaycastHit hit, far, JuiceFx.EnvironmentMask, QueryTriggerInteraction.Ignore)
            ? hit.distance
            : far;
    }

    protected override void Paint(GlowBrush brush)
    {
        if (source == null || (brush.Eye - transform.position).sqrMagnitude > MaxDistance * MaxDistance)
            return;

        Material material = source.sharedMaterial;
        Color color = material != null && material.HasProperty(NeonColorId) ? material.GetColor(NeonColorId) : NeonStyle.Pink;
        float power = brightness * (0.45f + 1.1f * BeatWatch.Pulse);

        for (int i = 0; i < heads.Length; i++)
        {
            Transform head = heads[i];
            if (head == null)
                continue;

            float size = head.lossyScale.y, far = length * size;
            Vector3 forward = head.forward;
            Vector3 from = head.position + forward * (lens * size);
            float part = Mathf.Clamp01(reach[i] / far);
            Vector3 to = from + forward * (far * part);
            float width = Mathf.Lerp(startWidth, endWidth, part) * size;
            Color start = GlowBrush.Light(color, power), end = GlowBrush.Fade(start, 1f - part);

            // Un grand cône doux et un cœur plus serré ; fondu près de la caméra pour ne jamais éblouir.
            brush.Style(0f, 0f, 1.5f, 4f);
            brush.Line(from, to, startWidth * size, width, start, end);
            brush.Style(0.15f, 0f, 1f, 4f);
            brush.Line(from, to, startWidth * 0.45f * size, width * 0.35f, start, end);
            brush.Disc(from, startWidth * 0.9f * size, GlowBrush.Light(color, power * 2.2f));
        }
    }
}
