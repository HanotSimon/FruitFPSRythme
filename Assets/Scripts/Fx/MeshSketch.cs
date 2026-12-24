using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Carnet à dessin en 3D : on y empile des formes simples (blocs, profils épais, tubes), puis on en fait un seul maillage.
/// Chaque facette a sa propre orientation : les arêtes restent nettes, comme du métal taillé.
/// </summary>
public class MeshSketch
{
    readonly List<Vector3> vertices = new List<Vector3>();
    readonly List<Vector3> normals = new List<Vector3>();
    readonly List<int> triangles = new List<int>();

    // Pour les maillages animés, qui repartent de ces points à chaque image.
    public List<Vector3> Vertices => vertices;
    public List<Vector3> Normals => normals;
    public List<int> Triangles => triangles;

    public Mesh ToMesh(string name)
    {
        Mesh mesh = new Mesh { name = name };
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    // ---------- Facettes ----------

    /// <summary>Triangle. Les points tournent dans le sens des aiguilles d'une montre, vus de l'extérieur.</summary>
    public void Triangle(Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
        int first = vertices.Count;
        vertices.Add(a);
        vertices.Add(b);
        vertices.Add(c);
        for (int i = 0; i < 3; i++)
        {
            normals.Add(normal);
            triangles.Add(first + i);
        }
    }

    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        Triangle(a, b, c);
        Triangle(a, c, d);
    }

    // ---------- Formes ----------

    public void Box(Vector3 center, Vector3 size, Quaternion rotation = default)
    {
        if (rotation == default)
            rotation = Quaternion.identity;

        Vector3 x = rotation * new Vector3(size.x * 0.5f, 0f, 0f);
        Vector3 y = rotation * new Vector3(0f, size.y * 0.5f, 0f);
        Vector3 z = rotation * new Vector3(0f, 0f, size.z * 0.5f);

        Face(center + x, y, z);
        Face(center - x, z, y);
        Face(center + y, z, x);
        Face(center - y, x, z);
        Face(center + z, x, y);
        Face(center - z, y, x);
    }

    // Rectangle dont l'extérieur est du côté de right × up.
    void Face(Vector3 center, Vector3 right, Vector3 up)
    {
        Quad(center - right - up, center + right - up, center + right + up, center - right + up);
    }

    /// <summary>
    /// Profil dessiné de côté (x = vers l'avant, y = vers le haut), épaissi de part et d'autre du plan central.
    /// </summary>
    /// <param name="outline">Contour du profil, dans n'importe quel sens. Il doit être visible en entier depuis son centre.</param>
    /// <param name="thickness">Épaisseur totale.</param>
    /// <param name="bevel">Largeur du biseau sur les bords, 0 = arêtes vives.</param>
    /// <param name="offset">Décalage sur le côté (vers la droite).</param>
    public void Extrude(IList<Vector2> outline, float thickness, float bevel = 0f, float offset = 0f)
    {
        Vector2[] full = Clockwise(outline);
        Vector2[] inset = bevel > 0f ? Inset(full, bevel) : full;
        float half = thickness * 0.5f;
        float shoulder = Mathf.Max(0f, half - bevel);

        Cap(inset, offset + half, true);
        Cap(inset, offset - half, false);
        if (bevel > 0f)
        {
            Band(inset, offset + half, full, offset + shoulder);
            Band(full, offset - shoulder, inset, offset - half);
        }
        if (shoulder > 0f)
            Band(full, offset + shoulder, full, offset - shoulder);
    }

    void Cap(Vector2[] outline, float side, bool right)
    {
        Vector2 center = Vector2.zero;
        foreach (Vector2 point in outline)
            center += point;
        center /= outline.Length;

        for (int i = 0; i < outline.Length; i++)
        {
            Vector2 a = outline[i], b = outline[(i + 1) % outline.Length];
            if (right)
                Triangle(Place(center, side), Place(b, side), Place(a, side));
            else
                Triangle(Place(center, side), Place(a, side), Place(b, side));
        }
    }

    // Relie deux contours : « near » du côté droit, « far » du côté gauche.
    void Band(Vector2[] near, float nearSide, Vector2[] far, float farSide)
    {
        for (int i = 0; i < near.Length; i++)
        {
            int j = (i + 1) % near.Length;
            Quad(Place(near[i], nearSide), Place(near[j], nearSide), Place(far[j], farSide), Place(far[i], farSide));
        }
    }

    static Vector3 Place(Vector2 point, float side)
    {
        return new Vector3(side, point.y, point.x);
    }

