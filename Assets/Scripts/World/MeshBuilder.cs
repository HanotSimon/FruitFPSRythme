using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Motif dessiné par le shader Pulp/Block sur une face. Les numéros doivent rester les mêmes que dans le shader.</summary>
public enum Pattern
{
    None = 0,
    Panels = 1,     // quadrillage discret
    Grille = 2,     // tissu de façade d'ampli
    Chevrons = 3,   // flèches lumineuses qui défilent
    Equalizer = 4,  // barres qui montent sur le beat
    Grooves = 5     // sillons (cymbale, disque)
}

/// <summary>De quoi est fait un morceau de modèle : un seul matériau suffit ensuite pour tout l'objet.</summary>
public struct Matter
{
    public float neon;      // 1 = tube de néon
    public float shade;     // clarté : 1 = normale, 2 = deux fois plus clair
    public float metal;     // 1 = chrome
    public float paint;     // 1 = laque de la couleur du néon
    public float beat;      // réaction au beat : 1 = normale, 0 = lumière fixe
    public Pattern pattern;
    public bool edges;      // arêtes néon

    /// <summary>Bloc sombre aux arêtes néon : l'habit de presque tout le décor.</summary>
    public static readonly Matter Block = new Matter { shade = 1f, beat = 1f, pattern = Pattern.Panels, edges = true };
    /// <summary>Comme Block, sans arêtes ni motif.</summary>
    public static readonly Matter Plain = new Matter { shade = 1f, beat = 1f };
    public static readonly Matter Dark = new Matter { shade = 0.45f, beat = 1f };
    public static readonly Matter Neon = new Matter { neon = 1f, shade = 1f, beat = 1f };
    /// <summary>Petite lumière fixe (voyants, boutons).</summary>
    public static readonly Matter Led = new Matter { neon = 0.6f, shade = 1f, beat = 0f };
    public static readonly Matter Chrome = new Matter { shade = 1f, metal = 1f, beat = 1f };
    public static readonly Matter Steel = new Matter { shade = 0.55f, metal = 0.85f, beat = 1f };
    /// <summary>Laque brillante de la couleur choisie pour l'objet.</summary>
    public static readonly Matter Paint = new Matter { shade = 1f, paint = 1f, beat = 1f };
    public static readonly Matter Grille = new Matter { shade = 0.8f, beat = 1f, pattern = Pattern.Grille };

    public Matter Shaded(float value) { Matter m = this; m.shade = value; return m; }
    public Matter With(Pattern value) { Matter m = this; m.pattern = value; return m; }
    public Matter WithEdges(bool value = true) { Matter m = this; m.edges = value; return m; }
    public Matter Beating(float value) { Matter m = this; m.beat = value; return m; }
}

/// <summary>
/// Petit atelier de modelage : on empile des boîtes, des cylindres, des tubes... et on obtient un mesh.
/// Chaque sommet retient sa place sur sa face, pour que le shader Pulp/Block dessine des arêtes néon
/// de la même épaisseur partout, même quand l'objet est étiré.
///
/// Repère : +Y vers le haut. Une face se décrit vue de l'extérieur : bas gauche, bas droite, haut droite, haut gauche.
/// </summary>
public class MeshBuilder
{
    // Arêtes allumées d'une face (mêmes valeurs que dans PulpLit.hlsl)
    public const int Left = 1;
    public const int Right = 2;
    public const int Bottom = 4;
    public const int Top = 8;
    public const int Slope = 16;    // grand côté d'un triangle
    public const int All = Left | Right | Bottom | Top;

    const float BakedMark = 7f;     // PULP_BAKED dans PulpLit.hlsl

    public readonly List<Vector3> positions = new List<Vector3>();
    public readonly List<Vector3> normals = new List<Vector3>();
    public readonly List<Color32> matters = new List<Color32>();
    public readonly List<Vector4> faces = new List<Vector4>();
    public readonly List<Vector4> sidesU = new List<Vector4>();
    public readonly List<Vector4> sidesV = new List<Vector4>();
    public readonly List<int> triangles = new List<int>();

    /// <summary>Matière des prochaines formes.</summary>
    public Matter matter = Matter.Block;

    Matrix4x4 pose = Matrix4x4.identity;
    bool mirrored;
    readonly Stack<Matrix4x4> poses = new Stack<Matrix4x4>();

