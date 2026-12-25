using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Un endroit où les fruits apparaissent. Selon la map, il suit son propre rythme (« spawnInterval ») ou celui de
/// toute la map (voir <see cref="FruitSpawner"/>). Les règles communes sont dans <see cref="EnemyDirector"/>.
/// </summary>
public class SpawnPoint : MonoBehaviour, IMapConfigurable
{
    [Tooltip("Fruits possibles ici. Vide = ceux autorisés par la map.")]
    public GameObject[] fruitPrefabs;

    public float spawnInterval = 2f;

    public bool randomRotation = true;

    public float spawnRadius = 2f;

    [Tooltip("Nombre max d'ennemis vivants issus de ce point (évite que ça déborde).")]
    public int maxAlive = 3;

    static readonly List<SpawnPoint> points = new List<SpawnPoint>();
    readonly List<FruitEnemy> mine = new List<FruitEnemy>();
    float timer;
    int failures;

    /// <summary>Tous les points actifs de la map.</summary>
    public static IReadOnlyList<SpawnPoint> All => points;

    /// <summary>Fruits encore en vie apparus ici.</summary>
    public int AliveCount
    {
        get
        {
            for (int i = mine.Count - 1; i >= 0; i--)
            {
                if (mine[i] == null || !mine[i].IsAlive)
                    mine.RemoveAt(i);
            }

            return mine.Count;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        points.Clear();
    }

    void OnEnable()
    {
        points.Add(this);
        // Les points ne partent pas tous en même temps.
        timer = Random.Range(0f, 1f);
    }

    void OnDisable()
    {
        points.Remove(this);
    }

    void Update()
    {
        if (FruitSpawner.Active || !EnemyDirector.CanSpawn)
            return;

        timer -= Time.deltaTime;
        if (timer > 0f)
            return;

        timer = Mathf.Max(0.1f, spawnInterval);
        TrySpawn();
    }

    /// <summary>
    /// Le nombre de fruits que ce point peut entretenir. Si la map en demande plus que la somme de ses points,
    /// chacun prend sa part : « 30 fruits en même temps » doit vraiment en donner 30.
    /// </summary>
    public int Limit => FruitSpawner.Active
        ? Mathf.Max(maxAlive, Mathf.CeilToInt(EnemyDirector.maxAliveEnemies / (float)Mathf.Max(1, points.Count)))
        : maxAlive;

    /// <summary>Fait apparaître un fruit ici. Faux s'il n'y a pas la place.</summary>
    public bool TrySpawn()
    {
        if (AliveCount >= Limit || EnemyDirector.IsFull)
            return false;

        // Un point posé dans un recoin finit par accepter les places derrière un mur, plutôt que de ne servir à rien.
        FruitEnemy fruit = EnemyDirector.TrySpawn(transform.position, spawnRadius, fruitPrefabs,
            randomRotation ? RandomRotation() : Quaternion.Euler(0f, transform.eulerAngles.y, 0f), failures >= 6);

        if (fruit == null)
        {
            failures++;
            return false;
        }

        failures = 0;
        mine.Add(fruit);
        return true;
    }

    public static Quaternion RandomRotation()
    {
        return Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
    }

    // ---------- Créateur de maps ----------

    const string RadiusKey = "rayon";
    const string MaxKey = "max";

    static readonly ObjectSetting[] MapSettings =
    {
        new ObjectSetting(RadiusKey, "Rayon", 0f, 20f, 0.5f, "m"),
        new ObjectSetting(MaxKey, "Fruits en même temps", 1f, 10f)
    };

    public IEnumerable<ObjectSetting> Settings => MapSettings;

    public float GetSetting(string key)
    {
        switch (key)
        {
            case RadiusKey: return spawnRadius;
            case MaxKey: return maxAlive;
            default: return 0f;
        }
    }

    public void SetSetting(string key, float value)
    {
        switch (key)
        {
            case RadiusKey: spawnRadius = Mathf.Clamp(value, 0f, 20f); break;
            case MaxKey: maxAlive = Mathf.Clamp(Mathf.RoundToInt(value), 1, 10); break;
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;

        int segments = 40;
        float angleStep = 360f / segments;

        Vector3 previousPoint = transform.position + new Vector3(spawnRadius, 0, 0);

        for (int i = 1; i <= segments; i++)
        {
            float angle = i * angleStep * Mathf.Deg2Rad;

            Vector3 nextPoint = transform.position + new Vector3(
                Mathf.Cos(angle) * spawnRadius,
                0f,
                Mathf.Sin(angle) * spawnRadius
            );

            Gizmos.DrawLine(previousPoint, nextPoint);
            previousPoint = nextPoint;
        }
    }
}
