using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Random = UnityEngine.Random;

/// <summary>Écran de fin : bilan de la partie, note, compteur Perfect / Good / Miss, rejouer ou partir.</summary>
public static class EndScreen
{
    public static void Show(GameResult result)
    {
        UiScreen.Open<EndView>(s => s.Result = result);
    }
}

/// <summary>
/// Le bilan arrive par étapes : score, compteurs, statistiques, puis la note qui s'écrase.
/// Un clic ou une touche affiche tout d'un coup. Le jeu est figé : tout s'anime en temps réel.
/// </summary>
public class EndView : UiScreen
{
    const float Left = 130f;
    const float LeftWidth = 1060f;
    const float RightWidth = 520f;

    // Le joueur martelait encore ses touches : un appui de trop ne doit ni passer le bilan ni relancer la partie.
    const float IgnoreKeysAtStart = 0.6f;
    const float IgnoreKeysAtEnd = 0.5f;

    public GameResult Result;

    RectTransform content;
    Image flash;
    TextMeshProUGUI score, goal, total, rank, record, recordNote;
    NeonProgress scoreBar;
    CountRow perfect, good, miss;
    CanvasGroup stats, rankGroup, recordGroup, totalGroup;
    NeonFrame rankFrame;
    NeonBolt[] bolts;

    bool skip;
    float openedAt, finishedAt = -1f;
    float shake;
    float lastTick;

    // Une ligne Perfect, Good ou Miss.
    class CountRow
    {
        public int value;
        public TextMeshProUGUI number;
        public NeonProgress bar;
        public CanvasGroup group;
    }

    protected override bool Cascade => false;

    // ---------- Construction ----------

    protected override void Build(RectTransform root)
    {
        openedAt = Time.unscaledTime;
        Color mood = Result.won ? NeonStyle.Gold : Result.died ? NeonStyle.Danger : NeonStyle.Pink;

        NeonUI.Veil(root, 0.9f);
        content = NeonUI.NewRect("Bilan", root);

        string title = Result.won ? "VICTOIRE !" : Result.died ? "GAME OVER" : "SCORE INSUFFISANT";
        NeonUI.Title(content, title, Result.won || Result.died ? 140f : 112f, mood).Place(TextAnchor.UpperLeft, Left, 44f, LeftWidth, 160f);
        NeonUI.Label(content, MenuTexts.EndLine(Result), 30f, Color.Lerp(NeonStyle.TextDim, NeonStyle.Text, 0.6f))
            .Place(TextAnchor.UpperLeft, Left, 208f, LeftWidth, 40f);

        BuildScore(mood);
        BuildCounts();
        BuildStats();
        BuildRank();
        BuildButtons();

        flash = NeonUI.Picture(root, null, NeonStyle.Fade(Color.white, 0f));
        flash.raycastTarget = false;
        StartCoroutine(Play());
    }

    void BuildScore(Color mood)
    {
        RectTransform line = NeonUI.Row(content, 22f, TextAnchor.LowerLeft).Place(TextAnchor.UpperLeft, Left, 262f, LeftWidth, 124f);
        score = NeonUI.Title(line, "0", 112f, mood);
        goal = NeonUI.Label(line, "", 28f, NeonStyle.TextDim).Height(62f);
        goal.text = Result.requiredScore > 0 ? "points, " + NeonUI.Number(Result.requiredScore) + " à atteindre" : "points";

        scoreBar = NeonUI.ProgressBar(content, 0f, mood, 30f).Place(TextAnchor.UpperLeft, Left, 398f, LeftWidth, 30f);
        scoreBar.Smoothing = 0f;
        scoreBar.Marker = Result.requiredScore > 0 ? Result.requiredScore / BarMaximum : -1f;
    }

    // La barre va un peu plus loin que le plus grand des deux : on voit toujours le score ET l'objectif.
    float BarMaximum => Mathf.Max(1f, Mathf.Max(Result.score, Result.requiredScore)) * 1.06f;

