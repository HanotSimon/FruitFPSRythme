using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Ce qui arrive au joueur quand un fruit le touche : perte de PV (voir <see cref="PlayerHealth"/>, mort à 0 PV),
/// une grosse éclaboussure de jus à l'écran, un petit coup de coude et 2 secondes d'immunité
/// pendant lesquelles les ennemis se calment.
///
/// Se branche tout seul sur le joueur (voir <see cref="Get"/>), mais on peut aussi l'ajouter à la main
/// sur l'objet Player et lui donner un RectTransform + un Sprite pour personnaliser l'écran.
/// </summary>
public class PlayerSplat : MonoBehaviour
{
    static PlayerSplat instance;

    [Header("Dégâts")]
    [Tooltip("PV perdus à chaque touche (le joueur meurt à 0 PV, voir PlayerHealth).")]
    [SerializeField] private int damagePerHit = 1;

    [Header("Confort de jeu")]
    [Tooltip("Après une touche, le joueur est intouchable pendant ce temps.")]
    [SerializeField] private float immunitySeconds = 2f;
    [Tooltip("Après une touche, aucun ennemi ne démarre d'attaque pendant ce temps.")]
    [SerializeField] private float enemyGraceSeconds = 2.5f;
    [Tooltip("Petit coup de coude (0 = aucun). Gardé faible pour ne jamais pousser dans le vide.")]
    [SerializeField] private float knockbackForce = 6f;
    [SerializeField] private float knockbackDamping = 6f;
    [Tooltip("Points retirés au score quand on est touché (0 = aucune pénalité).")]
    [SerializeField] private int scorePenalty = 0;

    [Header("Éclaboussure à l'écran")]
    [Tooltip("Optionnel : conteneur dans un Canvas. S'il est vide, un Canvas est créé automatiquement.")]
    [SerializeField] private RectTransform overlayRoot;
    [Tooltip("Optionnel : sprite de tache. S'il est vide, une tache organique est générée.")]
    [SerializeField] private Sprite blobSprite;
    [SerializeField] private float holdTime = 0.7f;
    [SerializeField] private float fadeTime = 1.8f;

    class ScreenBlob
    {
        public RectTransform rect;
        public Image image;
        public float age;
        public float drip;
        public float targetScale;
    }

    readonly List<ScreenBlob> blobs = new List<ScreenBlob>();

    PlayerController controller;
    PlayerHealth health;
    CharacterController character;
    CameraShake cameraShake;
    float immuneUntil;
    bool shaking;

