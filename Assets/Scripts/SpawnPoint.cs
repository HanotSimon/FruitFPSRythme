using UnityEngine;

public class SpawnPoint : MonoBehaviour
{
    public GameObject[] fruitPrefabs;

    public float spawnInterval = 2f;

    public bool randomRotation = true;

    public float spawnRadius = 2f;

    [Tooltip("Nombre max d'ennemis vivants issus de ce point (évite que ça déborde).")]
    public int maxAlive = 3;

    void Start()
    {
        InvokeRepeating(nameof(Spawn), Random.Range(0f, 1f), spawnInterval);
    }

    void Spawn()
    {
        if (fruitPrefabs == null || fruitPrefabs.Length == 0)
            return;

        // Les ennemis sont des enfants du SpawnPoint : on compte ceux qui sont encore en vie.
        if (transform.childCount >= maxAlive || EnemyDirector.Alive >= EnemyDirector.maxAliveEnemies)
            return;

        GameObject fruit = fruitPrefabs[Random.Range(0, fruitPrefabs.Length)];

        Vector2 randomCircle = Random.insideUnitCircle * spawnRadius;

        Vector3 spawnPos = transform.position + new Vector3(randomCircle.x, 0f, randomCircle.y);

        // Les ennemis marchent : on les pose sur le sol, et on ne fait rien apparaître dans le vide.
        if (!Physics.Raycast(spawnPos + Vector3.up * 3f, Vector3.down, out RaycastHit ground, 40f, ~0, QueryTriggerInteraction.Ignore))
            return;

        spawnPos = ground.point + Vector3.up * 0.05f;

        Quaternion rotation = transform.rotation;

        if (randomRotation)
            rotation = Quaternion.Euler(0, Random.Range(0, 360f), 0);

        GameObject instance = Instantiate(fruit, spawnPos, rotation, transform);

        // Les prefabs de fruits n'ont pas besoin d'être modifiés : on leur donne leur cerveau ici.
        if (instance.GetComponent<FruitEnemy>() == null)
            instance.AddComponent<FruitEnemy>();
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