    void BuildCounts()
    {
        perfect = AddCount("PERFECT", Result.perfect, NeonStyle.Perfect, 468f);
        good = AddCount("GOOD", Result.good, NeonStyle.Good, 536f);
        miss = AddCount("MISS", Result.miss, NeonStyle.Miss, 604f);

        total = NeonUI.Label(content, "= " + MenuParts.Beats(Result.beats), 32f).Place(TextAnchor.UpperLeft, Left + 190f, 670f, 600f, 44f);
        total.font = NeonStyle.TitleFont;
        totalGroup = Hidden(total);
    }

    CountRow AddCount(string label, int value, Color color, float y)
    {
        RectTransform row = NeonUI.NewRect(label, content).Place(TextAnchor.UpperLeft, Left, y, LeftWidth, 60f);
        TextMeshProUGUI name = NeonUI.Label(row, label, 38f, color).DockLeft(190f);
        name.font = NeonStyle.TitleFont;
        name.fontStyle = FontStyles.Italic;
        TextMeshProUGUI number = NeonUI.Label(row, "0", 46f).DockLeft(130f, 0f, 0f, 190f);
        number.font = NeonStyle.TitleFont;

        NeonProgress bar = NeonUI.ProgressBar(row, 0f, color, 24f).Stretch(340f, 18f, 0f, 18f);
        bar.Smoothing = 0f;
        return new CountRow { value = value, number = number, bar = bar, group = Hidden(row) };
    }

    void BuildStats()
    {
        RectTransform row = NeonUI.Row(content, 16f).Place(TextAnchor.UpperLeft, Left, 738f, LeftWidth, 112f);
        Stat(row, "Meilleur combo", NeonUI.Number(Result.bestCombo));
        Stat(row, "Fruits éclatés", NeonUI.Number(Result.kills));
        Stat(row, "Vitesse moyenne", "×" + NeonUI.Number(Result.averageMultiplier, 1));
        Stat(row, "Précision", Mathf.RoundToInt(Result.Accuracy * 100f) + " %");
        stats = Hidden(row);
    }

    static void Stat(Component row, string label, string value)
    {
        NeonFrame box = NeonUI.Panel(row).FillWidth().Height(112f);
        box.GlowStrength = 0.12f;
        NeonUI.Label(box, value, 44f).DockTop(62f, 20f, 8f, 12f).font = NeonStyle.TitleFont;
        NeonUI.Label(box, label, 22f, NeonStyle.TextDim).DockBottom(32f, 20f, 10f, 12f);
    }

    void BuildRank()
    {
        Color color = RankColor(Result.Rank);
        MapData map = Result.map;
        if (map != null)
        {
            TextMeshProUGUI name = NeonUI.Label(content, NeonUI.Plain(map.name), 34f).Shrink(22f).Place(TextAnchor.UpperRight, Left, 62f, RightWidth, 44f).Centered();
            name.font = NeonStyle.TitleFont;
            NeonUI.Label(content, MapRules.NameOf(map.difficulty), 24f, MenuParts.ColorOf(map.difficulty)).Place(TextAnchor.UpperRight, Left, 106f, RightWidth, 32f).Centered();
        }

        rankFrame = NeonUI.Panel(content, color).Place(TextAnchor.UpperRight, Left, 160f, RightWidth, 470f);
        rankFrame.Cut = 70f;
        rankFrame.GlowStrength = 0f;
        rankFrame.SetBorder(NeonStyle.Fade(color, 0.25f), 0f);

        bolts = new NeonBolt[3];
        for (int i = 0; i < bolts.Length; i++)
        {
            NeonBolt bolt = NeonUI.Bolt(rankFrame, i == 1 ? Color.white : color).Stretch(-70f, -120f, -70f, -40f);
            bolt.From = new Vector2(0.15f + 0.35f * i, 1f);
            bolt.To = new Vector2(0.4f + 0.1f * i, 0.45f);
            bolt.Jag = 40f;
            bolt.Thickness = i == 1 ? 5f : 3.5f;
            bolt.Rest = 0f;
            bolts[i] = bolt;
        }

        rank = NeonUI.Title(rankFrame, Result.Rank, 400f, color).Centered();
        rank.color = Color.Lerp(color, Color.white, 0.35f);
        rankGroup = Hidden(rank);

        RectTransform banner = NeonUI.NewRect("Record", content).Place(TextAnchor.UpperRight, Left, 650f, RightWidth, 200f);
        record = NeonUI.Title(banner, "", 58f, NeonStyle.Gold).DockTop(90f).Centered();
        recordNote = NeonUI.Label(banner, "", 25f, NeonStyle.TextDim).DockTop(40f, 0f, 92f, 0f).Centered();
        WriteRecord();
        recordGroup = Hidden(banner);
    }

