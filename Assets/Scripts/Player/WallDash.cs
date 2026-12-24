using UnityEngine;

/// <summary>
/// Wall dash (touche F) : près d'un mur, propulse le joueur le long du mur s'il le longe,
/// ou loin du mur s'il regarde ailleurs. Plus fort en rythme. Un panneau « wall boost » à portée passe en premier.
/// </summary>
public class WallDash : MonoBehaviour
{
    [Tooltip("Distance maximum entre le joueur et le mur, en mètres.")]
    [SerializeField] private float reach = 1.5f;

    [Header("Force de la poussée (m/s)")]
    [SerializeField] private float force = 24f;
    [SerializeField] private float forceGood = 32f;
    [SerializeField] private float forcePerfect = 42f;
    [Tooltip("Freinage : plus c'est petit, plus la glissade est longue.")]
    [SerializeField] private float damping = 2.2f;
    [Tooltip("Petit saut donné en même temps, en m/s.")]
    [SerializeField] private float lift = 5f;
    [SerializeField] private float liftPerfect = 8.5f;
    [Tooltip("Temps minimum entre deux wall dashs. En rythme, il n'y en a pas.")]
    [SerializeField] private float cooldown = 0.7f;

    /// <summary>Un mur ou un wall boost est à portée.</summary>
    public bool InReach { get; private set; }

    PlayerController player;
    WallBoost nearBoost;
    Vector3 wallNormal;
    Vector3 wallPoint;
    float readyTime;
    float nextCheck;

    void Awake()
    {
        player = GetComponent<PlayerController>();
    }

    void Update()
    {
        if (Time.timeScale <= 0f)
            return;

        // Dix fois par seconde suffit pour prévenir l'affichage ; l'appui sur la touche vérifie à nouveau.
        bool pressed = GameInput.Down(GameAction.WallDash);
        if (pressed || Time.time >= nextCheck)
        {
            nextCheck = Time.time + 0.1f;
            nearBoost = WallBoost.Near(player.Center, reach + 1.5f);
            InReach = nearBoost != null || FindWall();
        }

        if (pressed)
            Use();
    }

    void Use()
    {
        BeatResult result = RhythmManager.Instance != null ? RhythmManager.Instance.CheckTiming() : BeatResult.Miss;

        if (!InReach || (Time.time < readyTime && result == BeatResult.Miss))
        {
            Sfx.Play(SoundId.Refused, 0.7f);
            return;
        }

        readyTime = Time.time + (result == BeatResult.Miss ? cooldown : 0.1f);

        // En rythme, le wall dash recharge aussi le dash : de quoi enchaîner les figures.
        if (result != BeatResult.Miss)
            player.SetDashCooldown(0f);

        if (nearBoost != null)
        {
            nearBoost.Use(player);
            return;
        }

        Dash(result);
    }

    void Dash(BeatResult result)
    {
        bool perfect = result == BeatResult.Perfect;

        Vector3 wish = player.WishDirection.sqrMagnitude > 0.01f ? player.WishDirection : transform.forward;
        Vector3 along = Vector3.ProjectOnPlane(wish, wallNormal);
        along.y = 0f;

        // Dos au mur ou regard vers l'extérieur : on s'en éloigne. Sinon on file le long.
        bool away = Vector3.Dot(wish.normalized, wallNormal) > 0.45f || along.sqrMagnitude < 0.04f;
        Vector3 direction = away
            ? (wish.normalized * 0.4f + wallNormal).normalized
            : (along.normalized + wallNormal * 0.12f).normalized;
        direction = Vector3.ProjectOnPlane(direction, Vector3.up).normalized;

        float power = perfect ? forcePerfect : result == BeatResult.Good ? forceGood : force;
        player.Launch(perfect ? liftPerfect : lift);
        player.LaunchHorizontal(direction, power, damping);
        if (!away)
            player.Hang(0.25f);

        Color color = perfect ? NeonStyle.Perfect : result == BeatResult.Good ? NeonStyle.Good : NeonStyle.Violet;
        Sfx.Play(perfect ? SoundId.WallDashPerfect : result == BeatResult.Good ? SoundId.WallDashGood : SoundId.WallDashOff);

        Fx.Ring(wallPoint, wallNormal, color, 0.3f, perfect ? 4.5f : 2.8f, 0.35f);
        Fx.Sparks(wallPoint, wallNormal, color, perfect ? 30 : 14, 10f);
        Fx.Punch(perfect ? 15f : 9f, 0.35f);
        // La caméra se penche à l'opposé du mur.
        Fx.Tilt(Vector3.Dot(wallNormal, transform.right) * -(perfect ? 12f : 8f), 0.45f);
        Fx.Shake(0.3f, 0.15f);
    }

    // Cherche le mur le plus proche dans huit directions.
    bool FindWall()
    {
        Vector3 origin = player.Center;
        float best = float.MaxValue;

        for (int i = 0; i < 8; i++)
        {
            Vector3 direction = Quaternion.Euler(0f, i * 45f, 0f) * transform.forward;
            if (Physics.SphereCast(origin, 0.25f, direction, out RaycastHit hit, reach, JuiceFx.EnvironmentMask, QueryTriggerInteraction.Ignore)
                && Mathf.Abs(hit.normal.y) < 0.4f && hit.distance < best && !(hit.collider is CharacterController))
            {
                best = hit.distance;
                wallNormal = Vector3.ProjectOnPlane(hit.normal, Vector3.up).normalized;
                wallPoint = hit.point;
            }
        }

        return best < float.MaxValue;
    }
}
