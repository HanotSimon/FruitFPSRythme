using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Modelage de formes organiques (le crâne) : on mélange des boules et des boudins comme de la pâte à modeler,
/// puis on recouvre le tout d'une peau de triangles.
/// Une forme est une fonction : distance à sa surface, négative à l'intérieur.
/// </summary>
public static class Sculpt
{
    // ---------- Pâte à modeler ----------

    public static float Ellipsoid(Vector3 p, Vector3 center, Vector3 radius)
    {
        p -= center;
        Vector3 a = new Vector3(p.x / radius.x, p.y / radius.y, p.z / radius.z);
        Vector3 b = new Vector3(a.x / radius.x, a.y / radius.y, a.z / radius.z);
        float k = a.magnitude, g = b.magnitude;
        return g > 1e-6f ? k * (k - 1f) / g : -Mathf.Min(radius.x, Mathf.Min(radius.y, radius.z));
    }

    /// <summary>Boudin entre deux points.</summary>
    public static float Capsule(Vector3 p, Vector3 a, Vector3 b, float ra, float rb)
    {
        Vector3 pa = p - a, ba = b - a;
        float t = Mathf.Clamp01(Vector3.Dot(pa, ba) / Vector3.Dot(ba, ba));
        return (pa - ba * t).magnitude - Mathf.Lerp(ra, rb, t);
    }

    public static float RoundBox(Vector3 p, Vector3 center, Vector3 half, float round)
    {
        p -= center;
        Vector3 q = new Vector3(Mathf.Abs(p.x) - half.x + round, Mathf.Abs(p.y) - half.y + round, Mathf.Abs(p.z) - half.z + round);
        return Vector3.Max(q, Vector3.zero).magnitude + Mathf.Min(Mathf.Max(q.x, Mathf.Max(q.y, q.z)), 0f) - round;
    }

    /// <summary>Colle deux formes en fondant la jonction sur cette largeur.</summary>
    public static float Join(float a, float b, float blend)
    {
        float h = Mathf.Max(blend - Mathf.Abs(a - b), 0f) / blend;
        return Mathf.Min(a, b) - h * h * blend * 0.25f;
    }

    /// <summary>Creuse la forme « hole » dans la forme « a ».</summary>
    public static float Carve(float a, float hole, float blend)
    {
        return -Join(-a, hole, blend);
    }

    // ---------- Peau ----------

    /// <summary>Recouvre la forme de triangles et l'ajoute au modèle, avec la matière en cours.</summary>
    /// <param name="cell">Finesse, en mètres.</param>
    public static void Skin(MeshBuilder b, Func<Vector3, float> shape, Vector3 min, Vector3 max, float cell)
    {
        int nx = Mathf.CeilToInt((max.x - min.x) / cell) + 1, ny = Mathf.CeilToInt((max.y - min.y) / cell) + 1, nz = Mathf.CeilToInt((max.z - min.z) / cell) + 1;
        float[] value = new float[nx * ny * nz];
        int At(int x, int y, int z) => x + nx * (y + ny * z);
        Vector3 Point(int x, int y, int z) => min + new Vector3(x, y, z) * cell;

        for (int z = 0; z < nz; z++)
            for (int y = 0; y < ny; y++)
                for (int x = 0; x < nx; x++)
                    value[At(x, y, z)] = shape(Point(x, y, z));

        // Un sommet par case traversée par la surface, au milieu des points de passage.
        int[] vertex = new int[value.Length];
        List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
        for (int z = 0; z < nz - 1; z++)
        {
            for (int y = 0; y < ny - 1; y++)
            {
                for (int x = 0; x < nx - 1; x++)
                {
                    Vector3 sum = Vector3.zero;
                    int count = 0;
                    for (int axis = 0; axis < 3; axis++)
                    {
                        for (int k = 0; k < 4; k++)
                        {
                            int u = k & 1, v = k >> 1;
                            int x0 = x + (axis == 0 ? 0 : u), y0 = y + (axis == 1 ? 0 : axis == 0 ? u : v), z0 = z + (axis == 2 ? 0 : v);
                            int x1 = x0 + (axis == 0 ? 1 : 0), y1 = y0 + (axis == 1 ? 1 : 0), z1 = z0 + (axis == 2 ? 1 : 0);
                            float a = value[At(x0, y0, z0)], c = value[At(x1, y1, z1)];
                            if (a < 0f == c < 0f)
                                continue;
                            sum += Vector3.Lerp(Point(x0, y0, z0), Point(x1, y1, z1), a / (a - c));
                            count++;
                        }
                    }

                    vertex[At(x, y, z)] = -1;
                    if (count == 0)
                        continue;

                    Vector3 p = sum / count;
                    vertex[At(x, y, z)] = points.Count;
                    points.Add(p);
                    const float e = 0.02f;
                    normals.Add(new Vector3(
                        shape(p + Vector3.right * e) - shape(p - Vector3.right * e),
                        shape(p + Vector3.up * e) - shape(p - Vector3.up * e),
                        shape(p + Vector3.forward * e) - shape(p - Vector3.forward * e)).normalized);
                }
            }
        }

        // Une face entre les quatre cases qui partagent une arête traversée.
        List<int> triangles = new List<int>();
        for (int z = 1; z < nz - 1; z++)
        {
            for (int y = 1; y < ny - 1; y++)
            {
                for (int x = 1; x < nx - 1; x++)
                {
                    bool inside = value[At(x, y, z)] < 0f;
                    if (inside != value[At(x + 1, y, z)] < 0f)
                        Quad(vertex[At(x, y - 1, z - 1)], vertex[At(x, y, z - 1)], vertex[At(x, y, z)], vertex[At(x, y - 1, z)]);
                    if (inside != value[At(x, y + 1, z)] < 0f)
                        Quad(vertex[At(x - 1, y, z - 1)], vertex[At(x - 1, y, z)], vertex[At(x, y, z)], vertex[At(x, y, z - 1)]);
                    if (inside != value[At(x, y, z + 1)] < 0f)
                        Quad(vertex[At(x - 1, y - 1, z)], vertex[At(x, y - 1, z)], vertex[At(x, y, z)], vertex[At(x - 1, y, z)]);
                }
            }
        }

        b.Surface(points, normals, triangles);

        void Quad(int i, int j, int k, int l)
        {
            // Chaque triangle se tourne du côté de ses normales : pas de face à l'envers possible.
            Triangle(i, j, k);
            Triangle(i, k, l);
        }

        void Triangle(int i, int j, int k)
        {
            Vector3 face = Vector3.Cross(points[j] - points[i], points[k] - points[i]);
            bool right = Vector3.Dot(face, normals[i] + normals[j] + normals[k]) >= 0f;
            triangles.Add(i);
            triangles.Add(right ? j : k);
            triangles.Add(right ? k : j);
        }
    }
}
