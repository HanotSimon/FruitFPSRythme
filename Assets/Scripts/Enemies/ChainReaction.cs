using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Les explosions de fruits et leurs réactions en chaîne. Chaque fruit explosif touché explose à son tour un peu
/// après, pour que l'œil suive la propagation : un éclair relie les deux, la couleur change, le son monte d'un cran.
/// Les réglages sont dans <see cref="FruitTuning"/>. Créé tout seul à la première explosion.
/// </summary>
public class ChainReaction : MonoBehaviour
{
    /// <summary>Une réaction : du premier fruit qui explose au dernier touché.</summary>
    public class Chain
    {
        public bool scores;         // commencée en rythme : elle rapporte des points
        public int fruits;          // morts dans cette réaction, le premier compris
        public int explosions;
        public int pending;         // mèches allumées et fruits touchés pas encore tombés
        public Vector3 place;       // dernière explosion
        public int shown;           // dernier nombre affiché
        public float showAt;
    }

    class Fuse
    {
        public FruitEnemy fruit;
        public ExplosiveFruit body;
        public Chain chain;
        public int depth;
        public float start;
        public float duration;
    }

    class Hit
    {
        public FruitEnemy fruit;
        public Chain chain;
        public int depth;
        public Vector3 source;
        public float time;
    }

    // Un fruit que le souffle va projeter, s'il n'est pas mort avant.
    struct Gust
    {
        public FruitEnemy fruit;
        public Vector3 velocity;
        public float time;
    }

    // Gamme pentatonique mineure : n'importe quelle suite sonne juste.
    static readonly int[] Scale = { 0, 3, 5, 7, 10, 12, 15, 17, 19, 22, 24 };
    static readonly Color[] Colors = { NeonStyle.Orange, NeonStyle.Pink, NeonStyle.Violet, NeonStyle.Cyan };

    // Explosions complètes par demi-seconde ; au-delà, version allégée (ondes et étincelles).
    const int MaxFullEffects = 4;
    const float WaveSpeed = 75f;

    static ChainReaction instance;

    readonly List<Fuse> fuses = new List<Fuse>();
    readonly List<Hit> hits = new List<Hit>();
    readonly List<Gust> gusts = new List<Gust>();
    readonly List<Chain> chains = new List<Chain>();
    readonly List<FruitEnemy> around = new List<FruitEnemy>();
    readonly float[] fullEffects = new float[MaxFullEffects];
    int nextFullEffect;
    float nextHitStop;