    public MeshBuilder() { }

    public MeshBuilder(Matter matter)
    {
        this.matter = matter;
    }

    public bool IsEmpty => triangles.Count == 0;

    // ---------- Déplacer ce qu'on construit ----------

    /// <summary>
    /// Les formes ajoutées dans le bloc sont placées, tournées et étirées ensemble :
    /// using (b.At(position, rotation)) { b.Box(...); }
    /// </summary>
    public Placement At(Vector3 position, Vector3 euler = default, Vector3? scale = null)
    {
        poses.Push(pose);
        SetPose(pose * Pose(position, euler, scale ?? Vector3.one));
        return new Placement(this);
    }

    public readonly struct Placement : IDisposable
    {
        readonly MeshBuilder builder;

        public Placement(MeshBuilder builder)
        {
            this.builder = builder;
        }

        public void Dispose()
        {
            builder.SetPose(builder.poses.Pop());
        }
    }

    void SetPose(Matrix4x4 value)
    {
        pose = value;
        Vector3 x = pose.GetColumn(0), y = pose.GetColumn(1), z = pose.GetColumn(2);
        mirrored = Vector3.Dot(Vector3.Cross(x, y), z) < 0f;
    }

    /// <summary>Position, rotation (dans l'ordre d'Unity : Z, X puis Y) et taille réunies.</summary>
    public static Matrix4x4 Pose(Vector3 position, Vector3 euler, Vector3 scale)
    {
        float x = euler.x * Mathf.Deg2Rad, y = euler.y * Mathf.Deg2Rad, z = euler.z * Mathf.Deg2Rad;
        float cx = Mathf.Cos(x), sx = Mathf.Sin(x);
        float cy = Mathf.Cos(y), sy = Mathf.Sin(y);
        float cz = Mathf.Cos(z), sz = Mathf.Sin(z);

        Vector4 right = new Vector3(cy * cz + sy * sx * sz, cx * sz, -sy * cz + cy * sx * sz) * scale.x;
        Vector4 up = new Vector3(-cy * sz + sy * sx * cz, cx * cz, sy * sz + cy * sx * cz) * scale.y;
        Vector4 forward = new Vector3(sy * cx, -sx, cy * cx) * scale.z;
        return new Matrix4x4(right, up, forward, new Vector4(position.x, position.y, position.z, 1f));
    }

    // ---------- Faces ----------

