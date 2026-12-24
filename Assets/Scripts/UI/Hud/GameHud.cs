using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tout l'affichage pendant une partie, assemblé par code : <see cref="Create"/> suffit, la scène n'a rien à fournir.
/// Chaque élément a son script dans le dossier UI/Hud ; pour en ajouter un, une ligne dans <see cref="Build"/>.
/// </summary>
public class GameHud : MonoBehaviour
{
    public static GameHud Instance { get; private set; }

    /// <summary>Les cercles des beats, autour du viseur (remplis par <see cref="BeatmapRenderer"/>).</summary>
    public BeatUI Circles { get; private set; }
    /// <summary>La jauge de vitesse, en arc sous le viseur.</summary>
    public SpeedGauge Gauge { get; private set; }

    // Trois couches : autour du viseur, sur les bords, et par-dessus tout le reste.
    // Chacune a son propre Canvas : les cercles qui bougent sans cesse ne font pas recalculer le score.
    public Transform Center => center.transform;
    public Transform Info => info.transform;
    public Transform Front => front.transform;

    CanvasGroup center;
    CanvasGroup info;
    CanvasGroup front;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Instance = null;
    }

    /// <summary>Crée l'affichage, ou renvoie celui qui existe déjà.</summary>
    public static GameHud Create()
    {
        if (Instance == null)
            new GameObject("GameHud").AddComponent<GameHud>();
        return Instance;
    }

    // ---------- Construction ----------

    void Awake()
    {
        Instance = this;

        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Build();
    }

    void Build()
    {
        center = HudKit.Layer("Centre", transform);
        info = HudKit.Layer("Infos", transform);
        front = HudKit.Layer("Devant", transform);
        center.alpha = info.alpha = 0f;

        Circles = NeonGraphic.Create<BeatUI>("Cercles", Center);
        Gauge = NeonGraphic.Create<SpeedGauge>("Vitesse", Center);
        NeonGraphic.Create<CrosshairView>("Viseur", Center);

        ScorePanel.Create(Info);
        BonusFeed.Create(Info);
        ComboView.Create(Info);
        SongProgress.Create(Info);
        ActionBar.Create(Info);

        Countdown.Create(Front);
        LoadingView.Create(Front);
    }

    void Start()
    {
        // Ces trois-là viennent d'habitude de la scène, avec leurs réglages. S'ils manquent, le jeu marche quand même.
        if (BeatmapRenderer.Instance == null)
            gameObject.AddComponent<BeatmapRenderer>();
        if (UIFeedback.Instance == null)
            gameObject.AddComponent<UIFeedback>();
        if (ScoreManager.Instance == null)
            gameObject.AddComponent<ScoreManager>();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    // ---------- Chaque image ----------

    // L'affichage apparaît quand la partie commence et s'efface quand elle est finie : place à l'écran de fin.
    void LateUpdate()
    {
        GameStateManager game = GameStateManager.Instance;
        bool playing = game != null && game.Current == GameStateManager.State.Playing;
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

        center.alpha = Mathf.MoveTowards(center.alpha, playing ? 1f : 0f, dt * 4f);
        info.alpha = Mathf.MoveTowards(info.alpha, playing ? 1f : 0f, dt * 2.5f);
    }
}