    static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        instance = null;
    }

    /// <summary>Renvoie le PlayerSplat du joueur, en l'ajoutant s'il n'existe pas encore. Null s'il n'y a pas de joueur.</summary>
    public static PlayerSplat Get()
    {
        if (instance != null)
            return instance;

        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player == null)
            return null;

        instance = player.GetComponent<PlayerSplat>();
        if (instance == null)
            instance = player.gameObject.AddComponent<PlayerSplat>();

        return instance;
    }

    public CharacterController Character => character;
    public bool IsImmune => Time.time < immuneUntil;
    public Vector3 Center => character != null ? character.bounds.center : transform.position;
    public float FootY => character != null ? character.bounds.min.y : transform.position.y;

    void Awake()
    {
        instance = this;
        controller = GetComponent<PlayerController>();
        character = GetComponent<CharacterController>();
        cameraShake = GetComponentInChildren<CameraShake>();

        // L'alerte "bouge !" va avec le reste du retour visuel de touche.
        if (GetComponent<DangerWarning>() == null)
            gameObject.AddComponent<DangerWarning>();

        // Points de vie + affichage en bas à gauche.
        health = GetComponent<PlayerHealth>();
        if (health == null)
            health = gameObject.AddComponent<PlayerHealth>();
    }

    /// <summary>
    /// Tente d'éclabousser le joueur. Renvoie false s'il est encore dans sa période d'immunité.
    /// </summary>
    public bool TrySplat(Vector3 sourcePosition, Color color)
    {
        if (Time.time < immuneUntil)
            return false;

        // Déjà mort : plus rien ne compte (l'écran de fin est affiché).
        if (health != null && health.IsDead)
            return false;

        immuneUntil = Time.time + immunitySeconds;

        // Chaque touche coûte des PV ; à 0 PV le GameStateManager affiche le GAME OVER.
        if (health != null)
            health.TakeDamage(damagePerHit);
        EnemyDirector.NotifyPlayerHit(enemyGraceSeconds);

        if (controller != null && knockbackForce > 0f)
        {
            Vector3 away = transform.position - sourcePosition;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f)
                away = -transform.forward;

            controller.LaunchHorizontal(away.normalized, knockbackForce, knockbackDamping);
        }

        if (cameraShake != null && !shaking)
            StartCoroutine(ShakeRoutine());

        if (scorePenalty > 0 && ScoreManager.Instance != null)
            ScoreManager.Instance.AddScore(-scorePenalty);

        SpawnScreenSplat(color);
        return true;
    }

    IEnumerator ShakeRoutine()
    {
        shaking = true;
        yield return cameraShake.Shake(0.18f, 0.06f);
        shaking = false;
    }

    // ---------- Écran ----------

    void Update()
    {
        float dt = Time.deltaTime;

        for (int i = blobs.Count - 1; i >= 0; i--)
        {
            ScreenBlob b = blobs[i];
            b.age += dt;

            // Apparition en "pop"
            float popK = Mathf.Clamp01(b.age / 0.12f);
            float pop = popK < 1f ? Mathf.Sin(popK * Mathf.PI * 0.5f) * 1.12f : Mathf.Lerp(1.12f, 1f, Mathf.Clamp01((b.age - 0.12f) / 0.1f));
            b.rect.localScale = Vector3.one * (b.targetScale * pop);

            // La tache coule doucement
            b.rect.anchoredPosition += Vector2.down * (b.drip * dt);

            float fade = Mathf.Clamp01((b.age - holdTime) / fadeTime);
            Color c = b.image.color;
            c.a = (1f - fade) * 0.88f;
            b.image.color = c;

            if (b.age >= holdTime + fadeTime)
            {
                Destroy(b.rect.gameObject);
                blobs.RemoveAt(i);
            }
        }
    }

    void SpawnScreenSplat(Color color)
    {
        EnsureOverlay();
        if (overlayRoot == null)
            return;

        // 1 grosse tache, 3 moyennes, 4 petites. Le centre de l'écran reste dégagé pour viser.
        float[] sizes = { 1f, 0.55f, 0.5f, 0.45f, 0.24f, 0.2f, 0.18f, 0.15f };
        foreach (float s in sizes)
        {
            while (blobs.Count >= 24)
            {
                Destroy(blobs[0].rect.gameObject);
                blobs.RemoveAt(0);
            }

            GameObject go = new GameObject("ScreenBlob", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(overlayRoot, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);

            float pixels = 420f * s;
            rect.sizeDelta = Vector2.one * pixels;
            rect.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            rect.anchoredPosition = RandomScreenPosition(pixels);

            Image image = go.GetComponent<Image>();
            image.sprite = blobSprite != null ? blobSprite : GetDefaultBlobSprite();
            image.raycastTarget = false;
            Color tint = JuiceFx.Vary(color, 0.1f);
            tint.a = 0.88f;
            image.color = tint;

            blobs.Add(new ScreenBlob
            {
                rect = rect,
                image = image,
                targetScale = Random.Range(0.85f, 1.1f),
                drip = Random.Range(8f, 45f) * (1.3f - s)
            });
        }
    }

    static Vector2 RandomScreenPosition(float blobSize)
    {
        Vector2 half = ReferenceResolution * 0.5f;
        Vector2 pos = Vector2.zero;

        for (int attempt = 0; attempt < 12; attempt++)
        {
            pos = new Vector2(Random.Range(-half.x, half.x), Random.Range(-half.y, half.y));

            // zone du viseur
            bool nearCenter = Mathf.Abs(pos.x) < 150f + blobSize * 0.3f && Mathf.Abs(pos.y) < 120f + blobSize * 0.3f;
            if (!nearCenter)
                break;
        }

        return pos;
    }

    void EnsureOverlay()
    {
        if (overlayRoot != null)
            return;

        GameObject go = new GameObject("SplatOverlay", typeof(Canvas), typeof(CanvasScaler));
        go.transform.SetParent(transform, false);

        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        // Sous le HUD (ordre 0) : le HUD rythmique reste toujours lisible.
        canvas.sortingOrder = -50;

        CanvasScaler scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = ReferenceResolution;
        scaler.matchWidthOrHeight = 0.5f;

        overlayRoot = go.GetComponent<RectTransform>();
    }

    // ---------- Sprite de tache généré ----------

    static Sprite defaultBlob;

    static Sprite GetDefaultBlobSprite()
    {
        if (defaultBlob != null)
            return defaultBlob;

        const int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;

        float phase1 = Random.value * 6.28f;
        float phase2 = Random.value * 6.28f;
        Color[] pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f;
                float dy = (y + 0.5f) / size * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float angle = Mathf.Atan2(dy, dx);

                // Contour irrégulier : un cercle déformé par quelques ondulations
                float radius = 0.72f + 0.11f * Mathf.Sin(angle * 3f + phase1) + 0.07f * Mathf.Sin(angle * 5f + phase2);
                float alpha = Mathf.Clamp01((radius - d) * 10f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();

        defaultBlob = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        return defaultBlob;
    }
}
