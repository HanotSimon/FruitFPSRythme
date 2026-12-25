using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Chef d'orchestre des ennemis : il décide QUI a le droit d'attaquer et QUAND,
/// pour que le jeu reste fun et jamais injuste.
///  - peu d'attaquants en même temps
///  - un délai minimum entre deux attaques
///  - une trêve après chaque touche sur le joueur
///  - un plafond d'ennemis vivants
///
/// Il applique aussi les réglages de fruits de la map : combien, lesquels, à quel rythme, quelle part d'explosifs.
/// </summary>
public static class EnemyDirector
{
    public static int maxSimultaneousAttackers = 2;
    public static float minDelayBetweenAttacks = 1.1f;
    public static int maxAliveEnemies = 8;

    static readonly List<FruitEnemy> all = new List<FruitEnemy>();
    static readonly HashSet<FruitEnemy> attackers = new HashSet<FruitEnemy>();
    static float nextAttackTime;
    static float noAttackUntil;

    // Apparitions de la partie en cours
    static readonly List<GameObject> allowed = new List<GameObject>();
    static float explosiveShare;
    static float explosiveDebt;         // monte à chaque fruit ; quand elle déborde, le suivant est explosif
    static float explosiveThreshold;
    static GameObject lastPrefab;

    public static IReadOnlyList<FruitEnemy> All => all;
    /// <summary>Fruits en vie.</summary>
    public static int Alive => all.Count;
    /// <summary>Nombre total de fruits de la map (0 = sans limite).</summary>
    public static int Total { get; private set; }
    public static int SpawnedCount { get; private set; }
    public static int KilledCount { get; private set; }
    /// <summary>Fruits encore à tuer (-1 = sans limite).</summary>
    public static int Remaining => Total > 0 ? Mathf.Max(0, Total - KilledCount) : -1;
    /// <summary>Tous les fruits de la map sont apparus, et plus aucun n'est en vie.</summary>
    public static bool AllCleared => Total > 0 && SpawnedCount >= Total && Alive == 0;