    // Poussée du joueur gardée le temps d'un dash : elle ne doit pas l'interrompre.
    Vector3 pushDirection;
    float pushForce;
    float pushUntil = -1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        instance = null;
    }

    /// <summary>La réaction qui est en train de tuer un fruit rapporte-t-elle des points ? Un tir hors rythme tue sans points, sa réaction aussi.</summary>
    public static bool Scoring { get; private set; } = true;

    /// <summary>Un fruit explosif vient de mourir : sa mèche est allumée.</summary>
    /// <param name="chain">La réaction qui l'a touché, ou null s'il en commence une.</param>
    public static void Ignite(FruitEnemy fruit, ExplosiveFruit body, Chain chain, int depth, KillCause cause)
    {
        if (instance == null)
        {
            instance = new GameObject("[Réactions en chaîne]").AddComponent<ChainReaction>();
            for (int i = 0; i < instance.fullEffects.Length; i++)
                instance.fullEffects[i] = -10f;
        }

        instance.Light(fruit, body, chain, depth, cause);
    }

    static Color ColorOf(int depth)
    {
        return Colors[depth % Colors.Length];
    }

    void Light(FruitEnemy fruit, ExplosiveFruit body, Chain chain, int depth, KillCause cause)
    {
        bool first = chain == null;
        if (first)
        {
            chain = new Chain { place = fruit.Center, scores = GameStateManager.CountsInRhythm(cause) };
            chains.Add(chain);
        }

        FruitTuning tuning = FruitTuning.Instance;
        float duration = first ? tuning.fuseTime : tuning.chainDelay;
        // Touchés par la même explosion, les plus éloignés partent un peu après les autres.
        if (!first)
            duration += Vector3.Distance(chain.place, fruit.Center) / Mathf.Max(1f, tuning.blastRadius) * 0.06f;

        chain.pending++;
        chain.fruits++;
        fuses.Add(new Fuse { fruit = fruit, body = body, chain = chain, depth = depth, start = Time.time, duration = Mathf.Max(0.01f, duration) });
        body.Swell(0f, ColorOf(depth));
    }

    // ---------- Boucle ----------

    void Update()
    {
        for (int i = fuses.Count - 1; i >= 0; i--)
        {
            Fuse fuse = fuses[i];
            float progress = (Time.time - fuse.start) / fuse.duration;

            if (progress < 1f && fuse.fruit != null)
            {
                fuse.body.Swell(progress, ColorOf(fuse.depth));
                continue;
            }

            fuses.RemoveAt(i);
            if (fuse.fruit != null)
                Explode(fuse);
            fuse.chain.pending--;
        }

        for (int i = hits.Count - 1; i >= 0; i--)
        {
            Hit hit = hits[i];
            if (Time.time < hit.time)
                continue;

            hits.RemoveAt(i);
            Strike(hit);
            hit.chain.pending--;
        }

        for (int i = gusts.Count - 1; i >= 0; i--)
        {
            Gust gust = gusts[i];
            if (Time.time < gust.time)
                continue;

            gusts.RemoveAt(i);
            if (gust.fruit != null && gust.fruit.IsAlive)
                gust.fruit.Knock(gust.velocity);
        }

        for (int i = chains.Count - 1; i >= 0; i--)
        {
            Chain chain = chains[i];
            ShowCount(chain);

            if (chain.pending <= 0)
            {
                chains.RemoveAt(i);
                Finish(chain);
            }
        }

        PushPlayer();
    }

    // ---------- Explosion ----------

    void Explode(Fuse fuse)
    {
        FruitTuning tuning = FruitTuning.Instance;
        FruitEnemy fruit = fuse.fruit;
        Chain chain = fuse.chain;
        Vector3 center = fruit.Center;
        Color color = ColorOf(fuse.depth);

        chain.explosions++;
        chain.place = center;
        chain.showAt = Time.time + 0.16f;

        Effects(center, color, chain.explosions - 1);
        JuiceFx.Burst(center, Vector3.up, fruit.Juice, fruit.Flesh, 1.8f);

        // Copie : tuer ou projeter des fruits change la liste.
        around.Clear();
        around.AddRange(EnemyDirector.All);
        float knockRadius = tuning.blastRadius * Mathf.Max(1f, tuning.knockRadiusFactor);

        foreach (FruitEnemy other in around)
        {
            if (other == null || !other.IsAlive || IsTargeted(other))
                continue;

            float distance = other.DistanceTo(center);
            if (distance <= tuning.blastRadius)
            {
                // Le souffle met un instant à arriver. Les explosifs, eux, attendent déjà leur mèche.
                hits.Add(new Hit
                {
                    fruit = other,
                    chain = chain,
                    depth = fuse.depth + 1,
                    source = center,
                    time = Time.time + (other.IsExplosive ? 0f : distance / WaveSpeed)
                });
                chain.pending++;
            }
            else if (distance <= knockRadius)
            {
                float strength = Mathf.Lerp(1f, 0.55f, Mathf.InverseLerp(tuning.blastRadius, knockRadius, distance));
                Vector3 velocity = (Away(center, other.Center) + Vector3.up * 0.45f) * (tuning.blastKnockSpeed * strength);

                // Le souffle arrive après l'explosion suivante : projeter tout de suite les fruits éloignés
                // les mettrait hors de portée, et la réaction en chaîne s'éteindrait.
                gusts.Add(new Gust { fruit = other, velocity = velocity, time = Time.time + tuning.chainDelay * 1.3f + 0.04f });
            }
        }

        EnemyProjectile.BurstInSphere(center, tuning.blastRadius);
        PreparePush(center);
        Destroy(fruit.gameObject);
    }

    bool IsTargeted(FruitEnemy fruit)
    {
        foreach (Hit hit in hits)
        {
            if (hit.fruit == fruit)
                return true;
        }

        return false;
    }

    void Strike(Hit hit)
    {
        FruitEnemy fruit = hit.fruit;
        if (fruit == null || !fruit.IsAlive)
            return;

        Scoring = hit.chain.scores;
        if (fruit.IsExplosive)
        {
            Fx.Lightning(hit.source, fruit.Center, ColorOf(hit.depth), 0.45f, 0.3f);
            // Il sera compté quand sa mèche s'allume.
            fruit.KillInChain(Away(hit.source, fruit.Center), hit.chain, hit.depth);
            return;
        }

        hit.chain.fruits++;
        fruit.Kill(Away(hit.source, fruit.Center) + Vector3.up * 0.4f, KillCause.FruitExplosion);
    }

    static Vector3 Away(Vector3 from, Vector3 to)
    {
        Vector3 flat = Vector3.ProjectOnPlane(to - from, Vector3.up);
        return flat.sqrMagnitude > 0.01f ? flat.normalized : Vector3.up;
    }

    // ---------- Effets ----------

    void Effects(Vector3 center, Color color, int index)
    {
        float radius = FruitTuning.Instance.blastRadius;
        float near = Nearness(center);

        if (Time.time - fullEffects[nextFullEffect] > 0.5f)
        {
            fullEffects[nextFullEffect] = Time.time;
            nextFullEffect = (nextFullEffect + 1) % fullEffects.Length;
            Fx.Explosion(center, radius, color);
        }
        else
        {
            Fx.Ring(center, Vector3.up, color, 1f, radius, 0.4f);
            Fx.Sparks(center, Vector3.zero, color, 14, 14f);
            Fx.Flash(center, color, radius * 2f, 8f, 0.2f);
        }

        // Le premier coup est lourd, les suivants plus secs : dix explosions ne doivent pas noyer l'image.
        Fx.Shake(Mathf.Lerp(0.12f, index == 0 ? 0.85f : 0.55f, near), index == 0 ? 0.4f : 0.25f);

        if (near > 0.15f && Time.unscaledTime >= nextHitStop)
        {
            Fx.HitStop(index == 0 ? 0.06f : 0.025f);
            nextHitStop = Time.unscaledTime + 0.22f;
        }

        if (index == 0)
        {
            Sfx.PlayAt(SoundId.Explosion, center);
            return;
        }

        int semitones = Scale[Mathf.Min(index, Scale.Length - 1)];
        Sfx.PlayAt(SoundId.ChainExplosion, center, 1f, Mathf.Pow(2f, semitones / 12f));
    }

    /// <summary>1 au contact, 0 à 50 m.</summary>
    static float Nearness(Vector3 place)
    {
        PlayerController player = PlayerController.Instance;
        return player == null ? 0.5f : Mathf.Clamp01(1f - Vector3.Distance(player.Center, place) / 50f);
    }

    void ShowCount(Chain chain)
    {
        if (chain.fruits < 2 || chain.fruits == chain.shown || Time.time < chain.showAt)
            return;

        // Un seul texte par explosion, quand tous ses fruits sont tombés.
        chain.shown = chain.fruits;
        chain.showAt = Time.time + 0.12f;
        Color color = ColorOf(Mathf.Max(0, chain.explosions - 1));
        Fx.WorldText(chain.place + Vector3.up * 5f, "CHAÎNE ×" + chain.fruits, color, Mathf.Min(2.6f, 1f + 0.16f * chain.fruits));
    }

    void Finish(Chain chain)
    {
        // Tout seul, ce n'est pas une réaction en chaîne.
        if (chain.fruits < 2)
            return;

        chain.showAt = 0f;
        ShowCount(chain);
        EnemyDirector.AnnounceChain(chain.fruits, chain.place);

        bool playing = GameStateManager.Instance == null || GameStateManager.Instance.Current == GameStateManager.State.Playing;
        if (playing && chain.scores && ScoreManager.Instance != null)
            ScoreManager.Instance.AddBonus(FruitTuning.Instance.chainBonusPerFruit * (chain.fruits - 1), "RÉACTION EN CHAÎNE ×" + chain.fruits);
    }

    // ---------- Saut sur l'explosion ----------

    void PreparePush(Vector3 center)
    {
        FruitTuning tuning = FruitTuning.Instance;
        PlayerController player = PlayerController.Instance;
        if (player == null || tuning.playerPush <= 0f || tuning.playerPushRadius <= 0f)
            return;

        // Distance à plat : le centre d'un fruit est à trois mètres du sol, sinon on ne serait jamais « tout près ».
        Vector3 away = player.Center - center;
        float height = Mathf.Max(0f, Mathf.Abs(away.y) - 3f);
        away.y = 0f;
        float distance = Mathf.Sqrt(away.sqrMagnitude + height * height);
        if (distance > tuning.playerPushRadius)
            return;

        pushDirection = away.sqrMagnitude > 0.05f ? away.normalized : player.transform.forward;
        pushForce = tuning.playerPush * Mathf.Lerp(1f, 0.6f, distance / tuning.playerPushRadius);
        pushUntil = Time.time + 0.35f;
    }

    void PushPlayer()
    {
        PlayerController player = PlayerController.Instance;
        if (Time.time > pushUntil || player == null || player.IsDashing)
            return;

        pushUntil = -1f;
        // Même hauteur de saut quelle que soit la gravité de la map (20 m/s² est la valeur habituelle).
        float lift = pushForce * Mathf.Sqrt(Mathf.Max(1f, Mathf.Abs(player.gravity)) / 20f);
        player.Launch(lift);
        player.LaunchHorizontal(pushDirection, pushForce, 2.5f);
        Fx.Punch(10f, 0.35f);
    }
}
