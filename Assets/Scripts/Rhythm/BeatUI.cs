using UnityEngine;

/// <summary>Un cercle à dessiner, préparé par <see cref="BeatmapRenderer"/>.</summary>
public struct BeatCircle
{
    public BeatAction action;
    /// <summary>Rayon du cercle ; pour une action longue, bord avant de la bande.</summary>
    public float radius;
    /// <summary>Bord arrière de la bande d'une action longue.</summary>
    public float endRadius;
    /// <summary>1 = le prochain beat, puis de moins en moins pour les suivants.</summary>
    public float focus;
    public float alpha;
    /// <summary>De 0 à 1 : dans la fenêtre perfect, c'est maintenant.</summary>
    public float heat;

    // Beats presque simultanés : ils se partagent le tour du cercle.
    public int share;
    public int shares;

    // Action longue en cours
    public bool started;
    public bool held;
    /// <summary>Part du son déjà tenue, de 0 à 1.</summary>
    public float heldShare;
}

/// <summary>
/// Dessine les beats autour du viseur : zones de tolérance, anneau cible, cercles et éclats.
/// Une couleur ET une forme par action, pour les reconnaître au premier coup d'œil :
///  - Tir : anneau plein
///  - Dash : deux arcs fléchés, à gauche et à droite
///  - Finisher : double anneau et quatre pointes d'éclair
///  - Scream et Tronçonneuse : bande épaisse, aussi large que le son est long
/// </summary>
public class BeatUI : NeonGraphic
{
    const float GaugeWidth = 10f;

    // Rempli à chaque image par BeatmapRenderer, du beat le plus proche au plus lointain.
    public readonly BeatCircle[] circles = new BeatCircle[12];
    public int circleCount;

    public float targetRadius = 46f;
    public float circleWidth = 5f;
    /// <summary>Animation des flammes et des dents, en secondes.</summary>
    public float clock;
    /// <summary>1 sur le beat, puis retombe.</summary>
    public float pulse;
    /// <summary>De 0 (aucun beat en vue) à 1 : l'anneau cible s'efface quand il ne sert à rien.</summary>
    public float presence = 1f;

    // Bords des zones de tolérance (rayons en px)
    public bool showTolerance = true;
    public float goodInner, goodOuter, perfectInner, perfectOuter;

    // Part du son à tenir, pour les repères de la jauge
    public float holdGood = 0.4f;
    public float holdPerfect = 0.8f;

    public readonly BeatBursts bursts = new BeatBursts();

    protected override void Draw(NeonPen pen)
    {
        if (showTolerance)
            DrawTolerance(pen);

        DrawTarget(pen);

        // Du plus lointain au plus proche : le prochain beat est toujours au-dessus.
        for (int i = circleCount - 1; i >= 0; i--)
            DrawCircle(pen, circles[i]);

        bursts.Draw(pen);
    }

    // ---------- Repères fixes ----------

    void DrawTolerance(NeonPen pen)
    {
        float heat = circleCount > 0 ? circles[0].heat * circles[0].alpha : 0f;

        pen.Alpha = Mathf.Lerp(0.3f, 1f, presence);
        pen.Glow(0f, 0f);
        pen.Shadow(0f);

        // Teintes sombres et saturées : légères sur un décor noir, encore visibles devant un mur blanc.
        Color good = new Color(0.08f, 0.59f, 0.45f, 0.12f);
        pen.Band(Vector2.zero, goodInner, perfectInner, good, good);
        pen.Band(Vector2.zero, perfectOuter, goodOuter, good, good);

        Color perfect = Color.Lerp(new Color(0.75f, 0.5f, 0.08f, 0.14f), NeonStyle.Fade(NeonStyle.Perfect, 0.3f), heat * 0.6f);
        pen.Band(Vector2.zero, perfectInner, perfectOuter, perfect, perfect);

        pen.Shadow(0.45f, 4f);
        pen.Ring(Vector2.zero, goodOuter, 1.2f, NeonStyle.Fade(NeonStyle.Good, 0.42f));
        pen.Ring(Vector2.zero, perfectOuter, 1.2f, NeonStyle.Fade(NeonStyle.Perfect, 0.55f));
    }

    void DrawTarget(NeonPen pen)
    {
        float light = pulse * pulse;
        pen.Alpha = Mathf.Lerp(0.3f, 0.75f, presence) + 0.25f * light;
        pen.Shadow(0.6f, 5f);
        pen.Glow(6f + 6f * light, 0.25f + 0.35f * light);
        pen.Ring(Vector2.zero, targetRadius, 2f + 1.2f * light, NeonStyle.Text);
    }

