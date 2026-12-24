using TMPro;
using UnityEngine;

/// <summary>
/// En haut à droite : le multiplicateur de vitesse, le score qui défile et la barre de l'objectif.
/// Les bonus de style s'inscrivent en dessous (<see cref="BonusFeed"/>).
/// </summary>
public class ScorePanel : NeonGraphic
{
    public const float Width = 452f;
    public const float Height = 122f;
    const float Split = -286f;      // limite entre le multiplicateur et le score
    const float ShockTime = 0.45f;

    // ---------- État du dessin ----------

    /// <summary>De 0 (×1) à 1 (maximum).</summary>
    public float speed;
    /// <summary>Part de l'objectif déjà remplie, de 0 à 1.</summary>
    public float goal;
    public bool goalReached;
    public bool hasGoal = true;
    /// <summary>Âge du dernier palier de multiplicateur : lance une onde sur le chiffre.</summary>
    public float shockAge = 9f;
    /// <summary>1 quand des points arrivent, puis retombe.</summary>
    public float gain;

    TextMeshProUGUI multiplierText;
    TextMeshProUGUI scoreText;
    TextMeshProUGUI goalText;

    string[] multiplierNames;
    int shownMultiplier = -1;
    int shownScore = -1;
    int lastScore;
    float rolling;
    int shownTarget = -1;

    float level;            // palier entier en cours
    float nextLevelSound;
    float multiplierPop;

    // ---------- Construction ----------

    public static ScorePanel Create(Transform parent)
    {
        RectTransform area = HudKit.Area("Score", parent, Vector2.one, new Vector2(-26f, -24f));
        ScorePanel panel = Create<ScorePanel>("Cadre", area);

        panel.multiplierText = HudKit.Title("Multiplicateur", area, 74f, NeonStyle.Text);
        panel.multiplierText.rectTransform.anchoredPosition = new Vector2((Split - Width) * 0.5f + 8f, -54f);

        TextMeshProUGUI label = HudKit.Label("Vitesse", area, 14f, NeonStyle.TextDim);
        label.rectTransform.anchoredPosition = new Vector2((Split - Width) * 0.5f + 4f, -102f);
        label.text = "VITESSE";

        panel.goalText = HudKit.Label("Objectif", area, 16f, NeonStyle.TextDim, TextAlignmentOptions.Right);
        panel.goalText.rectTransform.anchoredPosition = new Vector2(-22f, -103f);
        return panel;
    }

    protected override void Start()
    {
        base.Start();

        // Le texte du score est celui de la scène (ScoreManager), remis au goût du jour.
        scoreText = ScoreManager.Instance != null ? ScoreManager.Instance.SceneText : null;
        if (scoreText != null)
        {
            RectTransform rect = scoreText.rectTransform;
            rect.SetParent(transform.parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = Vector2.zero;
            rect.localScale = Vector3.one;
            HudKit.StyleTitle(scoreText, 60f, NeonStyle.Text, TextAlignmentOptions.Right);
        }
        else
        {
            scoreText = HudKit.Title("Points", transform.parent, 60f, NeonStyle.Text, TextAlignmentOptions.Right);
        }

        scoreText.rectTransform.anchoredPosition = new Vector2(-24f, -40f);

        // Tous les affichages possibles, prêts d'avance : « ×1 », « ×1,1 »… rien à fabriquer en jeu.
        multiplierNames = new string[100];
        for (int tenths = 0; tenths < multiplierNames.Length; tenths++)
            multiplierNames[tenths] = "×" + tenths / 10 + (tenths % 10 == 0 ? "" : "," + tenths % 10);
    }

    // ---------- Chaque image ----------

    void LateUpdate()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        UpdateMultiplier(dt);
        UpdateScore(dt);
        shockAge += dt;
        Redraw();
    }

    void UpdateMultiplier(float dt)
    {
        SpeedMeter meter = SpeedMeter.Instance;
        float multiplier = meter != null ? meter.Multiplier : 1f;
        speed = meter != null ? meter.Level : 0f;

        int tenths = Mathf.Clamp(Mathf.RoundToInt(multiplier * 10f), 0, multiplierNames.Length - 1);
        if (tenths != shownMultiplier)
        {
            if (tenths > shownMultiplier)
                multiplierPop = Mathf.Max(multiplierPop, 0.35f);
            shownMultiplier = tenths;
            multiplierText.text = multiplierNames[tenths];
        }

        // Palier entier franchi (×2, ×3). Il faut être nettement redescendu pour l'entendre à nouveau.
        float reached = Mathf.Floor(multiplier + 0.001f);
        if (reached > level)
        {
            if (level > 0f && Time.unscaledTime >= nextLevelSound)
            {
                nextLevelSound = Time.unscaledTime + 1f;
                shockAge = 0f;
                multiplierPop = 1f;
                Sfx.Play(SoundId.MultiplierUp, 0.8f, reached >= 3f ? 1.2f : 1f);
                if (GameHud.Instance != null)
                    GameHud.Instance.Gauge.flash = 1f;
            }
            level = reached;
        }
        else if (multiplier < level - 0.3f)
        {
            level = reached;
        }

        multiplierPop = Mathf.MoveTowards(multiplierPop, 0f, dt * 4.5f);
        multiplierText.color = SpeedGauge.Heat(speed);
        multiplierText.rectTransform.localScale = Vector3.one * (0.86f + 0.2f * speed + 0.4f * multiplierPop * multiplierPop);
    }

