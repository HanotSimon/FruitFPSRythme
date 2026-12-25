using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Dessine des traits, des cercles et des flèches de lumière dans la scène, d'une épaisseur constante à l'écran.
/// Tout est redessiné à chaque image dans un seul mesh : <see cref="Begin"/>, les formes, puis <see cref="End"/>.
/// Épaisseurs en px de référence (écran de 1080 px de haut), positions dans le monde.
/// </summary>
public class LinePainter
{
    readonly GameObject holder;
    readonly Mesh mesh;
    readonly Material material;
    readonly List<Vector3> positions = new List<Vector3>(4096);
    readonly List<Color> colors = new List<Color>(4096);
    readonly List<Vector2> uvs = new List<Vector2>(4096);
    readonly List<int> triangles = new List<int>(8192);

    Vector3 eye;
    Vector3 forward;
    float near;
    float pixel;        // taille d'un px de référence à un mètre de l'œil

    /// <param name="onTop">Vrai : visible à travers le décor (poignées, sélection).</param>
    public LinePainter(string name, Transform parent, bool onTop)
    {
        holder = new GameObject(name);
        holder.transform.SetParent(parent, false);

        mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
        mesh.MarkDynamic();
        holder.AddComponent<MeshFilter>().sharedMesh = mesh;

        Material source = GlowMaterials.Get(GlowShape.Auto);
        if (source != null)
        {
            // Des traits nets et de couleur franche : pas de cœur blanc, et ils cachent ce qu'il y a derrière.
            material = new Material(source) { name = name };
            material.SetFloat(GlowMaterials.Intensity, 0.5f);
            material.SetFloat(GlowMaterials.Occlusion, 1f);
            material.SetFloat("_CoreSize", 1f);
            material.SetFloat("_CoreWhite", 0f);
            material.SetFloat("_HaloPower", 6f);
            material.SetFloat("_SoftDistance", 0f);
            material.SetFloat("_NearFade", 0f);
            material.SetFloat("_Cull", (float)CullMode.Off);
            material.SetFloat("_ZTest", (float)(onTop ? CompareFunction.Always : CompareFunction.LessEqual));
            material.renderQueue = onTop ? 3500 : 3020;
        }

        MeshRenderer view = holder.AddComponent<MeshRenderer>();
        view.sharedMaterial = material;
        view.shadowCastingMode = ShadowCastingMode.Off;
        view.receiveShadows = false;
        view.enabled = material != null;
    }

    public void Destroy()
    {
        Object.Destroy(mesh);
        if (material != null)
            Object.Destroy(material);
        if (holder != null)
            Object.Destroy(holder);
    }

