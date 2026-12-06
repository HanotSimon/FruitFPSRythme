using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Règles de victoire / défaite d'un niveau :
///  - DÉFAITE : les PV du joueur tombent à 0.
///  - VICTOIRE : la musique est terminée ET le score atteint <see cref="LevelData.requiredScore"/>.
///  - DÉFAITE aussi si la musique se termine sans avoir atteint le score demandé.
/// Créé automatiquement par le <see cref="LevelManager"/> ; l'écran de fin est généré par code.
/// </summary>
public class GameStateManager : MonoBehaviour
{
    public enum State { Playing, Won, Lost }

    public static GameStateManager Instance { get; private set; }

    public State Current { get; private set; } = State.Playing;
    public int RequiredScore { get; private set; }

    PlayerHealth health;
    PlayerController player;
    GameObject endScreen;

    static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Instance = null;
    }

    /// <summary>Crée le gestionnaire pour le niveau donné.</summary>
    public static GameStateManager Create(LevelData level)
    {
        GameObject go = new GameObject("GameStateManager");
        GameStateManager manager = go.AddComponent<GameStateManager>();
        manager.RequiredScore = level != null ? Mathf.Max(0, level.requiredScore) : 0;
        return manager;
    }

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        // Une partie (re)commence toujours à vitesse normale, son actif et curseur verrouillé.
        Time.timeScale = 1f;
        AudioListener.pause = false;

        player = FindAnyObjectByType<PlayerController>();

        // PlayerSplat.Get() ajoute le joueur "touchable" ET ses PV (voir PlayerSplat.Awake).
        PlayerSplat splat = PlayerSplat.Get();
        if (splat != null)
            health = splat.GetComponent<PlayerHealth>();

        if (health != null)
            health.Died += OnPlayerDied;

        if (ScoreManager.Instance != null)
            ScoreManager.Instance.SetTarget(RequiredScore);
    }

    void OnDestroy()
    {
        if (health != null)
            health.Died -= OnPlayerDied;

        if (Instance == this)
            Instance = null;
    }

    void Update()
    {
        if (Current == State.Playing)
        {
            RhythmManager rhythm = RhythmManager.Instance;
            if (rhythm != null && rhythm.SongFinished)
            {
                int score = ScoreManager.Instance != null ? ScoreManager.Instance.GetScore() : 0;
                if (score >= RequiredScore)
                    EndGame(State.Won);
                else
                    EndGame(State.Lost);
            }

            return;
        }

        // Écran de fin : R ou Entrée pour rejouer.
        Keyboard kb = Keyboard.current;
        if (kb != null && (kb.rKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
            Restart();
    }

    void OnPlayerDied()
    {
        if (Current == State.Playing)
            EndGame(State.Lost);
    }

    void EndGame(State result)
    {
        Current = result;

        if (player != null)
            player.enabled = false;

        if (RhythmManager.Instance != null)
            RhythmManager.Instance.StopJudging();

        Time.timeScale = 0f;
        AudioListener.pause = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        BuildEndScreen(result);
    }

    void Restart()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // ---------- Écran de fin ----------

    void BuildEndScreen(State result)
    {
        int score = ScoreManager.Instance != null ? ScoreManager.Instance.GetScore() : 0;
        bool died = health != null && health.IsDead;

        string title;
        string subtitle;
        Color titleColor;

        if (result == State.Won)
        {
            title = "VICTOIRE !";
            subtitle = "Musique terminée, objectif atteint";
            titleColor = new Color32(236, 206, 128, 255);
        }
        else if (died)
        {
            title = "GAME OVER";
            subtitle = "Les fruits ont eu ta peau";
            titleColor = new Color32(232, 72, 96, 255);
        }
        else
        {
            title = "SCORE INSUFFISANT";
            subtitle = "La musique est finie, mais il t'en fallait plus";
            titleColor = new Color32(232, 72, 96, 255);
        }

        endScreen = new GameObject("EndScreenCanvas", typeof(Canvas), typeof(CanvasScaler));
        Canvas canvas = endScreen.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = endScreen.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = ReferenceResolution;
        scaler.matchWidthOrHeight = 0.5f;

        // Fond assombri
        GameObject dim = new GameObject("Dim", typeof(RectTransform), typeof(Image));
        dim.transform.SetParent(endScreen.transform, false);
        RectTransform dimRect = dim.GetComponent<RectTransform>();
        dimRect.anchorMin = Vector2.zero;
        dimRect.anchorMax = Vector2.one;
        dimRect.offsetMin = dimRect.offsetMax = Vector2.zero;
        Image dimImage = dim.GetComponent<Image>();
        dimImage.color = new Color(0.05f, 0.02f, 0.06f, 0.78f);
        dimImage.raycastTarget = false;

        CreateText("Title", title, 120, FontStyles.Bold, titleColor, new Vector2(0f, 150f));
        CreateText("Subtitle", subtitle, 40, FontStyles.Normal, Color.white, new Vector2(0f, 50f));

        string scoreLine = "Score : " + score.ToString("N0", CultureInfo.InvariantCulture);
        if (RequiredScore > 0)
            scoreLine += " / " + RequiredScore.ToString("N0", CultureInfo.InvariantCulture);
        CreateText("Score", scoreLine, 56, FontStyles.Bold, Color.white, new Vector2(0f, -40f));

        CreateText("Hint", "Appuie sur R ou Entrée pour rejouer", 34, FontStyles.Italic,
                   new Color(1f, 1f, 1f, 0.75f), new Vector2(0f, -170f));
    }

    void CreateText(string name, string content, float size, FontStyles style, Color color, Vector2 position)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(endScreen.transform, false);

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(1500f, size * 1.4f);

        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = content;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.outlineWidth = 0.2f;
        tmp.outlineColor = new Color32(20, 10, 20, 255);
        tmp.raycastTarget = false;
    }
}
