using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Panneau fixé à un mur : la touche F, à côté de lui, propulse le joueur loin du mur (voir <see cref="WallDash"/>).
/// Le panneau est couché contre son mur : son axe Y montre la direction de la poussée.
/// </summary>
public class WallBoost : MonoBehaviour, IMapConfigurable
{
    // Freinage d'une poussée qui dure une seconde (voir PlayerController.LaunchHorizontal).
    const float DampingForOneSecond = 2.5f;

    [Tooltip("Vitesse de départ du joueur, en m/s.")]
    [SerializeField] private float launchPlayerForce = 20f;
    [SerializeField] private float launchOtherForce = 10f;
    [Tooltip("Freinage de la poussée : plus c'est grand, plus elle s'éteint vite (5 = une demi-seconde).")]
    [SerializeField] private float boostDuration = 3f;

    [Header("Ressenti")]
    [Tooltip("Petit saut donné en même temps, en m/s.")]
    [SerializeField] private float lift = 6f;
    [Tooltip("Force en plus quand on appuie en rythme (0,2 = +20 %).")]
    [Range(0f, 1f)] [SerializeField] private float rhythmBonus = 0.2f;
    [Tooltip("La partie qui s'écrase et pulse. Vide = l'objet lui-même.")]
    [SerializeField] private Transform panel;
    [SerializeField] private Color color = new Color32(138, 77, 255, 255);

    static readonly List<WallBoost> All = new List<WallBoost>();

