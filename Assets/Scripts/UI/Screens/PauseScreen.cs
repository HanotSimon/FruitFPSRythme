using TMPro;
using UnityEngine;

/// <summary>Menu pause : reprendre, recommencer, options, quitter.</summary>
public static class PauseScreen
{
    static ResumeCount countdown;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        countdown = null;
    }

    public static void Show()
    {
        HideCountdown();
        UiScreen.Open<PauseView>();
    }

    /// <summary>Compte à rebours affiché avant que la partie reparte.</summary>
    public static void ShowCountdown(float seconds)
    {
        HideCountdown();
        countdown = ResumeCount.Create(seconds);
    }

    /// <summary>Annule ce compte à rebours (le joueur a changé de fenêtre pendant qu'il tournait).</summary>
    public static void HideCountdown()
    {
        if (countdown != null)
            Object.Destroy(countdown.gameObject);
        countdown = null;
    }
}

/// <summary>L'écran de pause. À droite, où en est la partie et le rappel des touches.</summary>
public class PauseView : UiScreen
{
    static readonly (GameAction action, string label)[] Keys =
    {
        (GameAction.Shoot, "Tirer"),
        (GameAction.Dash, "Dash"),
        (GameAction.Finisher, "Finisher"),
        (GameAction.Hold, "Action longue"),
        (GameAction.Knife, "Couteau"),
        (GameAction.WallDash, "Wall dash"),
        (GameAction.Jump, "Sauter")
    };

    protected override void Build(RectTransform root)
    {
        NeonUI.Veil(root, 0.82f);
        NeonUI.Title(root, "PAUSE", 130f).Place(TextAnchor.UpperLeft, 150f, 110f, 760f, 150f);
        NeonUI.Bolt(root, NeonStyle.Pink).Place(TextAnchor.UpperLeft, 150f, 268f, 560f, 22f);

        RectTransform menu = NeonUI.Column(root, 16f).Place(TextAnchor.UpperLeft, 150f, 330f, 560f, 500f);
        Big(menu, "REPRENDRE", UiIcon.Play, ButtonStyle.Primary, Resume);
        Big(menu, "RECOMMENCER", UiIcon.Refresh, ButtonStyle.Normal, GameSession.Restart);
        Big(menu, "OPTIONS", UiIcon.Gear, ButtonStyle.Normal, () => Open<OptionsPanel>());
        if (GameSession.IsTest)
            Big(menu, "RETOUR À L'ÉDITEUR", UiIcon.Pencil, ButtonStyle.Normal, GameSession.Leave);
        else
            Big(menu, "LISTE DES MAPS", UiIcon.Exit, ButtonStyle.Normal, GameSession.Leave);

        NeonFrame side = NeonUI.Panel(root).DockRight(700f, 110f, 90f, 130f);
        side.Slashes = 4;
        RectTransform column = NeonUI.Column(NeonUI.ScrollList(side).Stretch(40f, 34f, 28f, 26f).Content, 12f);
        ShowMap(column);
        ShowCounters(column);
        ShowKeys(column);
    }

    static void Big(Component parent, string text, UiIcon icon, ButtonStyle style, System.Action action)
    {
        NeonUI.Button(parent, text, action, style, icon).TextSize(36f).AlignLeft().Height(82f);
    }

    protected override void OnEscape()
    {
        Resume();
    }

    protected override void OnEnter()
    {
        Resume();
    }

    void Resume()
    {
        if (IsClosing || SceneChanger.Busy)
            return;

        Close();
        if (GameStateManager.Instance != null)
            GameStateManager.Instance.Resume();
    }

    // ---------- Le bilan en cours ----------

    static void ShowMap(Component column)
    {
        GameStateManager game = GameStateManager.Instance;
        MapData map = game != null ? game.Map : GameSession.Map;
        if (map == null)
            return;

        SongInfo song = MusicLibrary.Find(map.music);
        TextMeshProUGUI name = NeonUI.Label(column, NeonUI.Plain(map.name), 42f).Shrink(26f).Height(52f);
        name.font = NeonStyle.TitleFont;
        NeonUI.Label(column, (song != null ? NeonUI.Plain(song.title) + "  -  " : "") + MapRules.NameOf(map.difficulty), 23f, NeonStyle.TextDim);
        NeonUI.Separator(column);
    }

