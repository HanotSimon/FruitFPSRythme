using UnityEngine;

/// <summary>
/// La chaîne de la tronçonneuse : des maillons qui font vraiment le tour du guide, dents dehors.
/// Un maillon sur trois est en néon. Le tracé est un ovale : deux lignes droites et deux demi-cercles.
/// </summary>
public class SawChain
{
    const int Links = 36;               // multiple de trois, pour que le motif se referme

    /// <summary>Un groupe de maillons identiques, réunis dans un seul maillage.</summary>
    class Strand
    {
        public Mesh mesh;
        public int[] places;            // rang de chaque maillon sur la chaîne
        public Vector3[] shape;         // un maillon à plat : x = côté, y = vers l'extérieur, z = sens de marche
        public Vector3[] shapeNormals;
        public Vector3[] vertices;
        public Vector3[] normals;
    }

    readonly float back;
    readonly float front;
    readonly float radius;
    readonly Strand steel;
    readonly Strand neon;

    public Mesh SteelMesh => steel.mesh;
    public Mesh NeonMesh => neon.mesh;

    /// <summary>Longueur du tour complet, en mètres.</summary>
    public float Length { get; }

    /// <param name="back">Position (z) du centre de l'arrondi arrière.</param>
    /// <param name="front">Position (z) du centre de l'arrondi avant.</param>
    /// <param name="radius">Rayon des arrondis, donc demi-hauteur de l'ovale.</param>
    public SawChain(float back, float front, float radius)
    {
        this.back = back;
        this.front = front;
        this.radius = radius;
        Length = 2f * (front - back) + 2f * Mathf.PI * radius;

        MeshSketch plain = new MeshSketch();
        plain.Box(new Vector3(0f, 0.001f, 0f), new Vector3(0.016f, 0.014f, 0.046f));
        plain.Extrude(Tooth(0.018f), 0.012f);

        MeshSketch cutter = new MeshSketch();
        cutter.Box(new Vector3(0f, 0.001f, 0f), new Vector3(0.017f, 0.014f, 0.046f));
        cutter.Extrude(Tooth(0.03f), 0.015f);

        steel = CreateStrand("Chaîne : acier", plain, false);
        neon = CreateStrand("Chaîne : néon", cutter, true);
        Turn(0f);
    }

    // Une dent couchée vers l'avant, qui mord dans le sens de la marche.
    static Vector2[] Tooth(float height)
    {
        return new[]
        {
            new Vector2(-0.02f, 0.006f), new Vector2(0.016f, 0.006f), new Vector2(0.024f, height), new Vector2(0.004f, height * 0.72f)
        };
    }

    static Strand CreateStrand(string name, MeshSketch link, bool isNeon)
    {
        Strand strand = new Strand
        {
            shape = link.Vertices.ToArray(),
            shapeNormals = link.Normals.ToArray(),
            places = new int[isNeon ? Links / 3 : Links - Links / 3]
        };

        for (int i = 0, place = 0; i < Links; i++)
            if (i % 3 == 0 == isNeon)
                strand.places[place++] = i;

        int size = strand.shape.Length;
        strand.vertices = new Vector3[size * strand.places.Length];
        strand.normals = new Vector3[strand.vertices.Length];

        int[] triangles = new int[link.Triangles.Count * strand.places.Length];
        for (int i = 0; i < triangles.Length; i++)
            triangles[i] = link.Triangles[i % link.Triangles.Count] + i / link.Triangles.Count * size;

        strand.mesh = new Mesh { name = name };
        strand.mesh.MarkDynamic();
        strand.mesh.SetVertices(strand.vertices);
        strand.mesh.SetTriangles(triangles, 0);
        return strand;
    }

    /// <summary>Place les maillons après « distance » mètres de défilement.</summary>
    public void Turn(float distance)
    {
        Turn(steel, distance);
        Turn(neon, distance);
    }

    void Turn(Strand strand, float distance)
    {
        int size = strand.shape.Length;
        for (int i = 0; i < strand.places.Length; i++)
        {
            At(distance + strand.places[i] * Length / Links, out Vector3 point, out Vector3 along, out Vector3 outward);

            for (int v = 0; v < size; v++)
            {
                Vector3 p = strand.shape[v], n = strand.shapeNormals[v];
                strand.vertices[i * size + v] = new Vector3(p.x, point.y + outward.y * p.y + along.y * p.z, point.z + outward.z * p.y + along.z * p.z);
                strand.normals[i * size + v] = new Vector3(n.x, outward.y * n.y + along.y * n.z, outward.z * n.y + along.z * n.z);
            }
        }

        strand.mesh.SetVertices(strand.vertices);
        strand.mesh.SetNormals(strand.normals);
        strand.mesh.bounds = new Bounds(new Vector3(0f, 0f, (back + front) * 0.5f), new Vector3(0.1f, radius * 2f + 0.1f, front - back + radius * 2f + 0.1f));
    }

    /// <summary>Un point du tour : il avance sur le dessus, plonge au bout du guide et revient par le dessous.</summary>
    public void At(float distance, out Vector3 point, out Vector3 along, out Vector3 outward)
    {
        float straight = front - back;
        float bend = Mathf.PI * radius;
        distance = Mathf.Repeat(distance, Length);

        if (distance < straight)
        {
            point = new Vector3(0f, radius, back + distance);
            along = Vector3.forward;
            outward = Vector3.up;
            return;
        }

        distance -= straight;
        if (distance < bend)
        {
            Bend(front, distance / radius, out point, out along, out outward);
            return;
        }

        distance -= bend;
        if (distance < straight)
        {
            point = new Vector3(0f, -radius, front - distance);
            along = Vector3.back;
            outward = Vector3.down;
            return;
        }

        Bend(back, Mathf.PI + (distance - straight) / radius, out point, out along, out outward);
    }

    void Bend(float center, float angle, out Vector3 point, out Vector3 along, out Vector3 outward)
    {
        float sin = Mathf.Sin(angle), cos = Mathf.Cos(angle);
        outward = new Vector3(0f, cos, sin);
        along = new Vector3(0f, -sin, cos);
        point = new Vector3(0f, 0f, center) + outward * radius;
    }
}