    SpringBody body;
    Collider zone;
    float inReachUntil;
    float glow;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        All.Clear();
    }

    /// <summary>Le panneau le plus proche de ce point, ou null si aucun n'est à portée. Le panneau trouvé se met à pulser.</summary>
    public static WallBoost Near(Vector3 position, float distance)
    {
        WallBoost best = null;
        float bestSqr = distance * distance;

        foreach (WallBoost boost in All)
        {
            if (boost.zone == null)
                continue;
            // De l'autre côté du mur, le panneau ne sert à rien.
            if (Vector3.Dot(position - boost.transform.position, boost.transform.up) < -0.3f)
                continue;

            float sqr = (boost.zone.ClosestPoint(position) - position).sqrMagnitude;
            if (sqr <= bestSqr)
            {
                bestSqr = sqr;
                best = boost;
            }
        }

        if (best != null)
            best.inReachUntil = Time.time + 0.2f;
        return best;
    }

    void Awake()
    {
        // La zone de contact est le collider « trigger » ; un panneau peut aussi en avoir un solide.
        foreach (Collider c in GetComponentsInChildren<Collider>())
        {
            if (zone == null || c.isTrigger)
                zone = c;
        }
    }

    void OnEnable()
    {
        All.Add(this);
    }

    void OnDisable()
    {
        All.Remove(this);
    }

    void Start()
    {
        body = new SpringBody(gameObject, panel);
    }

    void Update()
    {
        // À portée : il bat vite et brille, impossible de rater le moment d'appuyer.
        glow = Mathf.MoveTowards(glow, Time.time < inReachUntil ? 1f : 0f, Time.deltaTime * 6f);
        float throb = 0.5f + 0.5f * Mathf.Sin(Time.time * 14f);
        float pulse = RhythmManager.Instance != null ? RhythmManager.Instance.BeatPulse : 0f;
        body.Tick(glow * throb * 0.25f + pulse * 0.05f, 1f + pulse * 0.3f + glow * (0.6f + throb), Time.deltaTime);
    }

    /// <summary>Propulse le joueur loin du mur, un peu dans la direction où il veut aller.</summary>
    public void Use(PlayerController player)
    {
        BeatResult result = RhythmManager.Instance != null ? RhythmManager.Instance.CheckTiming(out _) : BeatResult.Miss;
        bool inRhythm = result != BeatResult.Miss;
        float force = launchPlayerForce * (inRhythm ? 1f + rhythmBonus : 1f);

        Vector3 normal = transform.up;
        Vector3 flat = Vector3.ProjectOnPlane(normal, Vector3.up);

        if (flat.magnitude > 0.35f)
        {
            // Le joueur garde la main sur l'angle de sortie, mais ne peut pas repartir dans le mur.
            Vector3 wish = Vector3.ProjectOnPlane(player.WishDirection, flat.normalized);
            wish.y = 0f;
            Vector3 direction = (flat.normalized + wish * 0.45f).normalized;

            player.Launch(lift + Mathf.Max(0f, normal.y) * force * 0.5f);
            player.LaunchHorizontal(direction, force, boostDuration);
            player.Hang(0.2f);
        }
        else
        {
            // Posé à plat au sol : il sert de tremplin.
            player.Launch(Mathf.Min(force * 0.4f, 45f));
        }

        Color light = !inRhythm ? color : result == BeatResult.Perfect ? NeonStyle.Perfect : NeonStyle.Good;
        if (body != null)
            body.Hit(1f);
        Sfx.Play(SoundId.WallBoost, 1f, inRhythm ? 1.1f : 1f);
        Fx.Ring(transform.position, normal, light, 0.6f, inRhythm ? 8f : 5.5f, 0.45f);
        Fx.Ring(player.Center, normal, light, 0.4f, 3f, 0.3f);
        Fx.Sparks(transform.position, normal, light, inRhythm ? 36 : 20, 14f);
        Fx.Flash(transform.position + normal, light, 12f, 8f, 0.2f);
        Fx.Lightning(transform.position, player.Center, light, 0.25f, 0.2f);
        Fx.Punch(inRhythm ? 18f : 13f, 0.45f);
        Fx.Shake(0.45f, 0.2f);
        // La caméra se penche à l'opposé du mur.
        Fx.Tilt(Vector3.Dot(normal, player.transform.right) * -9f, 0.45f);
    }

    // Le joueur, lui, choisit son moment avec la touche F. Les fruits sont projetés dès qu'ils touchent le panneau.
    private void OnTriggerEnter(Collider other)
    {
        if (!enabled || other.CompareTag("Player"))
            return;

        Rigidbody rb = other.attachedRigidbody;
        if (rb == null || rb.isKinematic)
            return;

        Vector3 push = transform.up * (launchOtherForce / Mathf.Max(0.1f, rb.mass));
        FruitEnemy fruit = rb.GetComponent<FruitEnemy>();
        if (fruit != null)
        {
            if (!fruit.IsAlive)
                return;
            fruit.Knock(push + Vector3.up * 5f);
        }
        else
        {
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            rb.AddForce(push, ForceMode.VelocityChange);
        }

        if (body != null)
            body.Hit(0.7f);
        Sfx.PlayAt(SoundId.WallBoost, transform.position, 0.5f, 0.85f);
        Fx.Ring(transform.position, transform.up, color, 0.6f, 4f, 0.35f);
        Fx.Sparks(transform.position, transform.up, color, 10, 9f);
    }

    // ---------- Réglages dans le créateur ----------

    static readonly ObjectSetting[] MapSettings =
    {
        new ObjectSetting("force", "Force", 20f, 140f, 5f, "m/s"),
        new ObjectSetting("duree", "Durée", 0.2f, 2f, 0.1f, "s")
    };

    public IEnumerable<ObjectSetting> Settings => MapSettings;

    public float GetSetting(string key)
    {
        switch (key)
        {
            case "force": return launchPlayerForce;
            case "duree": return DampingForOneSecond / Mathf.Max(0.1f, boostDuration);
            default: return 0f;
        }
    }

    public void SetSetting(string key, float value)
    {
        if (key == "force")
        {
            float share = launchPlayerForce > 0.1f ? launchOtherForce / launchPlayerForce : 0.8f;
            launchPlayerForce = Mathf.Clamp(value, 20f, 140f);
            launchOtherForce = launchPlayerForce * share;
        }
        else if (key == "duree")
        {
            boostDuration = DampingForOneSecond / Mathf.Clamp(value, 0.2f, 2f);
        }
    }
}