    /// <summary>Face à quatre coins, vue de l'extérieur : bas gauche, bas droite, haut droite, haut gauche.</summary>
    /// <param name="lit">Arêtes allumées ; -1 = toutes si la matière en a.</param>
    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int lit = -1)
    {
        a = pose.MultiplyPoint3x4(a);
        b = pose.MultiplyPoint3x4(b);
        c = pose.MultiplyPoint3x4(c);
        d = pose.MultiplyPoint3x4(d);

        Vector3 normal = Vector3.Cross(d - a, b - a) + Vector3.Cross(b - c, d - c);
        normal = Normal(normal);
        int edges = lit >= 0 ? lit : matter.edges ? All : 0;

        // Chaque coin garde ses propres côtés : la distance aux arêtes reste juste sur un trapèze.
        int first = positions.Count;
        Add(a, normal, 0f, 0f, b - a, d - a, edges);
        Add(b, normal, 1f, 0f, b - a, c - b, edges);
        Add(c, normal, 1f, 1f, c - d, c - b, edges);
        Add(d, normal, 0f, 1f, c - d, d - a, edges);
        Face(first, first + 3, first + 2);
        Face(first, first + 2, first + 1);
    }

    /// <summary>Triangle vu de l'extérieur : a, puis b à droite, puis c en haut. Arêtes : Bottom = ab, Left = ac, Slope = bc.</summary>
    public void Triangle(Vector3 a, Vector3 b, Vector3 c, int lit = -1)
    {
        a = pose.MultiplyPoint3x4(a);
        b = pose.MultiplyPoint3x4(b);
        c = pose.MultiplyPoint3x4(c);

        Vector3 normal = Normal(Vector3.Cross(c - a, b - a));
        int edges = lit >= 0 ? lit : matter.edges ? Left | Bottom | Slope : 0;

        int first = positions.Count;
        Add(a, normal, 0f, 0f, b - a, c - a, edges);
        Add(b, normal, 1f, 0f, b - a, c - a, edges);
        Add(c, normal, 0f, 1f, b - a, c - a, edges);
        Face(first, first + 2, first + 1);
    }

    /// <summary>Polygone convexe, coins dans le sens des aiguilles d'une montre vu de l'extérieur. Le contour est allumé si la matière a des arêtes.</summary>
    public void Fan(IList<Vector3> corners, int lit = -1)
    {
        Vector3 center = Vector3.zero;
        foreach (Vector3 corner in corners)
            center += corner;
        center /= corners.Count;

        int edges = lit >= 0 ? lit : matter.edges ? Slope : 0;
        for (int i = 0; i < corners.Count; i++)
            Triangle(center, corners[(i + 1) % corners.Count], corners[i], edges);
    }

    // Les normales d'une pièce en miroir sont calculées à l'envers : on les remet dehors.
    Vector3 Normal(Vector3 n)
    {
        return mirrored ? -n.normalized : n.normalized;
    }

    void Face(int a, int b, int c)
    {
        triangles.Add(a);
        triangles.Add(mirrored ? c : b);
        triangles.Add(mirrored ? b : c);
    }

    int Add(Vector3 position, Vector3 normal, float u, float v, Vector3 sideU, Vector3 sideV, int edges)
    {
        positions.Add(position);
        normals.Add(normal);
        matters.Add(new Color32(Byte(matter.neon), Byte(matter.shade * 0.5f), Byte(matter.metal), Byte(matter.paint)));
        faces.Add(new Vector4(u, v, matter.beat, (int)matter.pattern));
        sidesU.Add(new Vector4(sideU.x, sideU.y, sideU.z, BakedMark));
        sidesV.Add(new Vector4(sideV.x, sideV.y, sideV.z, edges));
        return positions.Count - 1;
    }

    static byte Byte(float value)
    {
        return (byte)Mathf.Clamp(Mathf.RoundToInt(value * 255f), 0, 255);
    }

    // Sommet d'une forme ronde : la normale est donnée, puis tournée avec la pièce.
    int AddSmooth(Vector3 position, Vector3 normal, float u, float v, Vector3 sideU, Vector3 sideV, int edges)
    {
        Vector3 x = pose.GetColumn(0), y = pose.GetColumn(1), z = pose.GetColumn(2);
        Vector3 n = Vector3.Cross(y, z) * normal.x + Vector3.Cross(z, x) * normal.y + Vector3.Cross(x, y) * normal.z;
        if (mirrored)
            n = -n;
        return Add(pose.MultiplyPoint3x4(position), n.normalized, u, v, pose.MultiplyVector(sideU), pose.MultiplyVector(sideV), edges);
    }

    void SmoothQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd, int edges)
    {
        int first = positions.Count;
        AddSmooth(a, na, 0f, 0f, b - a, d - a, edges);
        AddSmooth(b, nb, 1f, 0f, b - a, c - b, edges);
        AddSmooth(c, nc, 1f, 1f, c - d, c - b, edges);
        AddSmooth(d, nd, 0f, 1f, c - d, d - a, edges);
        Face(first, first + 3, first + 2);
        Face(first, first + 2, first + 1);
    }

    /// <summary>Ajoute une surface déjà calculée (formes sculptées) : un sommet par point, sans arêtes.</summary>
    public void Surface(IList<Vector3> points, IList<Vector3> pointNormals, IList<int> indices)
    {
        int first = positions.Count;
        for (int i = 0; i < points.Count; i++)
            AddSmooth(points[i], pointNormals[i], 0.5f, 0.5f, Vector3.right, Vector3.up, 0);
        for (int i = 0; i < indices.Count; i += 3)
            Face(first + indices[i], first + indices[i + 1], first + indices[i + 2]);
    }

    // ---------- Boîtes ----------

    public void Box(Vector3 min, Vector3 max, bool bottom = true)
    {
        Vector3 p000 = min, p111 = max;
        Vector3 p100 = new Vector3(max.x, min.y, min.z), p010 = new Vector3(min.x, max.y, min.z), p001 = new Vector3(min.x, min.y, max.z);
        Vector3 p110 = new Vector3(max.x, max.y, min.z), p101 = new Vector3(max.x, min.y, max.z), p011 = new Vector3(min.x, max.y, max.z);

        Quad(p000, p100, p110, p010);       // devant (-Z)
        Quad(p101, p001, p011, p111);       // derrière (+Z)
        Quad(p001, p000, p010, p011);       // gauche (-X)
        Quad(p100, p101, p111, p110);       // droite (+X)
        Quad(p010, p110, p111, p011);       // dessus
        if (bottom)
            Quad(p001, p101, p100, p000);   // dessous
    }

    /// <summary>Boîte donnée par son centre et sa taille.</summary>
    public void Cube(Vector3 center, Vector3 size, bool bottom = true)
    {
        Box(center - size * 0.5f, center + size * 0.5f, bottom);
    }

    /// <summary>Boîte aux arêtes rabotées : accroche la lumière, paraît moulée plutôt que découpée.</summary>
    /// <param name="trim">Matière des chanfreins (celle en cours par défaut).</param>
    public void SoftCube(Vector3 center, Vector3 size, float bevel, Matter? trim = null)
    {
        Vector3 h = size * 0.5f;
        Vector3 i = h - Vector3.one * bevel;
        Matter body = matter;

        using (At(center))
        {
            // Six faces en retrait
            Quad(new Vector3(-i.x, -i.y, -h.z), new Vector3(i.x, -i.y, -h.z), new Vector3(i.x, i.y, -h.z), new Vector3(-i.x, i.y, -h.z));
            Quad(new Vector3(i.x, -i.y, h.z), new Vector3(-i.x, -i.y, h.z), new Vector3(-i.x, i.y, h.z), new Vector3(i.x, i.y, h.z));
            Quad(new Vector3(-h.x, -i.y, i.z), new Vector3(-h.x, -i.y, -i.z), new Vector3(-h.x, i.y, -i.z), new Vector3(-h.x, i.y, i.z));
            Quad(new Vector3(h.x, -i.y, -i.z), new Vector3(h.x, -i.y, i.z), new Vector3(h.x, i.y, i.z), new Vector3(h.x, i.y, -i.z));
            Quad(new Vector3(-i.x, h.y, -i.z), new Vector3(i.x, h.y, -i.z), new Vector3(i.x, h.y, i.z), new Vector3(-i.x, h.y, i.z));
            Quad(new Vector3(-i.x, -h.y, i.z), new Vector3(i.x, -h.y, i.z), new Vector3(i.x, -h.y, -i.z), new Vector3(-i.x, -h.y, -i.z));

            matter = trim ?? body.WithEdges(false).With(Pattern.None);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int t = -1; t <= 1; t += 2)
                {
                    // Chanfreins le long de X, Y et Z (les coins sont fermés par de petits triangles).
                    Facet(new Vector3(-i.x, s * h.y, t * i.z), new Vector3(i.x, s * h.y, t * i.z), new Vector3(i.x, s * i.y, t * h.z), new Vector3(-i.x, s * i.y, t * h.z), new Vector3(0f, s, t));
                    Facet(new Vector3(s * h.x, -i.y, t * i.z), new Vector3(s * h.x, i.y, t * i.z), new Vector3(s * i.x, i.y, t * h.z), new Vector3(s * i.x, -i.y, t * h.z), new Vector3(s, 0f, t));
                    Facet(new Vector3(s * h.x, t * i.y, -i.z), new Vector3(s * h.x, t * i.y, i.z), new Vector3(s * i.x, t * h.y, i.z), new Vector3(s * i.x, t * h.y, -i.z), new Vector3(s, t, 0f));

                    for (int r = -1; r <= 1; r += 2)
                    {
                        Vector3 a = new Vector3(s * h.x, t * i.y, r * i.z), b = new Vector3(s * i.x, t * h.y, r * i.z), c = new Vector3(s * i.x, t * i.y, r * h.z);
                        if (Vector3.Dot(Vector3.Cross(c - a, b - a), new Vector3(s, t, r)) >= 0f)
                            Triangle(a, b, c);
                        else
                            Triangle(a, c, b);
                    }
                }
            }
        }

        matter = body;
    }

    /// <summary>Face dont on ne connaît pas l'ordre des coins : elle se tourne toute seule vers l'extérieur.</summary>
    public void Facet(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outside, int lit = -1)
    {
        if (Vector3.Dot(Vector3.Cross(d - a, b - a), outside) >= 0f)
            Quad(a, b, c, d, lit);
        else
            Quad(b, a, d, c, lit);
    }

    // ---------- Formes découpées ----------

    /// <summary>
    /// Polygone posé à plat (x, z), monté de y0 à y1. Coins dans le sens des aiguilles d'une montre vu de dessus, forme convexe.
    /// </summary>
    /// <param name="topScale">Taille du dessus par rapport au dessous (moins de 1 = pyramide coupée).</param>
    public void Prism(IList<Vector2> outline, float y0, float y1, float topScale = 1f, bool bottom = true, bool top = true)
    {
        int n = outline.Count;
        Vector3[] low = new Vector3[n], high = new Vector3[n];
        for (int i = 0; i < n; i++)
        {
            low[i] = new Vector3(outline[i].x, y0, outline[i].y);
            high[i] = new Vector3(outline[i].x * topScale, y1, outline[i].y * topScale);
        }

        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            Quad(low[j], low[i], high[i], high[j]);
        }

        if (top && topScale > 0.001f)
            Fan(high);
        if (bottom)
        {
            Array.Reverse(low);
            Fan(low);
        }
    }

    /// <summary>
    /// Plaque découpée selon un contour quelconque (x, y), face avant vers -Z. Sert aux silhouettes : guitare, médiator, éclair.
    /// Le contour se donne dans le sens des aiguilles d'une montre vu de face, il peut être creux.
    /// </summary>
    /// <param name="bevel">Largeur du bord raboté.</param>
    /// <param name="trim">Matière du bord raboté.</param>
    public void Plate(IList<Vector2> outline, float thickness, float bevel = 0f, Matter? trim = null)
    {
        Matter body = matter;
        Vector2[] outer = Clean(outline);
        int n = outer.Length;
        float z = thickness * 0.5f;
        float side = Mathf.Max(0.001f, z - bevel * 0.7f);

        // La tranche
        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            Quad(At3(outer[j], -side), At3(outer[j], side), At3(outer[i], side), At3(outer[i], -side), matter.edges && bevel <= 0f ? Left | Right : 0);
        }

        Vector2[] inner = outer;
        if (bevel > 0f)
        {
            inner = Inset(outer, bevel);
            matter = trim ?? body.WithEdges(false).With(Pattern.None);
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Quad(At3(outer[j], -side), At3(outer[i], -side), At3(inner[i], -z), At3(inner[j], -z), 0);
                Quad(At3(outer[i], side), At3(outer[j], side), At3(inner[j], z), At3(inner[i], z), 0);
            }
            matter = body;
        }

        // Liseré : une bande le long du contour, pour que l'arête néon suive la découpe sans se casser.
        Vector2[] flat = inner;
        if (body.edges)
        {
            float width = Mathf.Min(0.35f, SmallestHalfWidth(inner) * 0.5f);
            flat = Inset(inner, width);
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Quad(At3(inner[j], -z), At3(inner[i], -z), At3(flat[i], -z), At3(flat[j], -z), Bottom);
                Quad(At3(inner[i], z), At3(inner[j], z), At3(flat[j], z), At3(flat[i], z), Bottom);
            }
        }

        List<int> cut = Triangulate(flat);
        for (int i = 0; i < cut.Count; i += 3)
        {
            Triangle(At3(flat[cut[i]], -z), At3(flat[cut[i + 2]], -z), At3(flat[cut[i + 1]], -z), 0);
            Triangle(At3(flat[cut[i]], z), At3(flat[cut[i + 1]], z), At3(flat[cut[i + 2]], z), 0);
        }
    }

    static Vector3 At3(Vector2 p, float z)
    {
        return new Vector3(p.x, p.y, z);
    }

    static float SignedArea(IList<Vector2> p)
    {
        float area = 0f;
        for (int i = 0; i < p.Count; i++)
        {
            Vector2 a = p[i], b = p[(i + 1) % p.Count];
            area += a.x * b.y - b.x * a.y;
        }

        return area * 0.5f;
    }

    // Retire les points en double et remet le contour dans le bon sens.
    static Vector2[] Clean(IList<Vector2> outline)
    {
        List<Vector2> points = new List<Vector2>();
        foreach (Vector2 p in outline)
        {
            if (points.Count == 0 || (points[points.Count - 1] - p).sqrMagnitude > 1e-6f)
                points.Add(p);
        }

        if (points.Count > 1 && (points[0] - points[points.Count - 1]).sqrMagnitude < 1e-6f)
            points.RemoveAt(points.Count - 1);
        if (SignedArea(points) > 0f)
            points.Reverse();
        return points.ToArray();
    }

    static float SmallestHalfWidth(IList<Vector2> p)
    {
        Vector2 min = p[0], max = p[0];
        foreach (Vector2 q in p)
        {
            min = Vector2.Min(min, q);
            max = Vector2.Max(max, q);
        }

        return Mathf.Min(max.x - min.x, max.y - min.y) * 0.5f;
    }

    /// <summary>Rétrécit un contour (sens des aiguilles d'une montre) d'une largeur constante.</summary>
    public static Vector2[] Inset(IList<Vector2> outline, float width)
    {
        int n = outline.Count;
        Vector2[] result = new Vector2[n];
        for (int i = 0; i < n; i++)
        {
            Vector2 before = (outline[i] - outline[(i + n - 1) % n]).normalized;
            Vector2 after = (outline[(i + 1) % n] - outline[i]).normalized;
            // Vers l'intérieur : à droite quand on suit le contour.
            Vector2 n1 = new Vector2(before.y, -before.x), n2 = new Vector2(after.y, -after.x);
            Vector2 middle = n1 + n2;
            float length = middle.sqrMagnitude;
            // Coin très pointu : on limite l'avancée pour ne pas traverser la forme.
            float reach = length > 0.02f ? Mathf.Min(2f / length, 3f) : 1f;
            result[i] = outline[i] + middle * (reach * width);
        }

        return result;
    }

    /// <summary>Découpe un contour en triangles (indices, dans le sens des aiguilles d'une montre).</summary>
    public static List<int> Triangulate(IList<Vector2> p)
    {
        List<int> result = new List<int>();
        List<int> left = new List<int>();
        for (int i = 0; i < p.Count; i++)
            left.Add(i);

        int guard = p.Count * p.Count + 10;
        while (left.Count > 3 && guard-- > 0)
        {
            bool found = false;
            for (int i = 0; i < left.Count; i++)
            {
                int ia = left[(i + left.Count - 1) % left.Count], ib = left[i], ic = left[(i + 1) % left.Count];
                Vector2 a = p[ia], b = p[ib], c = p[ic];
                if (Cross(b - a, c - a) >= -1e-7f)
                    continue;   // creux ou plat

                bool free = true;
                foreach (int k in left)
                {
                    if (k == ia || k == ib || k == ic)
                        continue;
                    Vector2 q = p[k];
                    if (Cross(b - a, q - a) <= 0f && Cross(c - b, q - b) <= 0f && Cross(a - c, q - c) <= 0f)
                    {
                        free = false;
                        break;
                    }
                }

                if (!free)
                    continue;

                result.Add(ia);
                result.Add(ib);
                result.Add(ic);
                left.RemoveAt(i);
                found = true;
                break;
            }

            // Contour qui se croise : on retire un point plutôt que de tourner en rond.
            if (!found)
                left.RemoveAt(left.Count - 1);
        }

        if (left.Count == 3)
            result.AddRange(left);
        return result;
    }

    static float Cross(Vector2 a, Vector2 b)
    {
        return a.x * b.y - a.y * b.x;
    }

    // ---------- Formes rondes ----------

    /// <summary>Fait tourner un profil (rayon, hauteur) autour de l'axe Y, du bas vers le haut pour une surface tournée vers l'extérieur.</summary>
    /// <param name="hardAngle">Au-delà de cet angle, une cassure du profil reste une arête vive.</param>
    public void Lathe(IList<Vector2> profile, int sides = 24, float hardAngle = 35f)
    {
        int n = profile.Count;
        Vector2[] segment = new Vector2[Mathf.Max(0, n - 1)];
        for (int i = 0; i < n - 1; i++)
        {
            Vector2 d = (profile[i + 1] - profile[i]).normalized;
            segment[i] = new Vector2(d.y, -d.x);
        }

        float hard = Mathf.Cos(hardAngle * Mathf.Deg2Rad);
        for (int i = 0; i < n - 1; i++)
        {
            Vector2 n0 = segment[i], n1 = segment[i];
            if (i > 0 && Vector2.Dot(segment[i - 1], segment[i]) > hard)
                n0 = (segment[i - 1] + segment[i]).normalized;
            if (i < n - 2 && Vector2.Dot(segment[i + 1], segment[i]) > hard)
                n1 = (segment[i + 1] + segment[i]).normalized;

            Vector2 p0 = profile[i], p1 = profile[i + 1];
            for (int s = 0; s < sides; s++)
            {
                float a = Mathf.PI * 2f * s / sides, b = Mathf.PI * 2f * (s + 1) / sides;
                Vector3 da = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)), db = new Vector3(Mathf.Sin(b), 0f, Mathf.Cos(b));

                SmoothQuad(
                    db * p0.x + Vector3.up * p0.y, da * p0.x + Vector3.up * p0.y,
                    da * p1.x + Vector3.up * p1.y, db * p1.x + Vector3.up * p1.y,
                    db * n0.x + Vector3.up * n0.y, da * n0.x + Vector3.up * n0.y,
                    da * n1.x + Vector3.up * n1.y, db * n1.x + Vector3.up * n1.y, 0);
            }
        }
    }

    /// <summary>Cylindre (ou cône coupé) entre deux points, bouts fermés.</summary>
    public void Rod(Vector3 from, Vector3 to, float radius, int sides = 12, float endRadius = -1f, bool caps = true)
    {
        if (endRadius < 0f)
            endRadius = radius;
        Vector3 axis = (to - from).normalized;
        Vector3 side = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
        Vector3 other = Vector3.Cross(axis, side);

        float length = (to - from).magnitude;
        // Un cône a des normales inclinées.
        float tilt = length > 0.0001f ? (radius - endRadius) / length : 0f;

        Vector3[] first = new Vector3[sides], last = new Vector3[sides];
        for (int s = 0; s < sides; s++)
        {
            float a = Mathf.PI * 2f * s / sides, b = Mathf.PI * 2f * (s + 1) / sides;
            Vector3 da = side * Mathf.Cos(a) + other * Mathf.Sin(a), db = side * Mathf.Cos(b) + other * Mathf.Sin(b);
            Vector3 na = (da + axis * tilt).normalized, nb = (db + axis * tilt).normalized;
            SmoothQuad(from + db * radius, from + da * radius, to + da * endRadius, to + db * endRadius, nb, na, na, nb, 0);
            first[sides - 1 - s] = from + da * radius;
            last[s] = to + da * endRadius;
        }

        if (!caps)
            return;
        if (radius > 0.001f)
            Fan(first, 0);
        if (endRadius > 0.001f)
            Fan(last, 0);
    }

    /// <summary>Tube qui suit un chemin : néons, cordes, câbles.</summary>
    public void Tube(IList<Vector3> path, float radius, int sides = 8, bool closed = false)
    {
        int n = path.Count;
        if (n < 2)
            return;

        Vector3 previous = Vector3.zero;
        Vector3[][] rings = new Vector3[n][];
        Vector3[][] outs = new Vector3[n][];
        for (int i = 0; i < n; i++)
        {
            Vector3 before = path[closed ? (i + n - 1) % n : Mathf.Max(0, i - 1)];
            Vector3 after = path[closed ? (i + 1) % n : Mathf.Min(n - 1, i + 1)];
            Vector3 tangentIn = (path[i] - before).normalized, tangentOut = (after - path[i]).normalized;
            Vector3 tangent = (tangentIn + tangentOut).normalized;

            // On garde la même orientation d'un anneau à l'autre pour que le tube ne vrille pas.
            Vector3 side = i == 0 ? Vector3.Cross(tangent, Mathf.Abs(tangent.y) > 0.9f ? Vector3.right : Vector3.up) : Vector3.ProjectOnPlane(previous, tangent);
            side = side.normalized;
            previous = side;
            Vector3 other = Vector3.Cross(tangent, side);

            // Dans un coude, l'anneau s'élargit pour que le tube garde son épaisseur.
            float cos = Mathf.Sqrt(Mathf.Clamp01((1f + Vector3.Dot(tangentIn, tangentOut)) * 0.5f));
            Vector3 bend = Vector3.ProjectOnPlane(tangentOut - tangentIn, tangent).normalized;
            float widen = tangentIn.sqrMagnitude > 0.5f && tangentOut.sqrMagnitude > 0.5f ? 1f / Mathf.Max(0.5f, cos) : 1f;

            rings[i] = new Vector3[sides];
            outs[i] = new Vector3[sides];
            for (int s = 0; s < sides; s++)
            {
                float a = Mathf.PI * 2f * s / sides;
                Vector3 d = side * Mathf.Cos(a) + other * Mathf.Sin(a);
                outs[i][s] = d;
                rings[i][s] = path[i] + (d + bend * (Vector3.Dot(d, bend) * (widen - 1f))) * radius;
            }
        }

        int count = closed ? n : n - 1;
        for (int i = 0; i < count; i++)
        {
            int j = (i + 1) % n;
            // Boucle fermée : le dernier anneau peut avoir tourné par rapport au premier.
            int shift = closed && j == 0 ? Shift(rings[i], rings[0]) : 0;
            for (int s = 0; s < sides; s++)
            {
                int t = (s + 1) % sides, s2 = (s + shift) % sides, t2 = (t + shift) % sides;
                SmoothQuad(rings[i][t], rings[i][s], rings[j][s2], rings[j][t2], outs[i][t], outs[i][s], outs[j][s2], outs[j][t2], 0);
            }
        }

        if (closed)
            return;
        Array.Reverse(rings[0]);
        Fan(rings[0], 0);
        Fan(rings[n - 1], 0);
    }

    static int Shift(Vector3[] a, Vector3[] b)
    {
        int best = 0;
        for (int s = 1; s < b.Length; s++)
        {
            if ((b[s] - a[0]).sqrMagnitude < (b[best] - a[0]).sqrMagnitude)
                best = s;
        }

        return best;
    }

    /// <summary>Anneau de rayon donné autour d'un axe.</summary>
    public void Ring(Vector3 center, Vector3 axis, float radius, float thickness, int sides = 32, int tubeSides = 8)
    {
        axis = axis.normalized;
        Vector3 side = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
        Vector3 other = Vector3.Cross(axis, side);
        Vector3[] path = new Vector3[sides];
        for (int i = 0; i < sides; i++)
        {
            float a = Mathf.PI * 2f * i / sides;
            path[i] = center + (side * Mathf.Cos(a) + other * Mathf.Sin(a)) * radius;
        }

        Tube(path, thickness, tubeSides, true);
    }

    public void Sphere(Vector3 center, float radius, int sides = 16, int rings = 10)
    {
        Vector2[] profile = new Vector2[rings + 1];
        for (int i = 0; i <= rings; i++)
        {
            float a = Mathf.PI * i / rings;
            profile[i] = new Vector2(Mathf.Sin(a) * radius, -Mathf.Cos(a) * radius);
        }

        using (At(center))
            Lathe(profile, sides, 180f);
    }

    /// <summary>Contour d'un polygone régulier, dans le sens des aiguilles d'une montre.</summary>
    public static Vector2[] Regular(int sides, float radius, float startDegrees = 0f)
    {
        Vector2[] corners = new Vector2[sides];
        for (int i = 0; i < sides; i++)
        {
            float a = (startDegrees + 360f * i / sides) * Mathf.Deg2Rad;
            corners[i] = new Vector2(Mathf.Sin(a) * radius, Mathf.Cos(a) * radius);
        }

        return corners;
    }

    // ---------- Résultat ----------

    public Mesh ToMesh(string name)
    {
        Mesh mesh = new Mesh { name = name };
        Fill(mesh);
        return mesh;
    }

    /// <summary>Remplace le contenu d'un mesh existant (rien n'est créé : pas de fuite quand on reconstruit souvent).</summary>
    public void Fill(Mesh mesh)
    {
        mesh.Clear();
        mesh.indexFormat = positions.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
        mesh.SetVertices(positions);
        mesh.SetNormals(normals);
        mesh.SetColors(matters);
        mesh.SetUVs(0, faces);
        mesh.SetUVs(1, sidesU);
        mesh.SetUVs(2, sidesV);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
    }
}