    void UpdateScore(float dt)
    {
        ScoreManager manager = ScoreManager.Instance;
        int score = manager != null ? manager.GetScore() : 0;
        int target = manager != null ? manager.Target : 0;

        if (score > lastScore)
            gain = 1f;
        else if (score < lastScore)
            rolling = score;
        lastScore = score;
        gain = Mathf.MoveTowards(gain, 0f, dt * 5f);

        // Le compteur défile vers le vrai score.
        rolling = HudKit.Ease(rolling, score, 13f, dt);
        int shown = Mathf.Abs(score - rolling) < 1f ? score : Mathf.RoundToInt(rolling);
        if (shown != shownScore)
        {
            shownScore = shown;
            HudKit.SetNumber(scoreText, shown);
        }

        scoreText.rectTransform.localScale = Vector3.one * (1f + 0.12f * gain * gain);
        scoreText.color = Color.Lerp(NeonStyle.Text, NeonStyle.Gold, gain * 0.8f);

        hasGoal = target > 0;
        goal = hasGoal ? Mathf.Clamp01(rolling / target) : 0f;

        if (target != shownTarget)
        {
            shownTarget = target;
            goalReached = false;
            HudKit.SetNumber(goalText, target, "OBJECTIF  ");
            HudKit.SetAlpha(goalText, hasGoal ? 1f : 0f);
        }

        if (!goalReached && hasGoal && score >= target)
        {
            goalReached = true;
            goalText.text = "OBJECTIF ATTEINT";
            goalText.color = NeonStyle.Gold;
            gain = 1f;
        }
    }

    // ---------- Dessin ----------

    protected override void Draw(NeonPen pen)
    {
        Color heat = SpeedGauge.Heat(speed);

        // Plaque
        pen.CutRect(-Width, -Height, Width, Height, 24f);
        pen.Fill(NeonStyle.Fade(NeonStyle.Background, 0.93f), NeonStyle.Fade(NeonStyle.Panel, 0.88f));

        // Le côté du multiplicateur se remplit de sa couleur avec la vitesse.
        pen.From(-Width, -Height);
        pen.To(Split - 14f, -Height);
        pen.To(Split + 14f, 0f);
        pen.To(-Width + 24f, 0f);
        pen.To(-Width, -24f);
        pen.Fill(NeonStyle.Fade(heat, 0.1f + 0.3f * speed), NeonStyle.Fade(heat, 0.03f + 0.08f * speed));

        pen.Shadow(0.8f, 6f);
        pen.Glow(11f, 0.5f);
        pen.CutRect(-Width, -Height, Width, Height, 24f);
        pen.Stroke(2f, NeonStyle.Pink, true);
        pen.Shadow(0f);
        pen.Glow(8f, 0.4f);
        pen.Line(new Vector2(Split - 14f, -Height), new Vector2(Split + 14f, 0f), 2f, heat);

        if (shockAge < ShockTime)
            DrawShock(pen, heat);
        if (hasGoal)
            DrawGoal(pen);
    }

    // Palier franchi : une onde carrée part du chiffre, avec deux éclairs.
    void DrawShock(NeonPen pen, Color color)
    {
        float k = shockAge / ShockTime;
        float grown = HudKit.EaseOut(k);
        Vector2 center = new Vector2((Split - Width) * 0.5f, -Height * 0.5f);
        float w = Mathf.Lerp(150f, 300f, grown), h = Mathf.Lerp(90f, 190f, grown);

        pen.Alpha = 1f - k;
        pen.Glow(16f, 0.8f);
        pen.CutRect(center.x - w * 0.5f, center.y - h * 0.5f, w, h, 24f);
        pen.Stroke(Mathf.Lerp(7f, 1f, k), color, true);

        int shape = Mathf.FloorToInt(shockAge / 0.07f) * 23;
        pen.Bolt(center + new Vector2(-70f, 30f), center + new Vector2(-150f, 70f), 10f, shape, 4f, color);
        pen.Bolt(center + new Vector2(-60f, -34f), center + new Vector2(-130f, -96f), 10f, shape + 5, 4f, color);
        pen.Alpha = 1f;
    }

    void DrawGoal(NeonPen pen)
    {
        const float left = Split + 26f, right = -24f, y = -85f, thickness = 9f;
        float width = right - left;
        float lean = 4f;

        pen.Shadow(0f);
        pen.Glow(0f, 0f);
        pen.Slant(left, y, width, thickness, lean);
        pen.Fill(NeonStyle.Fade(NeonStyle.PanelLight, 0.95f));

        if (goal > 0.004f)
        {
            Color start = goalReached ? NeonStyle.Gold : NeonStyle.Pink;
            Color tip = goalReached ? NeonStyle.Gold : Color.Lerp(NeonStyle.Pink, NeonStyle.Gold, goal);
            tip = Color.Lerp(tip, Color.white, 0.6f * gain);
            pen.Slant(left, y, width * goal, thickness, lean);
            pen.Fill(Color.Lerp(start, Color.black, 0.15f), tip);

            pen.Glow(9f + 5f * gain, 0.6f);
            Vector2 end = new Vector2(left + width * goal, y);
            pen.Line(end + new Vector2(0f, -2f), end + new Vector2(lean, thickness + 2f), 3f, Color.Lerp(tip, Color.white, 0.6f));
        }

        // Repères à chaque quart
        pen.Glow(0f, 0f);
        for (int i = 1; i < 4; i++)
        {
            float x = left + width * i * 0.25f;
            pen.Line(new Vector2(x, y), new Vector2(x + lean, y + thickness), 1.5f, NeonStyle.Fade(NeonStyle.Background, 0.7f));
        }
    }
}