    /// <summary>Une réaction en chaîne vient de finir (nombre de fruits, lieu de la dernière explosion). Toujours 2 fruits ou plus.</summary>
    public static event System.Action<int, Vector3> ChainFinished;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        all.Clear();
        ChainFinished = null;
        ResetGame();
    }

    static void ResetGame()
    {
        // Fruits de la partie d'avant, détruits avec leur scène.
        all.RemoveAll(fruit => fruit == null);
        attackers.Clear();
        allowed.Clear();
        nextAttackTime = 0f;
        noAttackUntil = 0f;
        lastPrefab = null;
        Total = SpawnedCount = KilledCount = 0;
        mapChooses = false;
        explosiveShare = 0f;
        explosiveDebt = Random.Range(0.2f, 0.5f);
        explosiveThreshold = 0.8f;
    }

    /// <summary>Applique les réglages de fruits de la map, au début de chaque partie (une fois la map construite).</summary>
    public static void Configure(FruitSettings settings)
    {
        ResetGame();
        if (settings == null)
            return;

        Total = Mathf.Max(0, settings.total);
        maxAliveEnemies = Mathf.Max(1, settings.maxAlive);
        explosiveShare = Mathf.Clamp01(settings.explosiveShare);
        mapChooses = settings.types != null && settings.types.Count > 0;
        FindAllowed(settings.types);

        // 0 : chaque point garde son rythme. Sinon un seul rythme pour toute la map.
        FruitSpawner.Begin(settings.spawnInterval);
    }

    static void FindAllowed(List<string> types)
    {
        if (GameAssets.Instance == null)
            return;

        foreach (FruitEntry entry in GameAssets.Instance.fruits)
        {
            if (entry.prefab != null && (types == null || types.Count == 0 || types.Contains(entry.id)))
                allowed.Add(entry.prefab);
        }

        // Une map qui ne cite que des fruits inconnus garde quand même des ennemis.
        if (allowed.Count == 0 && types != null && types.Count > 0)
            FindAllowed(null);
    }

    public static void Register(FruitEnemy enemy)
    {
        if (!all.Contains(enemy))
            all.Add(enemy);
    }

    public static void Unregister(FruitEnemy enemy)
    {
        all.Remove(enemy);
        attackers.Remove(enemy);
    }

    /// <summary>Un fruit vient de mourir : il ne compte plus parmi les vivants.</summary>
    public static void CountDeath(FruitEnemy enemy)
    {
        KilledCount++;
        Unregister(enemy);
    }

    public static void AnnounceChain(int fruits, Vector3 place)
    {
        ChainFinished?.Invoke(fruits, place);
    }

    /// <summary>En dessous de cette hauteur, un fruit est tombé hors de l'arène.</summary>
    public static float KillHeight => LevelManager.CurrentMap != null ? LevelManager.CurrentMap.killHeight : -60f;

    // ---------- Apparitions ----------

    /// <summary>La partie est lancée : ni en chargement, ni terminée, ni dans le créateur de maps.</summary>
    public static bool CanSpawn =>
        LevelManager.CurrentMap != null && !LevelManager.Loading
        && GameStateManager.Instance != null && GameStateManager.Instance.Current == GameStateManager.State.Playing;

    /// <summary>Plus de place pour un fruit de plus (trop en vie, ou tous ceux de la map sont déjà apparus).</summary>
    public static bool IsFull => Alive >= maxAliveEnemies || (Total > 0 && SpawnedCount >= Total);

    /// <summary>Fait apparaître un fruit au hasard dans un cercle.</summary>
    /// <param name="prefabs">Fruits possibles (vide = ceux de la map).</param>
    /// <param name="rotation">Orientation à l'arrivée.</param>
    /// <param name="throughWalls">Accepte une place séparée du centre par un mur.</param>
    /// <returns>Null si ce n'est pas le moment ou s'il n'y a pas la place.</returns>
    public static FruitEnemy TrySpawn(Vector3 center, float radius, GameObject[] prefabs, Quaternion rotation, bool throughWalls)
    {
        if (!CanSpawn || IsFull)
            return null;

        GameObject prefab = PickPrefab(prefabs);
        if (prefab == null)
            return null;

        FruitSpace.Size size = FruitSpace.Size.Of(prefab);
        if (!FruitSpace.FindSpawn(center, radius, size, throughWalls, out Vector3 ground))
            return null;

        float drop = FruitSpace.Headroom(ground, size, FruitTuning.Instance.dropHeight);
        GameObject go = Object.Instantiate(prefab, ground + Vector3.up * (size.footGap + 0.05f + drop), rotation);

        // Les prefabs de fruits n'ont pas besoin d'être modifiés : on leur donne leur cerveau ici.
        FruitEnemy fruit = go.GetComponent<FruitEnemy>();
        if (fruit == null)
            fruit = go.AddComponent<FruitEnemy>();

        fruit.DropIn(ground);
        if (NextIsExplosive())
            fruit.MakeExplosive();

        SpawnedCount++;
        return fruit;
    }

    // Les fruits choisis dans les réglages de la map passent avant la liste d'un point d'apparition.
    static bool mapChooses;

    static GameObject PickPrefab(GameObject[] prefabs)
    {
        bool own = !mapChooses && prefabs != null && prefabs.Length > 0;
        int count = own ? prefabs.Length : allowed.Count;
        if (count == 0)
            return null;

        // Un deuxième tirage si c'est encore le même : plus de variété, sans suite prévisible.
        GameObject pick = null;
        for (int i = 0; i < 2; i++)
        {
            int index = Random.Range(0, count);
            pick = own ? prefabs[index] : allowed[index];
            if (pick != lastPrefab)
                break;
        }

        lastPrefab = pick;
        return pick;
    }

    // Répartition régulière : la part demandée s'accumule à chaque fruit, et le seuil bouge un peu pour qu'on ne puisse
    // pas compter. Ni longue série sans aucun, ni paquet d'explosifs.
    static bool NextIsExplosive()
    {
        if (explosiveShare <= 0f)
            return false;
        if (explosiveShare >= 1f)
            return true;

        explosiveDebt += explosiveShare;
        if (explosiveDebt < explosiveThreshold)
            return false;

        explosiveDebt -= 1f;
        explosiveThreshold = Random.Range(0.6f, 1.2f);
        return true;
    }

    // ---------- Attaques ----------

    /// <summary>Demande l'autorisation de commencer une attaque.</summary>
    public static bool TryBeginAttack(FruitEnemy enemy)
    {
        if (attackers.Contains(enemy)) return true;
        if (Time.time < noAttackUntil) return false;
        if (Time.time < nextAttackTime) return false;
        if (attackers.Count >= maxSimultaneousAttackers) return false;

        attackers.Add(enemy);
        nextAttackTime = Time.time + minDelayBetweenAttacks * Random.Range(0.8f, 1.4f);
        return true;
    }

    public static void EndAttack(FruitEnemy enemy)
    {
        attackers.Remove(enemy);
    }

    /// <summary>Renvoie l'attaque la plus imminente qui va toucher le joueur à sa position actuelle.</summary>
    public static bool TryGetThreat(PlayerSplat player, out FruitEnemy source, out float timeLeft)
    {
        source = null;
        timeLeft = float.MaxValue;

        foreach (FruitEnemy enemy in all)
        {
            if (enemy.TryGetThreat(player, out float t) && t < timeLeft)
            {
                timeLeft = t;
                source = enemy;
            }
        }

        return source != null;
    }

    /// <summary>Le joueur vient d'être touché : tout le monde se calme un moment.</summary>
    public static void NotifyPlayerHit(float graceSeconds)
    {
        noAttackUntil = Mathf.Max(noAttackUntil, Time.time + graceSeconds);
    }
}