    // ---------- Cercles ----------

    void DrawCircle(NeonPen pen, BeatCircle c)
    {
        Color color = GameSettings.ColorOf(c.action);

        // Le prochain beat est épais et lumineux, les suivants de plus en plus fins et discrets.
        float width = Mathf.Lerp(1.9f, circleWidth, c.focus * c.focus) + 2.2f * c.heat;
        pen.Alpha = c.alpha;
        pen.Shadow(1f, Mathf.Lerp(5f, 9f, c.focus));
        pen.Glow(Mathf.Lerp(5f, 13f, c.focus) + 9f * c.heat, c.focus < 0.3f ? 0f : 0.5f * c.focus + 0.35f * c.heat);

        if (c.action.IsHold())
        {
            DrawHold(pen, c, color, width);
            return;
        }

        switch (c.action)
        {
            case BeatAction.Dash: DrawDash(pen, c, color, width); break;
            case BeatAction.Finisher: DrawFinisher(pen, c, color, width); break;
            default: Outline(pen, c, c.radius, width, color); break;
        }

        // Cœur chauffé à blanc : discret sur le prochain beat, éclatant dans la fenêtre perfect.
        float white = 0.35f * c.focus * c.focus + 0.65f * c.heat;
        if (white > 0.05f)
        {
            pen.Shadow(0f);
            pen.Glow(0f, 0f);
            Outline(pen, c, c.radius, width * 0.42f, new Color(1f, 1f, 1f, white));
        }
    }

    // Le tour du cercle, moins ce que prennent les beats qui tombent en même temps.
    void Outline(NeonPen pen, BeatCircle c, float radius, float width, Color color)
    {
        if (c.shares > 1)
        {
            float part = 90f / c.shares;
            for (int i = 0; i < 4; i++)
                pen.Arc(Vector2.zero, radius, width, color, i * 90f + c.share * part - part * 0.5f + 2.5f, part - 5f);
        }
        else if (c.action == BeatAction.Dash)
        {
            pen.Arc(Vector2.zero, radius, width, color, -56f, 112f);
            pen.Arc(Vector2.zero, radius, width, color, 124f, 112f);
        }
        else
        {
            pen.Ring(Vector2.zero, radius, width, color);
        }
    }

    void DrawDash(NeonPen pen, BeatCircle c, Color color, float width)
    {
        Outline(pen, c, c.radius, width, color);

        // Pointes de flèche vers l'extérieur : le sens de la fuite.
        float size = Mathf.Lerp(8f, 13f, c.focus);
        float foot = c.radius + width * 0.5f + 5f;
        for (int side = -1; side <= 1; side += 2)
        {
            pen.From(side * foot, size);
            pen.To(side * (foot + size * 0.8f), 0f);
            pen.To(side * foot, -size);
            pen.Stroke(width * 0.9f, color);
        }
    }

    void DrawFinisher(NeonPen pen, BeatCircle c, Color color, float width)
    {
        Outline(pen, c, c.radius + width * 0.5f + 5f, Mathf.Max(1.2f, width * 0.42f), color);
        Outline(pen, c, c.radius, width, color);

        // Quatre éclairs plantés vers le centre.
        float length = Mathf.Min(Mathf.Lerp(20f, 34f, c.focus), c.radius * 0.44f);
        Color bolt = Color.Lerp(color, Color.white, 0.5f * c.heat);
        pen.Glow(5f, 0.3f * c.focus);
        pen.Shadow(1f, 4f);
        for (int i = 0; i < 4; i++)
        {
            float angle = 45f + i * 90f;
            float radians = angle * Mathf.Deg2Rad;
            Vector2 foot = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * (c.radius + 1f);
            pen.Place(foot, angle - 90f);
            pen.Lightning(new Vector2(0f, -length * 0.5f), length, bolt);
        }
        pen.Place(Vector2.zero);
    }

    // ---------- Actions longues ----------

