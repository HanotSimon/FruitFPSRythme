using System.Collections.Generic;
using UnityEngine;

/// <summary>Le plan d'une forme d'arène, vu de dessus.</summary>
public class ShapePicture : NeonGraphic
{
    readonly List<Vector2[]> pieces = new List<Vector2[]>();
    readonly List<bool[]> edges = new List<bool[]>();
    Rect area;

    public static ShapePicture Create(Component parent, ArenaShape shape)
    {
        ShapePicture picture = Create<ShapePicture>("Forme", parent.transform);
        ArenaSettings arena = new ArenaSettings { shape = shape, size = 70f };

        Vector2 min = Vector2.one * float.MaxValue, max = Vector2.one * float.MinValue;
        foreach (FloorPiece piece in ArenaShapes.Pieces(arena))
        {
            picture.pieces.Add((Vector2[])piece.corners.Clone());
            picture.edges.Add(piece.open != null ? (bool[])piece.open.Clone() : null);
            foreach (Vector2 corner in piece.corners)
            {
                min = Vector2.Min(min, corner);
                max = Vector2.Max(max, corner);
            }
        }

        picture.area = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        return picture;
    }

    protected override void Draw(NeonPen pen)
    {
        if (pieces.Count == 0)
            return;

        Rect r = rectTransform.rect;
        float scale = Mathf.Min(r.width / Mathf.Max(1f, area.width), r.height / Mathf.Max(1f, area.height));
        pen.Alpha = color.a;

        foreach (Vector2[] corners in pieces)
        {
            pen.From(At(corners[0]));
            for (int i = 1; i < corners.Length; i++)
                pen.To(At(corners[i]));
            pen.Fill(NeonStyle.Fade(NeonStyle.Violet, 0.55f), NeonStyle.Fade(NeonStyle.Pink, 0.45f));
        }

        // Seulement les bords qui donnent sur le vide : les morceaux collés n'ont pas de couture.
        for (int p = 0; p < pieces.Count; p++)
        {
            Vector2[] corners = pieces[p];
            for (int i = 0; i < corners.Length; i++)
            {
                if (edges[p] == null || i >= edges[p].Length || edges[p][i])
                    pen.Line(At(corners[i]), At(corners[(i + 1) % corners.Length]), 2f, NeonStyle.Cyan);
            }
        }

        Vector2 At(Vector2 point)
        {
            return r.center + (point - area.center) * scale;
        }
    }
}

/// <summary>Une ambiance en miniature : ciel, soleil, sol et ligne de néon.</summary>
public class AmbiencePicture : NeonGraphic
{
    AmbienceSettings look;
    SkyStyle sky;

    public static AmbiencePicture Create(Component parent, AmbiencePreset preset)
    {
        AmbiencePicture picture = Create<AmbiencePicture>("Ambiance", parent.transform);
        picture.look = preset.settings;
        picture.sky = preset.sky;
        return picture;
    }

    protected override void Draw(NeonPen pen)
    {
        Rect r = rectTransform.rect;
        float ground = r.yMin + r.height * 0.34f;
        pen.Alpha = color.a;

        pen.From(r.xMin, ground);
        pen.To(r.xMax, ground);
        pen.To(r.xMax, r.yMax);
        pen.To(r.xMin, r.yMax);
        pen.Fill(look.skyHorizon, look.skyTop);

        if (sky != null && sky.sunSize > 0f)
        {
            float radius = Mathf.Clamp(sky.sunSize * 0.7f, 5f, r.height * 0.24f);
            pen.Disc(new Vector2(r.center.x + r.width * 0.18f, ground + r.height * 0.3f), radius, sky.sunColor);
        }

        pen.From(r.xMin, r.yMin);
        pen.To(r.xMax, r.yMin);
        pen.To(r.xMax, ground);
        pen.To(r.xMin, ground);
        pen.Fill(look.floor, Color.Lerp(look.floor, look.neon, 0.3f));

        // La grille du sol, en fuite vers l'horizon.
        Color line = NeonStyle.Fade(look.neon, 0.6f);
        for (int i = -2; i <= 2; i++)
            pen.Line(new Vector2(r.center.x + i * r.width * 0.09f, ground), new Vector2(r.center.x + i * r.width * 0.23f, r.yMin), 1.2f, line);
        pen.Glow(8f, 0.6f);
        pen.Line(new Vector2(r.xMin, ground), new Vector2(r.xMax, ground), 2f, look.neon);
        pen.Glow(0f, 0f);
    }
}

/// <summary>Le petit schéma des fenêtres de timing : le beat au milieu, Perfect autour, puis Good.</summary>
public class TimingPicture : NeonGraphic
{
    const float Shown = 0.45f;      // secondes de chaque côté du beat

    float perfect, good;

    public static TimingPicture Create(Component parent)
    {
        return Create<TimingPicture>("Fenêtres", parent.transform);
    }

    public void Set(float newPerfect, float newGood)
    {
        if (perfect == newPerfect && good == newGood)
            return;

        perfect = newPerfect;
        good = newGood;
        Redraw();
    }

    protected override void Draw(NeonPen pen)
    {
        Rect r = rectTransform.rect;
        pen.Alpha = color.a;

        Zone(pen, r, Shown, NeonStyle.Fade(NeonStyle.Miss, 0.22f));
        Zone(pen, r, good, NeonStyle.Fade(NeonStyle.Good, 0.6f));
        Zone(pen, r, perfect, NeonStyle.Perfect);

        pen.Glow(12f, 0.8f);
        pen.Line(new Vector2(r.center.x, r.yMin - 4f), new Vector2(r.center.x, r.yMax + 4f), 3f, Color.white);
        pen.Glow(0f, 0f);
    }

    static void Zone(NeonPen pen, Rect r, float seconds, Color color)
    {
        float half = r.width * 0.5f * Mathf.Clamp01(seconds / Shown);
        pen.From(r.center.x - half, r.yMin);
        pen.To(r.center.x + half, r.yMin);
        pen.To(r.center.x + half, r.yMax);
        pen.To(r.center.x - half, r.yMax);
        pen.Fill(color);
    }
}
