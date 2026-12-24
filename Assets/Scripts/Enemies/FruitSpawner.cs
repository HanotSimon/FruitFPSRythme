using UnityEngine;

/// <summary>
/// Le rythme d'apparition commun à toute la map (« secondes entre deux fruits »). À chaque fois il choisit un point
/// d'apparition au hasard : de préférence ni sur le joueur, ni toujours le même.
/// Créé par <see cref="EnemyDirector.Configure"/> ; absent si chaque point garde son propre rythme.
/// </summary>
public class FruitSpawner : MonoBehaviour
{
    static FruitSpawner instance;

    /// <summary>Les points d'apparition suivent le rythme de la map, pas le leur.</summary>
    public static bool Active => instance != null;

    float interval;
    float timer;
    bool noPoints;
    SpawnPoint last;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        instance = null;
    }

    /// <summary>Démarre le rythme commun (0 = aucun).</summary>
    public static void Begin(float secondsBetween)
    {
        if (instance != null)
        {
            Destroy(instance.gameObject);
            instance = null;
        }

        if (secondsBetween <= 0f)
            return;

        instance = new GameObject("[Apparitions]").AddComponent<FruitSpawner>();
        instance.interval = Mathf.Max(0.1f, secondsBetween);
        instance.timer = 0.5f;
        instance.noPoints = SpawnPoint.All.Count == 0;
    }

    void Update()
    {
        if (!EnemyDirector.CanSpawn)
            return;

        timer -= Time.deltaTime;
        if (timer > 0f)
            return;

        // Pas de place cette fois : on réessaie vite, sans attendre un tour complet.
        timer = EnemyDirector.IsFull || SpawnOne() ? interval : 0.25f;
    }

    bool SpawnOne()
    {
        SpawnPoint point = Choose();
        if (point != null)
        {
            last = point;
            return point.TrySpawn();
        }

        // Map sans aucun point d'apparition : autour du joueur, pour qu'elle reste jouable.
        PlayerController player = PlayerController.Instance;
        return noPoints && player != null
               && EnemyDirector.TrySpawn(player.transform.position, 24f, null, SpawnPoint.RandomRotation(), false) != null;
    }

    // Tirage au sort où chaque point a plus ou moins de chances.
    SpawnPoint Choose()
    {
        float total = 0f;
        foreach (SpawnPoint point in SpawnPoint.All)
            total += Chance(point);

        float pick = Random.value * total;
        foreach (SpawnPoint point in SpawnPoint.All)
        {
            float chance = Chance(point);
            if (chance <= 0f)
                continue;

            pick -= chance;
            if (pick <= 0f)
                return point;
        }

        return null;
    }

    float Chance(SpawnPoint point)
    {
        if (point.AliveCount >= point.maxAlive)
            return 0f;

        float chance = point == last ? 0.2f : 1f;
        PlayerController player = PlayerController.Instance;
        if (player != null)
        {
            // Un grand cercle a toujours un bord loin du joueur : c'est lui qui compte.
            float reach = Vector3.Distance(player.transform.position, point.transform.position) + point.spawnRadius;
            if (reach < FruitTuning.Instance.minPlayerDistance)
                chance *= 0.08f;
        }

        return chance;
    }
}