    void DrawHold(NeonPen pen, BeatCircle c, Color color, float width)
    {
        // Pendant le son, la bande se vide vers l'anneau cible : vive si on tient, éteinte sinon.
        bool idle = c.started && !c.held;
        float blink = idle ? 0.5f + 0.5f * Mathf.Sin(clock * 16f) : 1f;
        float body = c.held ? 0.2f : Mathf.Lerp(0.07f, 0.13f, c.focus);
        pen.Band(Vector2.zero, c.radius, c.endRadius, NeonStyle.Fade(color, body), NeonStyle.Fade(color, body * 0.25f));

        // Bord arrière : là où le son s'arrête.
        pen.Shadow(0.5f, 4f);
        pen.Ring(Vector2.zero, c.endRadius, 2f, NeonStyle.Fade(color, 0.7f));

        // Bord avant : c'est lui qui donne le moment d'appuyer.
        pen.Shadow(0.8f, 8f);
        Color edge = NeonStyle.Fade(Color.Lerp(color, Color.white, 0.6f * c.heat), idle ? 0.35f + 0.65f * blink : 1f);
        pen.Ring(Vector2.zero, c.radius, width + 1.5f, edge);

        if (c.action == BeatAction.Chainsaw)
            DrawTeeth(pen, c, edge, width);
        else
            DrawFlames(pen, c, color);

        if (c.started)
            DrawGauge(pen, c, color);
    }

    // La chaîne de la tronçonneuse : des dents qui tournent, plus vite quand on tient.
    void DrawTeeth(NeonPen pen, BeatCircle c, Color color, float width)
    {
        const int teeth = 14;
        float turn = -clock * (c.held ? 300f : 70f);
        float size = Mathf.Lerp(7f, 10f, c.focus);
        float foot = c.radius - (c.started ? GaugeWidth * 0.5f : width * 0.5f + 0.5f);

        for (int i = 0; i < teeth; i++)
        {
            pen.Place(Vector2.zero, turn + i * 360f / teeth);
            pen.From(foot, -size * 0.75f);
            pen.To(foot, size * 0.75f);
            pen.To(foot - size, size * 0.75f);
            pen.Fill(color);
        }
        pen.Place(Vector2.zero);
    }

    // Le cri : des langues de feu qui montent du bord avant.
    void DrawFlames(NeonPen pen, BeatCircle c, Color color)
    {
        const int tongues = 22;
        float tall = Mathf.Min(c.endRadius - c.radius, Mathf.Lerp(20f, 34f, c.focus) * (c.held ? 1.5f : 1f));
        if (tall < 2f)
            return;

        float half = c.radius * Mathf.PI / tongues * 0.95f;
        Color hot = Color.Lerp(color, NeonStyle.Gold, 0.5f);

        for (int i = 0; i < tongues; i++)
        {
            float wave = 0.5f + 0.5f * Mathf.Sin(clock * (c.held ? 17f : 8f) + i * 2.4f);
            float height = tall * Mathf.Lerp(0.35f, 1f, wave);
            float lean = half * 0.45f * Mathf.Sin(clock * 6f + i * 1.7f);

            // Repère tourné pour que « en haut » soit vers l'extérieur du cercle.
            pen.Place(Vector2.zero, i * 360f / tongues - 90f);
            pen.From(-half, c.radius);
            pen.To(half, c.radius);
            pen.To(half * 0.35f + lean * 0.5f, c.radius + height * 0.55f);
            pen.To(lean, c.radius + height);
            pen.To(-half * 0.35f + lean * 0.5f, c.radius + height * 0.55f);
            pen.Fill(NeonStyle.Fade(hot, 0.75f), NeonStyle.Fade(color, 0f));
        }
        pen.Place(Vector2.zero);
    }

    // Jauge du temps tenu, sur l'anneau cible, avec les repères Good et Perfect.
    void DrawGauge(NeonPen pen, BeatCircle c, Color color)
    {
        bool perfect = c.heldShare >= holdPerfect;
        Color fill = perfect ? NeonStyle.Perfect : c.heldShare >= holdGood ? NeonStyle.Good : color;

        pen.Glow(0f, 0f);
        pen.Shadow(0.7f, 6f);
        pen.Ring(Vector2.zero, targetRadius, GaugeWidth, new Color(0.05f, 0.03f, 0.09f, 0.85f));

        pen.Shadow(0f);
        pen.Glow(10f, 0.7f);
        pen.Arc(Vector2.zero, targetRadius, GaugeWidth - 3f, fill, 90f, -360f * Mathf.Clamp01(c.heldShare));

        pen.Glow(0f, 0f);
        Notch(pen, holdGood, NeonStyle.Good);
        Notch(pen, holdPerfect, NeonStyle.Perfect);
    }

    void Notch(NeonPen pen, float share, Color color)
    {
        pen.Place(Vector2.zero, 90f - share * 360f);
        pen.Line(new Vector2(targetRadius - 8f, 0f), new Vector2(targetRadius + 8f, 0f), 3f, color);
        pen.Place(Vector2.zero);
    }
}