    /// <summary>Tube le long d'une suite de points.</summary>
    public void Tube(IList<Vector3> path, float radius, int sides = 8, bool closed = false)
    {
        int count = path.Count;
        Vector3[][] rings = new Vector3[count][];
        Vector3 up = Vector3.zero;

        for (int i = 0; i < count; i++)
        {
            Vector3 before = path[closed ? (i - 1 + count) % count : Mathf.Max(0, i - 1)];
            Vector3 after = path[closed ? (i + 1) % count : Mathf.Min(count - 1, i + 1)];
            Vector3 along = (after - before).normalized;

            // On garde la même référence d'un point à l'autre, pour que le tube ne se torde pas.
            up = Vector3.ProjectOnPlane(up, along);
            if (up.sqrMagnitude < 1e-4f)
                up = Vector3.Cross(along, Mathf.Abs(along.x) < 0.9f ? Vector3.right : Vector3.up);
            up.Normalize();
            Vector3 right = Vector3.Cross(up, along);

            rings[i] = new Vector3[sides];
            for (int s = 0; s < sides; s++)
            {
                float angle = (float)s / sides * Mathf.PI * 2f;
                rings[i][s] = path[i] + (right * Mathf.Cos(angle) + up * Mathf.Sin(angle)) * radius;
            }
        }

        int links = closed ? count : count - 1;
        for (int i = 0; i < links; i++)
        {
            Vector3[] a = rings[i], b = rings[(i + 1) % count];
            for (int s = 0; s < sides; s++)
            {
                int next = (s + 1) % sides;
                Quad(a[s], b[s], b[next], a[next]);
            }
        }

        if (closed)
            return;

        for (int s = 0; s < sides; s++)
        {
            int next = (s + 1) % sides;
            Triangle(path[0], rings[0][s], rings[0][next]);
            Triangle(path[count - 1], rings[count - 1][next], rings[count - 1][s]);
        }
    }

    /// <summary>Boule lisse, faite d'un icosaèdre redécoupé.</summary>
    public static Mesh Sphere(int cuts)
    {
        float g = (1f + Mathf.Sqrt(5f)) * 0.5f;
        List<Vector3> points = new List<Vector3>
        {
            new Vector3(-1, g, 0), new Vector3(1, g, 0), new Vector3(-1, -g, 0), new Vector3(1, -g, 0),
            new Vector3(0, -1, g), new Vector3(0, 1, g), new Vector3(0, -1, -g), new Vector3(0, 1, -g),
            new Vector3(g, 0, -1), new Vector3(g, 0, 1), new Vector3(-g, 0, -1), new Vector3(-g, 0, 1)
        };
        for (int i = 0; i < points.Count; i++)
            points[i] = points[i].normalized;

        List<int> faces = new List<int>
        {
            0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
            3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
        };

        for (int cut = 0; cut < cuts; cut++)
        {
            Dictionary<long, int> middles = new Dictionary<long, int>();
            List<int> smaller = new List<int>(faces.Count * 4);

            int Middle(int a, int b)
            {
                long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                if (!middles.TryGetValue(key, out int index))
                {
                    index = points.Count;
                    points.Add(((points[a] + points[b]) * 0.5f).normalized);
                    middles.Add(key, index);
                }
                return index;
            }

            for (int i = 0; i < faces.Count; i += 3)
            {
                int a = faces[i], b = faces[i + 1], c = faces[i + 2];
                int ab = Middle(a, b), bc = Middle(b, c), ca = Middle(c, a);
                smaller.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
            }

            faces = smaller;
        }

        Mesh mesh = new Mesh { name = "Boule" };
        mesh.SetVertices(points);
        mesh.SetNormals(points);        // rayon 1 : la direction est aussi la position
        mesh.SetTriangles(faces, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    // ---------- Contours ----------

    static Vector2[] Clockwise(IList<Vector2> outline)
    {
        float area = 0f;
        for (int i = 0; i < outline.Count; i++)
        {
            Vector2 a = outline[i], b = outline[(i + 1) % outline.Count];
            area += a.x * b.y - b.x * a.y;
        }

        Vector2[] points = new Vector2[outline.Count];
        for (int i = 0; i < points.Length; i++)
            points[i] = area > 0f ? outline[outline.Count - 1 - i] : outline[i];
        return points;
    }

    // Le même contour, rentré d'une distance fixe sur tous ses bords.
    static Vector2[] Inset(Vector2[] outline, float distance)
    {
        int count = outline.Length;
        Vector2[] points = new Vector2[count];
        for (int i = 0; i < count; i++)
        {
            Vector2 before = (outline[i] - outline[(i - 1 + count) % count]).normalized;
            Vector2 after = (outline[(i + 1) % count] - outline[i]).normalized;

            // Contour dans le sens des aiguilles d'une montre : l'intérieur est à droite de chaque bord.
            Vector2 inBefore = new Vector2(before.y, -before.x);
            Vector2 inAfter = new Vector2(after.y, -after.x);
            Vector2 mean = (inBefore + inAfter).normalized;
            float lengthen = 1f / Mathf.Max(0.45f, Vector2.Dot(mean, inAfter));
            points[i] = outline[i] + mean * (distance * lengthen);
        }
        return points;
    }
}
