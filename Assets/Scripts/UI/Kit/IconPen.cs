using UnityEngine;

/// <summary>
/// Dessine une icône dans une texture, sur une grille de 24 × 24 (0,0 en bas à gauche), avec des bords lissés.
/// </summary>
public class IconPen
{
    /// <summary>Épaisseur des traits, en cases de la grille.</summary>
    public float Width = 2f;

    readonly float[] pixels;
    readonly int stride;
    int left, bottom, size;
    float unit;

    public IconPen(float[] pixels, int stride)
    {
        this.pixels = pixels;
        this.stride = stride;
    }

    public void Begin(int x, int y, int iconSize)
    {
        left = x;
        bottom = y;
        size = iconSize;
        unit = iconSize / 24f;
        Width = 2f;
    }

    /// <summary>Ligne brisée : x1, y1, x2, y2...</summary>
    public void Line(params float[] xy)
    {
        for (int i = 0; i + 3 < xy.Length; i += 2)
            Segment(xy[i], xy[i + 1], xy[i + 2], xy[i + 3], 1f);
    }

    /// <summary>Contour fermé.</summary>
    public void Loop(params float[] xy)
    {
        Line(xy);
        int last = xy.Length - 2;
        Segment(xy[last], xy[last + 1], xy[0], xy[1], 1f);
    }

    /// <summary>Arc de cercle, angles en degrés (0 = à droite, 90 = en haut).</summary>
    public void Arc(float x, float y, float radius, float from = 0f, float sweep = 360f)
    {
        int steps = Mathf.Max(3, Mathf.CeilToInt(Mathf.Abs(sweep) / 12f));
        float px = x + Mathf.Cos(from * Mathf.Deg2Rad) * radius, py = y + Mathf.Sin(from * Mathf.Deg2Rad) * radius;
        for (int i = 1; i <= steps; i++)
        {
            float angle = (from + sweep * i / steps) * Mathf.Deg2Rad;
            float nx = x + Mathf.Cos(angle) * radius, ny = y + Mathf.Sin(angle) * radius;
            Segment(px, py, nx, ny, 1f);
            px = nx;
            py = ny;
        }
    }

    /// <summary>Forme pleine et convexe, dans n'importe quel sens.</summary>
    public void Fill(params float[] xy)
    {
        Polygon(xy, 1f);
    }

    public void Disc(float x, float y, float radius)
    {
        float width = Width;
        Width = radius * 2f;
        Segment(x, y, x, y, 1f);
        Width = width;
    }

    /// <summary>Efface une ligne déjà dessinée (trou dans une forme pleine).</summary>
    public void EraseLine(params float[] xy)
    {
        for (int i = 0; i + 3 < xy.Length; i += 2)
            Segment(xy[i], xy[i + 1], xy[i + 2], xy[i + 3], 0f);
    }

    public void EraseDisc(float x, float y, float radius)
    {
        float width = Width;
        Width = radius * 2f;
        Segment(x, y, x, y, 0f);
        Width = width;
    }

    // ---------- Mécanique ----------

    void Segment(float ax, float ay, float bx, float by, float ink)
    {
        ax *= unit; ay *= unit; bx *= unit; by *= unit;
        float half = Width * unit * 0.5f;
        float dx = bx - ax, dy = by - ay;
        float lengthSquared = Mathf.Max(0.0001f, dx * dx + dy * dy);

        Area(Mathf.Min(ax, bx) - half, Mathf.Min(ay, by) - half, Mathf.Max(ax, bx) + half, Mathf.Max(ay, by) + half,
            out int x0, out int y0, out int x1, out int y1);

        for (int y = y0; y <= y1; y++)
        {
            for (int x = x0; x <= x1; x++)
            {
                float px = x + 0.5f - ax, py = y + 0.5f - ay;
                float t = Mathf.Clamp01((px * dx + py * dy) / lengthSquared);
                float ex = px - dx * t, ey = py - dy * t;
                Blend(x, y, half + 0.5f - Mathf.Sqrt(ex * ex + ey * ey), ink);
            }
        }
    }

    void Polygon(float[] xy, float ink)
    {
        int count = xy.Length / 2;
        float minX = 99f, minY = 99f, maxX = -99f, maxY = -99f, area = 0f;
        for (int i = 0; i < count; i++)
        {
            int j = (i + 1) % count;
            minX = Mathf.Min(minX, xy[i * 2]);
            maxX = Mathf.Max(maxX, xy[i * 2]);
            minY = Mathf.Min(minY, xy[i * 2 + 1]);
            maxY = Mathf.Max(maxY, xy[i * 2 + 1]);
            area += xy[i * 2] * xy[j * 2 + 1] - xy[j * 2] * xy[i * 2 + 1];
        }

        float side = area >= 0f ? 1f : -1f;
        Area(minX * unit, minY * unit, maxX * unit, maxY * unit, out int x0, out int y0, out int x1, out int y1);

        for (int y = y0; y <= y1; y++)
        {
            for (int x = x0; x <= x1; x++)
            {
                // À l'intérieur d'une forme convexe, on est du bon côté de tous les bords.
                float inside = 99f;
                for (int i = 0; i < count; i++)
                {
                    int j = (i + 1) % count;
                    float ax = xy[i * 2] * unit, ay = xy[i * 2 + 1] * unit;
                    float ex = xy[j * 2] * unit - ax, ey = xy[j * 2 + 1] * unit - ay;
                    float cross = ex * (y + 0.5f - ay) - ey * (x + 0.5f - ax);
                    inside = Mathf.Min(inside, side * cross / Mathf.Sqrt(ex * ex + ey * ey));
                }

                Blend(x, y, inside + 0.5f, ink);
            }
        }
    }

    void Area(float minX, float minY, float maxX, float maxY, out int x0, out int y0, out int x1, out int y1)
    {
        x0 = Mathf.Max(0, Mathf.FloorToInt(minX) - 1);
        y0 = Mathf.Max(0, Mathf.FloorToInt(minY) - 1);
        x1 = Mathf.Min(size - 1, Mathf.CeilToInt(maxX) + 1);
        y1 = Mathf.Min(size - 1, Mathf.CeilToInt(maxY) + 1);
    }

    void Blend(int x, int y, float coverage, float ink)
    {
        if (coverage <= 0f)
            return;

        int index = (bottom + y) * stride + left + x;
        coverage = Mathf.Min(1f, coverage);
        pixels[index] = ink > 0f ? Mathf.Max(pixels[index], coverage) : Mathf.Min(pixels[index], 1f - coverage);
    }
}
