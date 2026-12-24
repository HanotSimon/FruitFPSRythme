using TMPro;
using UnityEngine;

/// <summary>
/// Les points de vie, en bas à gauche : une barrette penchée par PV (jusqu'à 20). Un PV perdu éclate et tombe,
/// et le dernier bat comme un cœur. Créé et tenu à jour par <see cref="PlayerHealth"/>.
/// </summary>
public class HealthBar : NeonGraphic
{
    const float MaxWidth = 400f;
    const float Height = 26f;
    const float Left = 62f;
    const float Lean = 9f;
    const float HurtTime = 0.55f;

    // ---------- État du dessin ----------

    public int current = 5;
    public int max = 5;
    /// <summary>PV affichés juste avant le dernier coup : ceux d'au-dessus sont en train de tomber.</summary>
    public int before;
    public float hurtAge = 9f;
    /// <summary>De 0 à 1 : battement du dernier PV.</summary>
    public float alarm;

    RectTransform area;
    Vector2 home;
    TextMeshProUGUI number;
    float heart;

    public static HealthBar Create(Transform parent)
    {
        RectTransform area = HudKit.Area("Points de vie", parent, Vector2.zero, new Vector2(40f, 36f));
        HealthBar bar = Create<HealthBar>("Barrettes", area);
        bar.area = area;
        bar.home = area.anchoredPosition;

        bar.number = HudKit.Title("Nombre", area, 50f, NeonStyle.Text);
        bar.number.rectTransform.anchoredPosition = new Vector2(26f, Height * 0.5f);

        TextMeshProUGUI label = HudKit.Label("PV", area, 16f, NeonStyle.TextDim, TextAlignmentOptions.Left);
        label.rectTransform.anchoredPosition = new Vector2(Left + 12f, Height + 14f);
        label.text = "PV";
        return bar;
    }

    /// <summary>Nouvelle valeur. Un nombre de PV en baisse déclenche l'effet de coup.</summary>
    public void Show(int newCurrent, int newMax)
    {
        bool hurt = newCurrent < current && newMax == max;
        if (hurt)
        {
            before = current;
            hurtAge = 0f;
        }

        current = newCurrent;
        max = Mathf.Max(1, newMax);
        HudKit.SetNumber(number, current);
        Redraw();
    }

    void LateUpdate()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        bool wasHurt = hurtAge < HurtTime;
        hurtAge += dt;

        bool last = current == 1 && max > 1;
        heart += dt * 8.5f;
        alarm = last ? 0.5f + 0.5f * Mathf.Sin(heart) : 0f;

        // Le coup secoue toute la barre.
        float shake = Mathf.Clamp01(1f - hurtAge / HurtTime);
        area.anchoredPosition = home + new Vector2(Mathf.Sin(hurtAge * 70f) * 13f * shake * shake, 0f);
        number.color = Color.Lerp(last ? NeonStyle.Danger : NeonStyle.Text, Color.white, shake);
        number.rectTransform.localScale = Vector3.one * (1f + 0.35f * shake * shake + 0.12f * alarm);

        if (wasHurt || last)
            Redraw();
    }

    protected override void Draw(NeonPen pen)
    {
        float gap = max > 12 ? 4f : 6f;
        float width = Mathf.Min(46f, (MaxWidth - gap * (max - 1)) / max);
        float lean = Mathf.Min(Lean, width * 0.45f);
        float shake = Mathf.Clamp01(1f - hurtAge / HurtTime);
        Color full = Color.Lerp(NeonStyle.Pink, NeonStyle.Danger, current <= 1 ? 1f : 0.35f);

        for (int i = 0; i < max; i++)
        {
            float x = Left + i * (width + gap);
            bool alive = i < current;

            pen.Place(Vector2.zero);
            pen.Alpha = 1f;
            pen.Shadow(0f);
            pen.Slant(x, 0f, width, Height, lean);

            if (alive)
            {
                Color color = Color.Lerp(full, Color.white, 0.8f * shake * shake + 0.35f * alarm);
                pen.Fill(Color.Lerp(color, Color.black, 0.35f), color);
                pen.Shadow(0.8f, 5f);
                pen.Glow(10f + 8f * alarm, 0.45f + 0.4f * alarm);
                pen.Slant(x, 0f, width, Height, lean);
                pen.Stroke(1.6f, Color.Lerp(color, Color.white, 0.3f), true);
            }
            else
            {
                pen.Fill(NeonStyle.Fade(NeonStyle.Background, 0.85f));
                pen.Shadow(0.6f, 4f);
                pen.Glow(0f, 0f);
                pen.Slant(x, 0f, width, Height, lean);
                pen.Stroke(1.4f, NeonStyle.Fade(NeonStyle.TextDim, 0.45f), true);

                if (i < before && hurtAge < HurtTime)
                    DrawLost(pen, x, width, lean, i);
            }
        }
    }

    // Le PV perdu saute de la barre, tourne et tombe.
    void DrawLost(NeonPen pen, float x, float width, float lean, int seed)
    {
        float k = hurtAge / HurtTime;
        Vector2 center = new Vector2(x + width * 0.5f, Height * 0.5f);
        Vector2 flight = new Vector2(70f * k, 190f * hurtAge - 700f * hurtAge * hurtAge);

        pen.Place(center + flight, -160f * k * (0.6f + NeonPen.Noise(seed)));
        pen.Alpha = 1f - k * k;
        pen.Shadow(0.8f, 5f);
        pen.Glow(14f, 0.8f);
        pen.Slant(-width * 0.5f, -Height * 0.5f, width, Height, lean);
        pen.Fill(Color.Lerp(Color.white, NeonStyle.Danger, k * 2f));
        pen.Slant(-width * 0.5f, -Height * 0.5f, width, Height, lean);
        pen.Stroke(1.6f, NeonStyle.Danger, true);
    }
}
