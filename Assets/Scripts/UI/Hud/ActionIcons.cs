using UnityEngine;

/// <summary>
/// Les pictogrammes des actions, dessinés dans un carré de 40 px. Chacun reprend la forme de son cercle :
/// anneau pour le tir, flèches pour le dash, éclair pour le finisher, flamme et lame dentée pour les actions longues.
/// </summary>
public static class ActionIcons
{
    const float Width = 3f;

    public static void Shoot(NeonPen pen, Color color)
    {
        pen.Ring(Vector2.zero, 12f, Width, color);
        pen.Disc(Vector2.zero, 3.6f, color);
        for (int i = 0; i < 4; i++)
        {
            Vector2 direction = i == 0 ? Vector2.up : i == 1 ? Vector2.down : i == 2 ? Vector2.left : Vector2.right;
            pen.Line(direction * 12f, direction * 19f, Width, color);
        }
    }

    public static void Dash(NeonPen pen, Color color)
    {
        for (int i = 0; i < 3; i++)
        {
            float x = -14f + i * 11f;
            pen.From(x - 4f, 12f);
            pen.To(x + 7f, 0f);
            pen.To(x - 4f, -12f);
            pen.Stroke(Width + i * 0.6f, NeonStyle.Fade(color, color.a * (0.45f + 0.275f * i)));
        }
    }

    public static void Finisher(NeonPen pen, Color color)
    {
        pen.Lightning(Vector2.zero, 42f, color);
    }

    public static void Flame(NeonPen pen, Color color)
    {
        pen.From(1f, 20f);
        pen.To(8f, 10f);
        pen.To(11f, 13f);
        pen.To(14f, 0f);
        pen.To(11f, -11f);
        pen.To(4f, -17f);
        pen.To(-4f, -17f);
        pen.To(-11f, -11f);
        pen.To(-14f, 0f);
        pen.To(-9f, 8f);
        pen.To(-6f, 3f);
        pen.Stroke(Width, color, true);

        pen.From(0f, 3f);
        pen.To(5f, -7f);
        pen.To(0f, -13f);
        pen.To(-5f, -7f);
        pen.Fill(color);
    }

    public static void Saw(NeonPen pen, Color color)
    {
        const int teeth = 10;
        for (int i = 0; i < teeth; i++)
        {
            float a = i * Mathf.PI * 2f / teeth;
            float b = a + Mathf.PI * 2f / teeth;
            Vector2 foot = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 13f;
            Vector2 tip = new Vector2(Mathf.Cos(a + 0.12f), Mathf.Sin(a + 0.12f)) * 19.5f;
            if (i == 0) pen.From(foot); else pen.To(foot);
            pen.To(tip);
            if (i == teeth - 1) pen.To(new Vector2(Mathf.Cos(b - 0.02f), Mathf.Sin(b - 0.02f)) * 13f);
        }
        pen.Stroke(Width * 0.85f, color, true);
        pen.Disc(Vector2.zero, 4f, color);
    }

    public static void Knife(NeonPen pen, Color color)
    {
        // Lame pointée en haut à droite ; le repère d'origine est rendu à la fin.
        Vector2 along = new Vector2(0.7071f, 0.7071f), across = new Vector2(-0.7071f, 0.7071f);
        pen.From(along * -1f + across * 4.5f);
        pen.To(along * 15f + across * 4.5f);
        pen.To(along * 26f - across * 4f);
        pen.To(along * -1f - across * 4f);
        pen.Fill(color);
        pen.Line(along * -3f + across * 8f, along * -3f - across * 8f, Width, color);
        pen.Line(along * -6f, along * -22f, 6f, color);
    }

    public static void Wall(NeonPen pen, Color color)
    {
        pen.Line(new Vector2(-15f, -18f), new Vector2(-15f, 18f), 5f, color);
        pen.Line(new Vector2(-6f, 0f), new Vector2(13f, 0f), Width, color);
        pen.From(5f, 10f);
        pen.To(16f, 0f);
        pen.To(5f, -10f);
        pen.Stroke(Width, color);
    }

    public static void Jump(NeonPen pen, Color color)
    {
        for (int i = 0; i < 2; i++)
        {
            float y = -4f + i * 12f;
            pen.From(-13f, y - 9f);
            pen.To(0f, y + 4f);
            pen.To(13f, y - 9f);
            pen.Stroke(Width + i * 0.6f, NeonStyle.Fade(color, color.a * (0.55f + 0.45f * i)));
        }
    }
}