    public void Begin(Camera camera)
    {
        positions.Clear();
        colors.Clear();
        uvs.Clear();
        triangles.Clear();

        eye = camera.transform.position;
        forward = camera.transform.forward;
        near = camera.nearClipPlane + 0.05f;
        pixel = 2f * Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad) / 1080f;
    }

    public void End()
    {
        mesh.Clear();
        mesh.SetVertices(positions);
        mesh.SetColors(colors);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0, false);
        // Toujours dans le champ : pas de calcul de boîte à chaque image.
        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 5000f);
    }

    /// <summary>Longueur dans le monde de ce nombre de px de référence, à cet endroit.</summary>
    public float WorldSize(Vector3 point, float px)
    {
        return Mathf.Max(near, Vector3.Dot(point - eye, forward)) * pixel * px;
    }

    // ---------- Traits ----------

    public void Line(Vector3 a, Vector3 b, Color color, float px = 2f)
    {
        Line(a, b, color, color, px);
    }

    /// <summary>Trait dont la couleur passe de l'une à l'autre (pour les fondus).</summary>
    public void Line(Vector3 a, Vector3 b, Color colorA, Color colorB, float px)
    {
        float da = Vector3.Dot(a - eye, forward), db = Vector3.Dot(b - eye, forward);
        if (da < near && db < near)
            return;

        // Un bout derrière la caméra : on coupe le trait juste devant.
        if (da < near)
        {
            a = Vector3.Lerp(a, b, (near - da) / (db - da));
            da = near;
        }
        else if (db < near)
        {
            b = Vector3.Lerp(b, a, (near - db) / (da - db));
            db = near;
        }

        Vector3 side = Vector3.Cross(b - a, eye - (a + b) * 0.5f);
        if (side.sqrMagnitude < 1e-10f)
            return;
        side.Normalize();

        // Le shader adoucit les bords : on élargit un peu pour garder l'épaisseur demandée.
        float half = pixel * (px + 1.2f) * 0.65f;
        Vector3 wa = side * (da * half), wb = side * (db * half);
        int first = positions.Count;
        Add(a - wa, colorA, 0f, 0f);
        Add(a + wa, colorA, 1f, 0f);
        Add(b + wb, colorB, 1f, 1f);
        Add(b - wb, colorB, 0f, 1f);
        Quad(first);
    }

    public void Dashed(Vector3 a, Vector3 b, Color color, float px, float dash)
    {
        float length = Vector3.Distance(a, b);
        int count = Mathf.Clamp(Mathf.CeilToInt(length / Mathf.Max(0.01f, dash * 2f)), 1, 80);
        for (int i = 0; i < count; i++)
            Line(Vector3.Lerp(a, b, i / (float)count), Vector3.Lerp(a, b, (i + 0.55f) / count), color, px);
    }

    public void Circle(Vector3 center, Vector3 normal, float radius, Color color, float px = 2f, int sides = 48)
    {
        Frame(normal, out Vector3 u, out Vector3 v);
        Vector3 previous = center + u * radius;
        for (int i = 1; i <= sides; i++)
        {
            float angle = i * Mathf.PI * 2f / sides;
            Vector3 next = center + (u * Mathf.Cos(angle) + v * Mathf.Sin(angle)) * radius;
            Line(previous, next, color, px);
            previous = next;
        }
    }

    /// <summary>Les 12 arêtes d'une boîte, dans le repère donné.</summary>
    public void Box(Matrix4x4 matrix, Bounds bounds, Color color, float px = 2f)
    {
        for (int axis = 0; axis < 3; axis++)
        {
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = bounds.extents;
                a[(axis + 1) % 3] *= (i & 1) * 2 - 1;
                a[(axis + 2) % 3] *= (i & 2) - 1;
                Vector3 b = a;
                b[axis] = -b[axis];
                Line(matrix.MultiplyPoint3x4(bounds.center + a), matrix.MultiplyPoint3x4(bounds.center + b), color, px);
            }
        }
    }

    /// <summary>Flèche : un trait et une pointe tournée vers la caméra.</summary>
    public void Arrow(Vector3 from, Vector3 to, Color color, float px, float headPx)
    {
        Vector3 direction = (to - from).normalized;
        float head = WorldSize(to, headPx);
        Line(from, to - direction * head * 0.8f, color, px);
        Head(to, direction, color, head, head * 0.42f);
    }

    /// <summary>Pointe de flèche (longueur et demi-largeur en mètres).</summary>
    public void Head(Vector3 tip, Vector3 direction, Color color, float length, float halfWidth)
    {
        Vector3 side = Vector3.Cross(direction, eye - tip).normalized * halfWidth;
        Vector3 back = tip - direction * length;
        Triangle(tip, back - side, back + side, color);
    }

    /// <summary>Chevron plat posé dans un plan, tourné vers « direction ».</summary>
    public void Chevron(Vector3 tip, Vector3 direction, Vector3 normal, float size, Color color, float px)
    {
        Vector3 side = Vector3.Cross(normal, direction).normalized * size * 0.7f;
        Line(tip - direction * size + side, tip, color, px);
        Line(tip - direction * size - side, tip, color, px);
    }

    // ---------- Surfaces ----------

    /// <summary>Pastille ronde face à la caméra.</summary>
    public void Dot(Vector3 center, Color color, float px)
    {
        if (Vector3.Dot(center - eye, forward) < near)
            return;

        float size = WorldSize(center, px) * 0.65f;
        Frame((eye - center).normalized, out Vector3 u, out Vector3 v);
        int first = positions.Count;
        Add(center - u * size - v * size, color, 0f, 0f);
        Add(center + u * size - v * size, color, 1f, 0f);
        Add(center + u * size + v * size, color, 1f, 1f);
        Add(center - u * size + v * size, color, 0f, 1f);
        Quad(first);
    }

    /// <summary>Disque doux posé dans un plan (ombre au sol).</summary>
    public void Disc(Vector3 center, Vector3 normal, float radius, Color color)
    {
        Frame(normal, out Vector3 u, out Vector3 v);
        int first = positions.Count;
        Add(center - (u + v) * radius, color, 0f, 0f);
        Add(center + (u - v) * radius, color, 1f, 0f);
        Add(center + (u + v) * radius, color, 1f, 1f);
        Add(center - (u - v) * radius, color, 0f, 1f);
        Quad(first);
    }

    public void Triangle(Vector3 a, Vector3 b, Vector3 c, Color color)
    {
        if (Vector3.Dot(a - eye, forward) < near || Vector3.Dot(b - eye, forward) < near || Vector3.Dot(c - eye, forward) < near)
            return;

        // Sans dégradé d'UV, le shader remplit la surface, mais deux fois moins fort que le milieu d'un trait.
        color = new Color(color.r * Boost, color.g * Boost, color.b * Boost, color.a);
        int first = positions.Count;
        Add(a, color, 0.5f, 0.5f);
        Add(b, color, 0.5f, 0.5f);
        Add(c, color, 0.5f, 0.5f);
        triangles.Add(first);
        triangles.Add(first + 1);
        triangles.Add(first + 2);
    }

    // Le double en lumière, exprimé en couleur d'écran.
    const float Boost = 1.37f;

    public void Fill(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
    {
        Triangle(a, b, c, color);
        Triangle(a, c, d, color);
    }

    // ---------- Aides ----------

    void Add(Vector3 position, Color color, float u, float v)
    {
        positions.Add(position);
        colors.Add(color.linear);
        uvs.Add(new Vector2(u, v));
    }

    void Quad(int first)
    {
        triangles.Add(first);
        triangles.Add(first + 1);
        triangles.Add(first + 2);
        triangles.Add(first);
        triangles.Add(first + 2);
        triangles.Add(first + 3);
    }

    /// <summary>Deux directions qui, avec « normal », forment un repère.</summary>
    public static void Frame(Vector3 normal, out Vector3 u, out Vector3 v)
    {
        u = Vector3.Cross(normal, Mathf.Abs(normal.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
        v = Vector3.Cross(normal, u);
    }
}