    void WriteRecord()
    {
        if (Result.newBest)
        {
            record.text = "NOUVEAU RECORD !";
            recordNote.text = Result.previousBest > 0
                ? "+" + NeonUI.Number(Result.score - Result.previousBest) + " points sur l'ancien"
                : "Ton premier score sur cette map";
        }
        else if (GameSession.IsTest)
        {
            recordNote.text = "Partie de test : le score n'est pas gardé.";
        }
        else if (Result.previousBest > 0)
        {
            recordNote.text = "Ton record : " + NeonUI.Number(Result.previousBest) + " points";
        }
    }

    void BuildButtons()
    {
        RectTransform row = NeonUI.Row(content, 18f).DockBottom(92f, Left, 62f, Left);
        if (GameSession.IsTest)
        {
            Button(row, "RETOUR À L'ÉDITEUR", UiIcon.Pencil, ButtonStyle.Primary, GameSession.Leave);
            Button(row, "REJOUER", UiIcon.Refresh, ButtonStyle.Normal, GameSession.Restart);
        }
        else
        {
            Button(row, "REJOUER", UiIcon.Refresh, ButtonStyle.Primary, GameSession.Restart);
            Button(row, "LISTE DES MAPS", UiIcon.Exit, ButtonStyle.Normal, GameSession.Leave);
        }

        NeonUI.Label(row, "R ou Entrée pour rejouer", 22f, NeonStyle.TextDim);
    }

    static void Button(Component row, string text, UiIcon icon, ButtonStyle style, Action action)
    {
        NeonUI.Button(row, text, action, style, icon).TextSize(38f).Height(92f);
    }

    static CanvasGroup Hidden(Component element)
    {
        CanvasGroup group = element.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        return group;
    }

    static Color RankColor(string rank)
    {
        switch (rank)
        {
            case "S": return NeonStyle.Gold;
            case "A": return NeonStyle.Green;
            case "B": return NeonStyle.Cyan;
            case "C": return NeonStyle.Violet;
            default: return NeonStyle.Danger;
        }
    }

    // ---------- Le déroulé ----------

    IEnumerator Play()
    {
        yield return Animate(0.35f, null);

        yield return Animate(1.2f, t =>
        {
            float shown = Result.score * EaseOut(t);
            score.text = NeonUI.Number(Mathf.RoundToInt(shown));
            scoreBar.Jump(shown / BarMaximum);
            if (t < 1f && Result.score > 0)
                Tick(0.9f + 0.5f * t);
        });

        if (Result.requiredScore > 0 && Result.score >= Result.requiredScore)
        {
            goal.text = "points, objectif atteint";
            goal.color = NeonStyle.Success;
            Sfx.Play(SoundId.CountGo, 0.7f);
        }
        yield return Animate(0.2f, null);

        yield return Count(perfect, 1.25f);
        yield return Count(good, 1.1f);
        yield return Count(miss, 0.8f);
        yield return Animate(0.2f, t => totalGroup.alpha = t);
        yield return Animate(0.25f, t => stats.alpha = t);
        yield return Animate(0.3f, null);

        // La note tombe du ciel.
        yield return Animate(0.17f, t =>
        {
            rankGroup.alpha = Mathf.Clamp01(t * 2f);
            rank.transform.localScale = Vector3.one * Mathf.Lerp(3.4f, 1f, t * t);
        });
        Slam();
        yield return Animate(0.45f, null);

        yield return Animate(0.16f, t =>
        {
            recordGroup.alpha = t;
            record.transform.localScale = Vector3.one * Mathf.Lerp(1.6f, 1f, t);
        });
        if (Result.newBest)
        {
            PauseSound.Play(SoundId.ComboUp);
            Flash(NeonStyle.Gold, 0.25f);
        }

        finishedAt = Time.unscaledTime;
    }

