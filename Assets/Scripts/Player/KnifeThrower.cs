using UnityEngine;

/// <summary>
/// Lancer de couteau (clic droit). Lancé en rythme (proche de n'importe quel beat), le couteau se charge :
/// il explose à l'impact et tue autour de lui. Hors rythme, il ne tue que le fruit qu'il touche.
/// </summary>
public class KnifeThrower : MonoBehaviour
{
    public static KnifeThrower Instance { get; private set; }

    [Tooltip("Secondes entre deux couteaux.")]
    [SerializeField] private float cooldown = 0.8f;
    [Tooltip("Recharge après un lancer Perfect.")]
    [SerializeField] private float cooldownPerfect = 0.35f;
    [Tooltip("Vitesse du couteau, en m/s.")]
    [SerializeField] private float speed = 62f;
    [Tooltip("Rayon de l'explosion (m) d'un lancer Good, puis Perfect.")]
    [SerializeField] private float radiusGood = 6f;
    [SerializeField] private float radiusPerfect = 9f;

    PlayerController player;
    float readyTime;
    float currentCooldown = 1f;

    /// <summary>De 1 (vient d'être lancé) à 0 (prêt).</summary>
    public float CooldownLeft => Mathf.Clamp01((readyTime - Time.time) / currentCooldown);

    void Awake()
    {
        Instance = this;
        player = GetComponent<PlayerController>();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void Update()
    {
        if (Time.timeScale <= 0f || !GameInput.Down(GameAction.Knife))
            return;

        if (Time.time < readyTime)
        {
            Sfx.Play(SoundId.Refused, 0.7f);
            return;
        }

        Throw();
    }

    void Throw()
    {
        BeatResult result = RhythmManager.Instance != null ? RhythmManager.Instance.CheckTiming() : BeatResult.Miss;

        currentCooldown = Mathf.Max(0.05f, result == BeatResult.Perfect ? cooldownPerfect : cooldown);
        readyTime = Time.time + currentCooldown;

        // Part de la main gauche, mais vise le centre de l'écran.
        Transform eye = player.cameraTransform;
        Vector3 hand = eye.right * -0.45f + eye.up * -0.2f + eye.forward * 0.6f;
        Vector3 from = eye.position + hand;
        if (Physics.Raycast(eye.position, hand.normalized, hand.magnitude + 0.1f, JuiceFx.EnvironmentMask, QueryTriggerInteraction.Ignore))
            from = eye.position;    // collé à un mur : le couteau part du centre pour ne pas naître dedans

        Vector3 aim = eye.position + eye.forward * AimDistance(eye);

        float radius = result == BeatResult.Perfect ? radiusPerfect : result == BeatResult.Good ? radiusGood : 0f;
        ThrownKnife.Launch(from, (aim - from).normalized, speed, radius, result);

        Sfx.Play(SoundId.KnifeThrow);
        Fx.Tilt(3f, 0.2f);
        Fx.Punch(result == BeatResult.Miss ? 2f : 4f, 0.2f);
    }

    // Distance de ce qui est sous le viseur : la trajectoire du couteau y rejoint celle du regard.
    static float AimDistance(Transform eye)
    {
        const float far = 60f;

        float distance = far;
        if (Physics.Raycast(eye.position, eye.forward, out RaycastHit wall, far, JuiceFx.EnvironmentMask, QueryTriggerInteraction.Ignore))
            distance = wall.distance;
        if (Physics.Raycast(eye.position, eye.forward, out RaycastHit fruit, distance, ~JuiceFx.EnvironmentMask, QueryTriggerInteraction.Collide))
            distance = fruit.distance;

        return Mathf.Max(3f, distance);
    }
}
