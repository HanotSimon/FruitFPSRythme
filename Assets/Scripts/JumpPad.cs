using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tremplin : propulse le joueur et les fruits vers le haut. En rythme, il envoie plus haut.
/// </summary>
public class JumpPad : MonoBehaviour, IMapConfigurable
{
    /// <summary>Hauteur gagnée en rythme : la force est multipliée par ce nombre.</summary>
    public const float RhythmBonus = 1.25f;

    const float MinForce = 8f;
    const float MaxForce = 45f;

    [Tooltip("Vitesse de départ du joueur vers le haut, en m/s.")]
    [SerializeField] private float launchPlayerForce = 20f;
    [Tooltip("Vitesse de départ des fruits vers le haut, en m/s.")]
    [SerializeField] private float launchOtherForce = 10f;

    [Header("Ressenti")]
    [Tooltip("La partie qui s'écrase. Vide = l'objet lui-même.")]
    [SerializeField] private Transform plate;
    [SerializeField] private Color color = new Color32(150, 255, 70, 255);
    [Tooltip("Gonflement sur chaque beat, pour attirer l'œil.")]
    [Range(0f, 0.3f)] [SerializeField] private float beatSwell = 0.08f;

    SpringBody body;
    float nextPlayerLaunch;
    // Un fruit a plusieurs colliders : il ne doit sauter qu'une fois par passage.
    readonly Dictionary<Rigidbody, float> nextLaunch = new Dictionary<Rigidbody, float>();

    /// <summary>Hauteur atteinte (en mètres) pour une force et une gravité (m/s², positive) données.</summary>
    public static float HeightFor(float force, float gravity)
    {
        return force * force / (2f * Mathf.Max(0.1f, Mathf.Abs(gravity)));
    }

    /// <summary>Force nécessaire pour atteindre une hauteur (l'inverse de <see cref="HeightFor"/>).</summary>
    public static float ForceFor(float height, float gravity)
    {
        return Mathf.Clamp(Mathf.Sqrt(2f * Mathf.Abs(gravity) * Mathf.Max(0f, height)), MinForce, MaxForce);
    }

    /// <summary>Force réglée pour le joueur, hors bonus de rythme.</summary>
    public float Force => launchPlayerForce;

    void Start()
    {
        body = new SpringBody(gameObject, plate);
    }

    void Update()
    {
        float pulse = RhythmManager.Instance != null ? RhythmManager.Instance.BeatPulse : 0f;
        body.Tick(pulse * beatSwell, 1f + pulse * 0.4f, Time.deltaTime);
    }

    private void OnTriggerEnter(Collider other)
    {
        Touch(other);
    }

    // Rattrape celui qui est resté posé dessus (fin d'un finisher, fruit poussé par un autre).
    private void OnTriggerStay(Collider other)
    {
        Touch(other);
    }

    void Touch(Collider other)
    {
        if (!enabled || body == null)
            return;

        if (other.CompareTag("Player"))
        {
            if (Time.time < nextPlayerLaunch)
                return;

            PlayerController player = other.GetComponent<PlayerController>();
            if (player != null)
            {
                nextPlayerLaunch = Time.time + 0.35f;
                LaunchPlayer(player);
            }

            return;
        }

        Rigidbody rb = other.attachedRigidbody;
        if (rb != null && !rb.isKinematic && (!nextLaunch.TryGetValue(rb, out float ready) || Time.time >= ready))
        {
            if (nextLaunch.Count > 32)
                nextLaunch.Clear();
            nextLaunch[rb] = Time.time + 0.4f;
            LaunchOther(rb);
        }
    }

    void LaunchPlayer(PlayerController player)
    {
        BeatResult result = RhythmManager.Instance != null ? RhythmManager.Instance.CheckTiming(out _) : BeatResult.Miss;
        bool inRhythm = result != BeatResult.Miss;
        float force = launchPlayerForce * (inRhythm ? RhythmBonus : 1f);
        player.Launch(force);

        Color light = !inRhythm ? color : result == BeatResult.Perfect ? NeonStyle.Perfect : NeonStyle.Good;
        float power = Mathf.InverseLerp(MinForce, MaxForce, force);

        body.Hit(1f);
        Sfx.Play(SoundId.JumpPad, 1f, inRhythm ? 1.12f : 1f);
        Fx.Ring(transform.position, transform.up, light, 0.8f, inRhythm ? 7f : 4.5f, 0.45f);
        if (inRhythm)
            Fx.Ring(transform.position + transform.up * 0.6f, transform.up, light, 0.4f, 3.5f, 0.6f);
        Fx.Sparks(transform.position, transform.up, light, inRhythm ? 30 : 16, 6f + power * 10f);
        Fx.Flash(transform.position + transform.up, light, 9f, inRhythm ? 9f : 5f, 0.2f);
        // Le champ de vision s'ouvre d'autant plus qu'on part vite.
        Fx.Punch(Mathf.Lerp(6f, 15f, power) + (inRhythm ? 4f : 0f), 0.45f);
        Fx.Shake(0.2f + power * 0.2f, 0.15f);
    }

    void LaunchOther(Rigidbody rb)
    {
        Vector3 v = rb.linearVelocity;
        rb.linearVelocity = new Vector3(v.x, Mathf.Max(v.y, launchOtherForce), v.z);

        body.Hit(0.6f);
        Sfx.PlayAt(SoundId.JumpPad, transform.position, 0.45f, 0.85f);
        Fx.Ring(transform.position, transform.up, color, 0.6f, 3f, 0.35f);
        Fx.Sparks(transform.position, transform.up, color, 6, 6f);
    }

    // ---------- Réglages dans le créateur ----------

    static readonly ObjectSetting[] MapSettings = { new ObjectSetting("force", "Force", MinForce, MaxForce, 1f, "m/s") };

    public IEnumerable<ObjectSetting> Settings => MapSettings;

    public float GetSetting(string key)
    {
        return key == "force" ? launchPlayerForce : 0f;
    }

    public void SetSetting(string key, float value)
    {
        if (key != "force")
            return;

        // Les fruits suivent, à moitié : ils restent à portée de tir.
        float share = launchPlayerForce > 0.1f ? launchOtherForce / launchPlayerForce : 0.5f;
        launchPlayerForce = Mathf.Clamp(value, MinForce, MaxForce);
        launchOtherForce = launchPlayerForce * share;
    }
}