    static void ShowCounters(Component column)
    {
        RhythmManager rhythm = RhythmManager.Instance;
        GameStateManager game = GameStateManager.Instance;
        if (rhythm == null || game == null)
            return;

        int score = ScoreManager.Instance != null ? ScoreManager.Instance.GetScore() : 0;
        RectTransform line = NeonUI.Row(column, 12f);
        NeonUI.Label(line, NeonUI.Number(score), 48f, NeonStyle.Gold).font = NeonStyle.TitleFont;
        NeonUI.Label(line, game.RequiredScore > 0 ? "sur " + NeonUI.Number(game.RequiredScore) + " points" : "points", 24f, NeonStyle.TextDim);
        NeonProgress bar = NeonUI.ProgressBar(column, 0f, NeonStyle.Gold, 16f);
        bar.Jump(game.RequiredScore > 0 ? score / (float)game.RequiredScore : 1f);

        RectTransform counts = NeonUI.Row(column, 12f);
        Count(counts, "Perfect", rhythm.PerfectCount, NeonStyle.Perfect);
        Count(counts, "Good", rhythm.GoodCount, NeonStyle.Good);
        Count(counts, "Miss", rhythm.MissCount, NeonStyle.Miss);
        NeonUI.Space(column, 6f);
    }

    static void Count(Component row, string label, int value, Color color)
    {
        NeonFrame box = NeonUI.Panel(row, color).FillWidth().Height(92f);
        box.GlowStrength = 0.15f;
        NeonUI.Label(box, NeonUI.Number(value), 38f, color).DockTop(50f, 0f, 6f, 0f).Centered().font = NeonStyle.TitleFont;
        NeonUI.Label(box, label, 21f, NeonStyle.TextDim).DockBottom(30f, 0f, 8f, 0f).Centered();
    }

    static void ShowKeys(Component column)
    {
        NeonUI.Heading(column, "Les touches");
        foreach ((GameAction action, string label) in Keys)
        {
            RectTransform row = NeonUI.Row(column, 12f);
            row.Height(34f);
            NeonUI.Label(row, label, 23f, NeonStyle.TextDim).FillWidth();
            NeonUI.Label(row, GameInput.NameOf(action), 23f);
        }
    }
}

/// <summary>3, 2, 1 : le temps de reprendre le rythme avant que tout reparte.</summary>
public class ResumeCount : MonoBehaviour
{
    const int Steps = 3;

    float step;
    float age;
    int shown;
    TextMeshProUGUI number;
    CanvasGroup group;

    public static ResumeCount Create(float seconds)
    {
        // Sous les écrans, au-dessus de l'affichage du jeu ; la souris le traverse.
        RectTransform root = NeonUI.CreateCanvas("Reprise", NeonUI.ScreenOrder - 1, false);
        ResumeCount count = root.gameObject.AddComponent<ResumeCount>();
        count.step = Mathf.Max(0.1f, seconds) / Steps;
        count.number = NeonUI.Title(root, "", 260f, NeonStyle.Pink).Place(TextAnchor.MiddleCenter, 0f, 190f, 600f, 320f).Centered();
        count.group = count.number.gameObject.AddComponent<CanvasGroup>();
        count.Next();
        return count;
    }

    void Next()
    {
        shown++;
        age = 0f;
        number.text = (Steps + 1 - shown).ToString();
        Sfx.Play(SoundId.CountTick, 1f, 1f + 0.08f * shown);
    }

    void Update()
    {
        age += Time.unscaledDeltaTime;
        if (age >= step)
        {
            if (shown == Steps)
            {
                Sfx.Play(SoundId.CountGo);
                Destroy(gameObject);
                return;
            }

            Next();
        }

        // Le chiffre claque en arrivant, puis s'efface.
        float t = Mathf.Clamp01(age / step);
        float slam = 1f - Mathf.Clamp01(age / 0.1f);
        number.transform.localScale = Vector3.one * (1f + 0.9f * slam * slam);
        group.alpha = 1f - Mathf.InverseLerp(0.65f, 1f, t);
    }
}
