using System.Collections.Generic;
using UnityEngine;

/// <summary>Contours et petites pièces qui reviennent dans plusieurs modèles.</summary>
public static class Shapes
{
    /// <summary>Éclair, centré, de cette hauteur.</summary>
    public static Vector2[] Bolt(float height)
    {
        Vector2[] p =
        {
            new Vector2(0.10f, 0.50f), new Vector2(0.30f, 0.50f), new Vector2(0.10f, 0.12f), new Vector2(0.32f, 0.12f),
            new Vector2(-0.16f, -0.50f), new Vector2(-0.02f, -0.04f), new Vector2(-0.26f, -0.04f), new Vector2(-0.06f, 0.50f)
        };
        for (int i = 0; i < p.Length; i++)
            p[i] *= height;
        return p;
    }

    /// <summary>Flèche vers le haut, centrée.</summary>
    public static Vector2[] Arrow(float width, float height)
    {
        float w = width * 0.5f, h = height * 0.5f, neck = height * 0.02f;
        return new[]
        {
            new Vector2(0f, h), new Vector2(w, -neck), new Vector2(w * 0.42f, -neck), new Vector2(w * 0.42f, -h),
            new Vector2(-w * 0.42f, -h), new Vector2(-w * 0.42f, -neck), new Vector2(-w, -neck)
        };
    }

    /// <summary>Rectangle aux coins coupés à 45°, la signature du jeu.</summary>
    public static Vector2[] CutRectangle(float width, float height, float cut)
    {
        float x = width * 0.5f, y = height * 0.5f;
        return new[]
        {
            new Vector2(-x + cut, y), new Vector2(x - cut, y), new Vector2(x, y - cut), new Vector2(x, -y + cut),
            new Vector2(x - cut, -y), new Vector2(-x + cut, -y), new Vector2(-x, -y + cut), new Vector2(-x, y - cut)
        };
    }

    /// <summary>Contour lissé qui passe par ces points (courbe de Catmull-Rom).</summary>
    public static Vector2[] Smooth(IList<Vector2> points, int steps = 4)
    {
        int n = points.Count;
        Vector2[] result = new Vector2[n * steps];
        for (int i = 0; i < n; i++)
        {
            Vector2 a = points[(i + n - 1) % n], b = points[i], c = points[(i + 1) % n], d = points[(i + 2) % n];
            for (int s = 0; s < steps; s++)
            {
                float t = (float)s / steps;
                result[i * steps + s] = 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));
            }
        }

        return result;
    }

    // Lettres en traits, dans une case de 0,6 × 1 : une enseigne au néon n'a besoin que de ça.
    static readonly Dictionary<char, Vector2[][]> Letters = new Dictionary<char, Vector2[][]>
    {
        { 'P', new[] { new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0.42f, 1f), new Vector2(0.6f, 0.86f), new Vector2(0.6f, 0.58f), new Vector2(0.42f, 0.44f), new Vector2(0.06f, 0.44f) } } },
        { 'U', new[] { new[] { new Vector2(0f, 1f), new Vector2(0f, 0.16f), new Vector2(0.16f, 0f), new Vector2(0.44f, 0f), new Vector2(0.6f, 0.16f), new Vector2(0.6f, 1f) } } },
        { 'L', new[] { new[] { new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(0.55f, 0f) } } },
        { 'R', new[] { new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0.42f, 1f), new Vector2(0.6f, 0.86f), new Vector2(0.6f, 0.6f), new Vector2(0.42f, 0.46f), new Vector2(0.06f, 0.46f) }, new[] { new Vector2(0.32f, 0.44f), new Vector2(0.62f, 0f) } } },
        { 'I', new[] { new[] { new Vector2(0.1f, 0f), new Vector2(0.1f, 1f) } } },
        { 'F', new[] { new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0.58f, 1f) }, new[] { new Vector2(0.06f, 0.52f), new Vector2(0.46f, 0.52f) } } }
    };

    /// <summary>Enseigne en tubes de néon, centrée en x, posée sur y = 0, lisible depuis -Z.</summary>
    /// <param name="slant">Penché vers la droite, comme le titre du jeu.</param>
    public static void NeonText(MeshBuilder b, string text, float height, float radius, float slant = 0.18f)
    {
        const float gap = 0.24f;
        float width = -gap;
        foreach (char c in text)
            width += Width(c) + gap;

        float x = -width * 0.5f;
        foreach (char c in text)
        {
            if (Letters.TryGetValue(c, out Vector2[][] strokes))
            {
                foreach (Vector2[] stroke in strokes)
                {
                    Vector3[] path = new Vector3[stroke.Length];
                    for (int i = 0; i < stroke.Length; i++)
                        path[i] = new Vector3((x + stroke[i].x + (stroke[i].y - 0.5f) * slant) * height, stroke[i].y * height, 0f);
                    b.Tube(path, radius, 6);
                }
            }

            x += Width(c) + gap;
        }
    }

    static float Width(char c)
    {
        return c == ' ' ? 0.3f : c == 'I' ? 0.2f : 0.6f;
    }
}
