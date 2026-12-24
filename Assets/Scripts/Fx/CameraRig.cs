using UnityEngine;

/// <summary>
/// Tout ce qui bouge la caméra en plus du joueur : secousses, coups de zoom, inclinaison, et champ de vision
/// qui s'ouvre avec la vitesse. Se pose tout seul sur la caméra qui porte <see cref="CameraShake"/>.
///
/// Le joueur écrit la rotation de la caméra dans Update. On ajoute nos décalages juste avant le rendu, puis on les
/// retire au début de l'image suivante : la visée n'est jamais faussée, et la caméra ne dérive jamais.
/// </summary>
[DefaultExecutionOrder(-5000)]
[RequireComponent(typeof(Camera))]
public class CameraRig : MonoBehaviour
{
    public static CameraRig Instance { get; private set; }

    [Header("Secousses (à pleine force)")]
    [Tooltip("Tangage, lacet et roulis, en degrés.")]
    [SerializeField] private Vector3 shakeAngles = new Vector3(4.2f, 4.2f, 6.5f);
    [Tooltip("Déplacement, en mètres.")]
    [SerializeField] private float shakeDistance = 0.22f;
    [Tooltip("Rapidité du tremblement.")]
    [SerializeField] private float shakeSpeed = 23f;

    [Header("Champ de vision")]
    [Tooltip("Degrés ajoutés à pleine vitesse.")]
    [SerializeField] private float speedWidening = 9f;
    [Tooltip("Limites des coups de zoom, en degrés.")]
    [SerializeField] private float punchIn = 22f;
    [SerializeField] private float punchOut = 28f;

    // Un coup qui monte puis s'éteint. On en suit quelques-uns à la fois, dans un tableau fixe.
    struct Kick
    {
        public float force;
        public float age;
        public float duration;
    }

    readonly Kick[] shakes = new Kick[6];
    readonly Kick[] punches = new Kick[6];
    readonly Kick[] tilts = new Kick[4];

    Camera view;
    Vector3 cleanPosition;
    Quaternion cleanRotation;
    bool moved;
    float widening;
    float noiseTime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Instance = null;
    }

    void Awake()
    {
        Instance = this;
        view = GetComponent<Camera>();
        view.fieldOfView = GameSettings.Current.fieldOfView;
    }

    void OnDisable()
    {
        Clean();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    // ---------- Ce que demandent les effets ----------

    /// <param name="strength">De 0 à 1. Une secousse rappelée à chaque image reste stable au lieu de s'additionner.</param>
    public void Shake(float strength, float duration)
    {
        Add(shakes, Mathf.Clamp01(strength), duration);
    }

    /// <summary>Écart de champ de vision, en degrés : positif = élan, négatif = coup de zoom.</summary>
    public void Punch(float degrees, float duration)
    {
        Add(punches, degrees, duration);
    }

    /// <summary>Penche la caméra, en degrés (positif = vers la droite).</summary>
    public void Tilt(float degrees, float duration)
    {
        Add(tilts, degrees, duration);
    }

    // Range un coup : à la place d'un coup semblable, sinon d'un coup fini, sinon du plus faible restant.
    static void Add(Kick[] kicks, float force, float duration)
    {
        if (Mathf.Approximately(force, 0f) || duration <= 0f)
            return;

        int chosen = 0;
        float weakest = float.MaxValue;
        for (int i = 0; i < kicks.Length; i++)
        {
            Kick kick = kicks[i];
            bool running = kick.age < kick.duration;
            float left = running ? Mathf.Abs(kick.force) * (1f - kick.age / kick.duration) : -1f;

            if (running && Mathf.Abs(kick.force - force) < 0.03f)
            {
                chosen = i;
                break;
            }

            if (left < weakest)
            {
                weakest = left;
                chosen = i;
            }
        }

        kicks[chosen] = new Kick { force = force, duration = duration };
    }

    // ---------- Boucle ----------

    // Tout premier script de l'image : le joueur retrouve la caméra telle qu'il l'a laissée.
    void Update()
    {
        Clean();
    }

    void Clean()
    {
        if (!moved)
            return;

        moved = false;
        transform.localPosition = cleanPosition;
        transform.localRotation = cleanRotation;
    }

    // Temps réel : la caméra tremble aussi pendant un arrêt sur image, c'est là qu'il frappe. En pause, tout se fige.
    void LateUpdate()
    {
        float dt = Time.timeScale > 0f ? Mathf.Min(Time.unscaledDeltaTime, 0.05f) : 0f;

        cleanPosition = transform.localPosition;
        cleanRotation = transform.localRotation;
        moved = true;

        float comfort = Mathf.Max(0f, GameSettings.Current.cameraShake);
        float shake = ShakeAmount(dt) * comfort;
        float roll = Sum(tilts, dt, 0.22f) * Mathf.Min(1f, comfort);

        noiseTime += dt * shakeSpeed;
        Vector3 wobble = new Vector3(Noise(0.3f), Noise(7.7f), Noise(15.1f));
        Vector3 slide = new Vector3(Noise(23.9f), Noise(31.3f), 0f);

        transform.localRotation = cleanRotation
            * Quaternion.Euler(Vector3.Scale(wobble, shakeAngles) * shake)
            * Quaternion.Euler(0f, 0f, -Mathf.Clamp(roll, -25f, 25f));
        transform.localPosition = cleanPosition + cleanRotation * (slide * (shakeDistance * shake));

        FieldOfView(dt);
    }

    void FieldOfView(float dt)
    {
        float speed = SpeedMeter.Instance != null ? SpeedMeter.Instance.Level : 0f;
        widening = Mathf.Lerp(widening, speed * speedWidening, 1f - Mathf.Exp(-5f * dt));

        float punch = Mathf.Clamp(Sum(punches, dt, 0.16f), -punchIn, punchOut);
        view.fieldOfView = Mathf.Clamp(GameSettings.Current.fieldOfView + widening + punch, 20f, 140f);
    }

    // Les secousses s'additionnent en énergie : deux petites ne font pas une grosse.
    float ShakeAmount(float dt)
    {
        float energy = 0f;
        for (int i = 0; i < shakes.Length; i++)
        {
            if (shakes[i].age >= shakes[i].duration)
                continue;

            float left = 1f - shakes[i].age / shakes[i].duration;
            float force = shakes[i].force * (0.35f + 0.65f * left) * Mathf.Min(1f, left * 4f);
            energy += force * force;
            shakes[i].age += dt;
        }

        return Mathf.Min(1f, Mathf.Sqrt(energy));
    }

    static float Sum(Kick[] kicks, float dt, float peak)
    {
        float total = 0f;
        for (int i = 0; i < kicks.Length; i++)
        {
            if (kicks[i].age >= kicks[i].duration)
                continue;

            kicks[i].age += dt;
            total += kicks[i].force * FxEase.Bump(kicks[i].age / kicks[i].duration, peak);
        }

        return total;
    }

    // Bruit doux entre -1 et 1 : ça tremble sans sauter d'une image à l'autre.
    float Noise(float row)
    {
        return Mathf.Clamp(Mathf.PerlinNoise(noiseTime, row) * 2.4f - 1.2f, -1f, 1f);
    }
}
