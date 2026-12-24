using UnityEngine;

/// <summary>
/// Mesure la vitesse du joueur et en fait un multiplicateur de points : immobile ×1, à fond ×3.
/// Il monte vite et redescend doucement, pour qu'un dash ou un jump pad profite aux beats qui suivent.
/// </summary>
public class SpeedMeter : MonoBehaviour
{
    public static SpeedMeter Instance { get; private set; }

    [Tooltip("En dessous de cette vitesse (m/s), le multiplicateur reste à ×1.")]
    [SerializeField] private float idleSpeed = 2f;
    [Tooltip("Vitesse (m/s) à laquelle le multiplicateur est au maximum.")]
    [SerializeField] private float fullSpeed = 34f;
    [SerializeField] private float maxMultiplier = 3f;
    [Tooltip("Secondes pour monter à la vitesse actuelle.")]
    [SerializeField] private float riseTime = 0.12f;
    [Tooltip("Secondes pour redescendre une fois ralenti.")]
    [SerializeField] private float fallTime = 1.4f;

    Vector3 lastPosition;
    float level;

    /// <summary>Vitesse réelle en m/s.</summary>
    public float Speed { get; private set; }

    /// <summary>De 0 (immobile) à 1 (à fond).</summary>
    public float Level => level;

    /// <summary>De 1 à 3, arrondi au dixième : c'est exactement le nombre affiché.</summary>
    public float Multiplier => Mathf.Round(Mathf.Lerp(1f, maxMultiplier, level) * 10f) / 10f;

    public float MaxMultiplier => maxMultiplier;

    /// <summary>Moyenne depuis le début de la partie, pour l'écran de fin.</summary>
    public float AverageMultiplier => averageTime > 0.01f ? averageSum / averageTime : 1f;

    float averageSum;
    float averageTime;

    void Awake()
    {
        Instance = this;
        lastPosition = transform.position;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    /// <summary>À appeler quand le joueur est déplacé d'un coup (réapparition) : ce n'est pas de la vitesse.</summary>
    public void Teleported()
    {
        lastPosition = transform.position;
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt < 0.0001f)
            return;

        Speed = Mathf.Lerp(Speed, (transform.position - lastPosition).magnitude / dt, 1f - Mathf.Exp(-20f * dt));
        lastPosition = transform.position;

        float target = Mathf.InverseLerp(idleSpeed, fullSpeed, Speed);
        level = Mathf.MoveTowards(level, target, dt / Mathf.Max(0.01f, target > level ? riseTime : fallTime));

        averageSum += Multiplier * dt;
        averageTime += dt;
    }
}