    IEnumerator Count(CountRow row, float pitch)
    {
        float share = Result.beats > 0 ? row.value / (float)Result.beats : 0f;
        yield return Animate(row.value > 0 ? 0.25f + 0.35f * share : 0.12f, t =>
        {
            float eased = EaseOut(t);
            row.group.alpha = Mathf.Clamp01(t * 4f);
            row.number.text = NeonUI.Number(Mathf.RoundToInt(row.value * eased));
            row.bar.Jump(share * eased);
            if (t < 1f && row.value > 0)
                Tick(pitch + 0.3f * t);
        });
    }

    // Avance de 0 à 1 ; un clic saute directement à la fin.
    IEnumerator Animate(float seconds, Action<float> step)
    {
        for (float t = 0f; t < seconds && !skip; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
        {
            step?.Invoke(t / seconds);
            yield return null;
        }

        step?.Invoke(1f);
    }

    static float EaseOut(float t)
    {
        return 1f - (1f - t) * (1f - t) * (1f - t);
    }

    void Tick(float pitch)
    {
        if (skip || Time.unscaledTime - lastTick < 0.055f)
            return;
        lastTick = Time.unscaledTime;
        Sfx.Play(SoundId.ScoreTick, 0.7f, pitch);
    }

    void Slam()
    {
        Color color = RankColor(Result.Rank);
        bool great = Result.Rank == "S" || Result.Rank == "A";

        PauseSound.Play(SoundId.FinisherPerfect, 1f, great ? 1f : 0.85f);
        PauseSound.Play(SoundId.Explosion, great ? 0.9f : 0.6f, 0.8f);
        rankFrame.SetBorder(color, 0.8f);
        foreach (NeonBolt bolt in bolts)
            bolt.Strike(Random.Range(0.35f, 0.6f));
        Flash(Color.Lerp(color, Color.white, 0.6f), great ? 0.55f : 0.35f);
        shake = GameSettings.Current.cameraShake * (great ? 1f : 0.6f);
    }

    void Flash(Color color, float alpha)
    {
        flash.color = NeonStyle.Fade(color, alpha);
    }

    // ---------- Chaque image ----------

    void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

        Color light = flash.color;
        if (light.a > 0f)
            flash.color = NeonStyle.Fade(light, Mathf.MoveTowards(light.a, 0f, dt * 1.6f));

        shake = Mathf.MoveTowards(shake, 0f, dt * 2.6f);
        content.anchoredPosition = shake > 0f ? Random.insideUnitCircle * (shake * shake * 26f) : Vector2.zero;

        // Les grosses notes respirent, pour qu'on s'arrête dessus.
        if (finishedAt > 0f)
            rank.transform.localScale = Vector3.one * (1f + 0.015f * Mathf.Sin(Time.unscaledTime * 3.2f));

        ReadInput();
    }

    void ReadInput()
    {
        Mouse mouse = Mouse.current;
        Keyboard keyboard = Keyboard.current;

        if (mouse != null && mouse.leftButton.wasPressedThisFrame || keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
            Skip();
        if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
            SkipOrReplay();
    }

    void Skip()
    {
        if (Time.unscaledTime - openedAt > IgnoreKeysAtStart)
            skip = true;
    }

    void SkipOrReplay()
    {
        if (finishedAt < 0f)
            Skip();
        else if (Time.unscaledTime - finishedAt > IgnoreKeysAtEnd)
            GameSession.Restart();
    }

    protected override void OnEnter()
    {
        SkipOrReplay();
    }

    protected override void OnEscape()
    {
        if (finishedAt < 0f)
        {
            Skip();
            return;
        }

        Sfx.Play(SoundId.UiBack);
        GameSession.Leave();
    }
}
