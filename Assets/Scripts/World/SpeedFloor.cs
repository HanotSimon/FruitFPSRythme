using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Sol accélérateur : emporte tout ce qui est dessus dans le sens de ses flèches (son axe Z).
/// Le joueur garde son élan en le quittant : à lui d'enchaîner avec un saut ou un dash.
/// </summary>
public class SpeedFloor : MonoBehaviour, IMapConfigurable
{
    const float MinSpeed = 12f;
    const float MaxSpeed = 60f;

    [Tooltip("Vitesse ajoutée au joueur, en m/s.")]
    [SerializeField] private float speed = 28f;
    [Tooltip("Vitesse donnée aux fruits, par rapport à celle du joueur.")]
    [Range(0f, 1f)] [SerializeField] private float fruitShare = 0.6f;
    [Tooltip("Zone active (un collider « trigger » posé sur la dalle). Vide = le premier trouvé.")]
    [SerializeField] private BoxCollider zone;
    [SerializeField] private Color color = new Color32(45, 205, 255, 255);

    // Partagé : passer d'une dalle à la suivante ne doit pas rejouer l'entrée à chaque fois.
    static float lastRide = -1f;

    bool riding;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        lastRide = -1f;
    }

    /// <summary>Direction de la poussée.</summary>
    public Vector3 Direction => transform.forward;
    public float Speed => speed;

    void Awake()
    {
        if (zone != null)
            return;

        foreach (BoxCollider box in GetComponentsInChildren<BoxCollider>())
        {
            if (box.isTrigger)
                zone = box;
        }
    }

    void Update()
    {
        PlayerController player = PlayerController.Instance;
        if (player == null || zone == null || Time.timeScale <= 0f)
            return;

        // On regarde où sont ses pieds plutôt que les événements de collision : aucun raté, même à grande vitesse.
        bool on = Holds(player.transform.position + Vector3.up * 0.1f);
        if (on)
        {
            player.Carry(Direction * speed);
            if (!riding && Time.time - lastRide > 0.4f)
                Enter(player);
            lastRide = Time.time;
        }

        riding = on;
    }

    // Vrai si le point est dans la zone, avec le rayon du joueur en plus sur les côtés.
    bool Holds(Vector3 point)
    {
        Transform t = zone.transform;
        Vector3 local = t.InverseTransformPoint(point) - zone.center;
        Vector3 size = t.lossyScale;
        Vector3 half = zone.size * 0.5f;
        return Mathf.Abs(local.y) <= half.y + 0.15f / Mathf.Max(0.01f, Mathf.Abs(size.y))
            && Mathf.Abs(local.x) <= half.x + 0.3f / Mathf.Max(0.01f, Mathf.Abs(size.x))
            && Mathf.Abs(local.z) <= half.z + 0.3f / Mathf.Max(0.01f, Mathf.Abs(size.z));
    }

    void Enter(PlayerController player)
    {
        float power = Mathf.InverseLerp(MinSpeed, MaxSpeed, speed);
        Sfx.Play(SoundId.SpeedFloor, 1f, Mathf.Lerp(0.95f, 1.15f, power));
        Fx.Punch(Mathf.Lerp(7f, 14f, power), 0.5f);
        Fx.Sparks(player.transform.position, -Direction + Vector3.up * 0.4f, color, 14, 8f);
        Fx.Ring(player.Center, Direction, color, 0.5f, 3f, 0.3f);
    }

    // Les fruits marchent tout seuls : on les pousse à chaque pas de la physique.
    private void OnTriggerStay(Collider other)
    {
        if (!enabled || other.CompareTag("Player"))
            return;

        Rigidbody rb = other.attachedRigidbody;
        if (rb == null || rb.isKinematic)
            return;

        Vector3 v = rb.linearVelocity;
        float wanted = speed * fruitShare;
        float along = Vector3.Dot(v, Direction);
        if (along < wanted)
            rb.linearVelocity = v + Direction * Mathf.Min(wanted - along, 90f * Time.fixedDeltaTime);
    }

    // ---------- Réglages dans le créateur ----------

    static readonly ObjectSetting[] MapSettings = { new ObjectSetting("vitesse", "Vitesse", MinSpeed, MaxSpeed, 1f, "m/s") };

    public IEnumerable<ObjectSetting> Settings => MapSettings;

    public float GetSetting(string key)
    {
        return key == "vitesse" ? speed : 0f;
    }

    public void SetSetting(string key, float value)
    {
        if (key == "vitesse")
            speed = Mathf.Clamp(value, MinSpeed, MaxSpeed);
    }
}
