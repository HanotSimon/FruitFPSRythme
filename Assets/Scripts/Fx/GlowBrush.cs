using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Le pinceau des effets : traits, rubans, disques, anneaux et pointes de lumière.
///
/// Tout finit dans un seul maillage, redessiné à chaque image : un seul appel de rendu pour tous les effets du jeu,
/// et aucune allocation. Le dégradé (cœur blanc, halo coloré) est fait par le shader « PulpRiff/Glow ».
/// Les couleurs attendues sont des lumières : voir <see cref="Light"/>.
/// </summary>
public class GlowBrush
{
    const int MaxVertices = 16000;
    const float MinPixels = 1.6f;       // un trait plus fin que ça scintille

    struct Vertex
    {
        public Vector3 position;
        public Color light;
        public Vector4 uv;              // place dans la forme × diviseur (x, y), marque du pinceau, diviseur
        public Vector4 style;           // cœur blanc, cache le décor, fondu contre le décor, fondu devant la caméra
        public Vector2 grain;           // quantité de bruit, graine
    }

    static readonly VertexAttributeDescriptor[] Layout =
    {
        new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
        new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.Float32, 4),
        new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4),
        new VertexAttributeDescriptor(VertexAttribute.TexCoord2, VertexAttributeFormat.Float32, 4),
        new VertexAttributeDescriptor(VertexAttribute.TexCoord3, VertexAttributeFormat.Float32, 2),
    };

    readonly Vertex[] vertices = new Vertex[MaxVertices];
    readonly ushort[] indices = new ushort[MaxVertices * 3];
    int vertexCount;
    int indexCount;

    Vector3 eye;
    Vector3 eyeUp;
    Vector3 eyeRight;
    float meterPerPixel;                // taille d'un pixel vu à un mètre

    Vector4 style;
    Vector2 grain;

    /// <summary>Position de la caméra qui regarde les effets.</summary>
    public Vector3 Eye => eye;

    // ---------- Couleurs ----------

    /// <summary>Transforme une couleur de la palette en lumière. Au-delà de 1, l'intensité déborde en halo (bloom).</summary>
    public static Color Light(Color color, float intensity = 1f)
    {
        float peak = Mathf.Max(1f, color.maxColorComponent);
        float force = peak * intensity;
        return new Color(
            Mathf.GammaToLinearSpace(color.r / peak) * force,
            Mathf.GammaToLinearSpace(color.g / peak) * force,
            Mathf.GammaToLinearSpace(color.b / peak) * force,
            color.a);
    }

    /// <summary>La même lumière, plus ou moins visible (0 à 1).</summary>
    public static Color Fade(Color light, float visibility)
    {
        light.a *= Mathf.Clamp01(visibility);
        return light;
    }

    // ---------- Une image ----------

    /// <summary>Repart d'une feuille blanche, vue par cette caméra.</summary>
    public void Begin(Vector3 cameraPosition, Quaternion cameraRotation, float fieldOfView, float screenHeight)
    {
        vertexCount = indexCount = 0;
        eye = cameraPosition;
        eyeUp = cameraRotation * Vector3.up;
        eyeRight = cameraRotation * Vector3.right;
        meterPerPixel = 2f * Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Max(1f, screenHeight);
        Style(0.3f, 0.5f);
    }

    /// <summary>Prépare un maillage à recevoir le dessin. À appeler une seule fois.</summary>
    public static void Prepare(Mesh mesh)
    {
        mesh.MarkDynamic();
        mesh.SetVertexBufferParams(MaxVertices, Layout);
        mesh.SetIndexBufferParams(MaxVertices * 3, IndexFormat.UInt16);
        // Les effets sont partout : le maillage ne doit jamais être caché parce que son centre est hors champ.
        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 100000f);
    }

    /// <summary>Envoie tout ce qui a été dessiné depuis Begin à la carte graphique.</summary>
    public void Upload(Mesh mesh)
    {
        const MeshUpdateFlags quick = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices
            | MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds;

        if (vertexCount > 0)
        {
            mesh.SetVertexBufferData(vertices, 0, 0, vertexCount, 0, quick);
            mesh.SetIndexBufferData(indices, 0, 0, indexCount, quick);
        }

        mesh.subMeshCount = 1;
        mesh.SetSubMesh(0, new SubMeshDescriptor(0, indexCount), quick);
    }

    // ---------- Allure ----------

    /// <summary>Règle l'allure des traits suivants (et arrête le grain).</summary>
    /// <param name="core">Largeur du cœur blanc, de 0 (halo seul) à 1.</param>
    /// <param name="occlusion">De 0 (lumière pure) à 1 (cache le décor : reste lisible devant un mur blanc).</param>
    /// <param name="soft">Fondu contre le décor, en mètres : évite la coupure nette d'un disque dans le sol.</param>
    /// <param name="near">Fondu devant la caméra, en mètres : un effet collé au nez ne bouche pas la vue.</param>
    public void Style(float core, float occlusion, float soft = 0f, float near = 0.4f)
    {
        style = new Vector4(core, occlusion, soft, near);
        grain = Vector2.zero;
    }

    /// <summary>Bords rongés par du bruit (flammes, fumée) pour les formes suivantes, jusqu'au prochain Style.</summary>
    public void Grain(float amount, float seed)
    {
        grain = new Vector2(amount, seed);
    }

    // ---------- Formes ----------

    /// <summary>Disque face à la caméra.</summary>
    /// <param name="stretch">Allongement vertical (dans l'axe donné par l'angle).</param>
    public void Disc(Vector3 center, float radius, Color light, float angle = 0f, float stretch = 1f)
    {
        Thicken(center, ref radius, ref light, 1f);
        Facing(center, out Vector3 x, out Vector3 y);

        if (angle != 0f)
        {
            float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
            Vector3 turned = x * cos + y * sin;
            y = y * cos - x * sin;
            x = turned;
        }

        Quad(center, x * radius, y * (radius * stretch), light);
    }

    /// <summary>Volute étirée dans une direction du monde (flamme) : comme un disque, mais couchée dans son élan.</summary>
    public void Lick(Vector3 center, Vector3 direction, float radius, float stretch, Color light)
    {
        Thicken(center, ref radius, ref light, 1f);
        Vector3 x = Side(center, direction);
        Vector3 y = Vector3.Cross(eye - center, x).normalized;
        Quad(center, x * radius, y * (radius * stretch), light);
    }

    /// <summary>Disque posé à plat (lueur au sol).</summary>
    public void FlatDisc(Vector3 center, Vector3 normal, float radius, Color light)
    {
        Basis(normal, out Vector3 u, out Vector3 v);
        Quad(center, u * radius, v * radius, light);
    }

    /// <summary>Trait aux bouts ronds, dont la largeur et la lumière peuvent changer d'un bout à l'autre.</summary>
    public void Line(Vector3 from, Vector3 to, float widthFrom, float widthTo, Color lightFrom, Color lightTo)
    {
        Vector3 along = to - from;
        float length = along.magnitude;
        if (length < 1e-4f || !Reserve(4, 8))
            return;

        along /= length;
        float halfFrom = widthFrom * 0.5f, halfTo = widthTo * 0.5f;
        Thicken(from, ref halfFrom, ref lightFrom);
        Thicken(to, ref halfTo, ref lightTo);
        Vector3 sideFrom = Side(from, along), sideTo = Side(to, along);

        // Le diviseur suit la largeur : sans lui, le dégradé d'un trait effilé se plie le long de la diagonale.
        float widest = Mathf.Max(1e-5f, Mathf.Max(halfFrom, halfTo));
        float qFrom = Mathf.Max(0.002f, halfFrom / widest), qTo = Mathf.Max(0.002f, halfTo / widest);

        Section(from - along * halfFrom, sideFrom * halfFrom, -1f, qFrom, lightFrom);
        Section(from, sideFrom * halfFrom, 0f, qFrom, lightFrom);
        Section(to, sideTo * halfTo, 0f, qTo, lightTo);
        Section(to + along * halfTo, sideTo * halfTo, 1f, qTo, lightTo);
    }

    /// <summary>Pointe effilée : fine au départ, ventrue, puis piquante au bout.</summary>
    /// <param name="belly">Où se trouve la partie la plus large, de 0 (départ) à 1 (bout).</param>
    public void Spike(Vector3 from, Vector3 to, float width, Color light, float belly = 0.25f)
    {
        Vector3 along = to - from;
        float length = along.magnitude;
        if (length < 1e-4f || !Reserve(3, 6))
            return;

        along /= length;
        float half = width * 0.5f;
        Vector3 middle = Vector3.LerpUnclamped(from, to, belly);
        Thicken(middle, ref half, ref light);
        Vector3 side = Side(middle, along);

        Section(from, side * (half * 0.12f), 0f, 0.12f, light);
        Section(middle, side * half, 0f, 1f, light);
        Section(to, side * (half * 0.01f), 0f, 0.01f, light);
    }

    /// <summary>Ruban qui suit une suite de points (éclairs), effilé du début à la fin.</summary>
    /// <param name="maxAngle">Largeur maximum rapportée à la distance : 0,1 = 10 cm à un mètre. Évite un pâté tout près de la caméra.</param>
    public void Ribbon(Vector3[] points, int count, float widthStart, float widthEnd, Color lightStart, Color lightEnd, float maxAngle = 10f)
    {
        int last = count - 1;
        int sections = count;
        if (count < 2 || !Reserve(sections + 2, (sections + 2) * 2))
            return;

        Vector3 along = (points[1] - points[0]).normalized;

        for (int s = 0; s < sections; s++)
        {
            float t = (float)s / last;
            Vector3 point = points[s];
            Color light = Color.LerpUnclamped(lightStart, lightEnd, t);
            float half = Limit(point, Mathf.Lerp(widthStart, widthEnd, t), maxAngle) * 0.5f;
            Thicken(point, ref half, ref light);

            // Dans un coude, le ruban prend la direction moyenne et s'élargit un peu pour garder son épaisseur.
            Vector3 next = s < last ? (points[s + 1] - point).normalized : along;
            Vector3 mean = along + next;
            float bend = mean.magnitude * 0.5f;
            Vector3 side = Side(point, bend > 0.1f ? mean / (bend * 2f) : next) / Mathf.Max(0.6f, bend);

            if (s == 0)
                Section(point - next * half, side * half, -1f, 1f, light);
            Section(point, side * half, 0f, 1f, light);
            if (s == sections - 1)
                Section(point + next * half, side * half, 1f, 1f, light);

            along = next;
        }
    }

    /// <summary>Anneau de néon : comme un tube, il garde la même épaisseur vu sous n'importe quel angle.</summary>
    /// <param name="spikes">Hauteur moyenne des dents, par rapport au rayon (0 = rond parfait). Elles sont inégales, comme une onde sonore.</param>
    /// <param name="teeth">Nombre de dents ; prendre deux « segments » par dent.</param>
    public void Ring(Vector3 center, Vector3 normal, float radius, float width, Color light, int segments = 48,
        float spikes = 0f, int teeth = 0, float turn = 0f)
    {
        if (radius <= 0f || !Reserve(segments + 1, (segments + 1) * 2))
            return;

        Basis(normal, out Vector3 u, out Vector3 v);
        float half = width * 0.5f;

        for (int i = 0; i <= segments; i++)
        {
            float angle = (float)i / segments * Mathf.PI * 2f;
            float r = radius;
            if (spikes != 0f)
            {
                float tooth = (float)(i % segments) / segments * teeth;
                float uneven = Mathf.Repeat(Mathf.Floor(tooth) * 0.618f + turn, 1f);
                r *= 1f + spikes * (0.25f + 1.9f * uneven * uneven) * (Mathf.PingPong(tooth * 2f, 1f) * 2f - 0.6f);
            }

            float cos = Mathf.Cos(angle + turn), sin = Mathf.Sin(angle + turn);
            Vector3 outward = u * cos + v * sin;
            Vector3 point = center + outward * r;
            Vector3 along = v * cos - u * sin;

            Color pointLight = light;
            float pointHalf = half;
            Thicken(point, ref pointHalf, ref pointLight);

            Vector3 side = Vector3.Cross(along, eye - point);
            float size = side.magnitude;
            side = size > 1e-4f ? side / size : outward;
            if (Vector3.Dot(side, outward) < 0f && Mathf.Abs(Vector3.Dot(side, outward)) > 0.02f)
                side = -side;       // toujours du même côté, sinon le ruban se croise

            Section(point, side * pointHalf, 0f, 1f, pointLight);
        }
    }

    /// <summary>Voile à plat entre deux cercles, vif au bord extérieur et qui s'éteint vers l'intérieur (traîne d'une onde).</summary>
    public void Wash(Vector3 center, Vector3 normal, float innerRadius, float outerRadius, Color light, int segments = 48)
    {
        if (outerRadius <= innerRadius || !Reserve(segments + 1, (segments + 1) * 2))
            return;

        Basis(normal, out Vector3 u, out Vector3 v);

        for (int i = 0; i <= segments; i++)
        {
            float angle = (float)i / segments * Mathf.PI * 2f;
            Vector3 outward = u * Mathf.Cos(angle) + v * Mathf.Sin(angle);
            Add(center + outward * innerRadius, -1f, 0f, 1f, light);
            Add(center + outward * outerRadius, 0f, 0f, 1f, light);
        }
    }

    // ---------- Cuisine ----------

    // Vérifie qu'il reste de la place, et relie d'avance les « sections » (paires de sommets) à venir en une bande.
    // Feuille pleine : la forme n'est pas dessinée, ça vaut mieux qu'une erreur en plein combat.
    bool Reserve(int sections, int count)
    {
        if (vertexCount + count > MaxVertices || indexCount + (sections - 1) * 6 > indices.Length)
            return false;

        for (int i = 0; i < sections - 1; i++)
        {
            int a = vertexCount + i * 2;
            indices[indexCount++] = (ushort)a;
            indices[indexCount++] = (ushort)(a + 1);
            indices[indexCount++] = (ushort)(a + 2);
            indices[indexCount++] = (ushort)(a + 2);
            indices[indexCount++] = (ushort)(a + 1);
            indices[indexCount++] = (ushort)(a + 3);
        }

        return true;
    }

    void Quad(Vector3 center, Vector3 x, Vector3 y, Color light)
    {
        if (!Reserve(2, 4))
            return;

        Add(center - x - y, -1f, -1f, 1f, light);
        Add(center + x - y, 1f, -1f, 1f, light);
        Add(center - x + y, -1f, 1f, 1f, light);
        Add(center + x + y, 1f, 1f, 1f, light);
    }

    void Section(Vector3 point, Vector3 halfSide, float alongShape, float q, Color light)
    {
        Add(point - halfSide, -1f, alongShape, q, light);
        Add(point + halfSide, 1f, alongShape, q, light);
    }

    void Add(Vector3 position, float x, float y, float q, Color light)
    {
        ref Vertex vertex = ref vertices[vertexCount++];
        vertex.position = position;
        vertex.light = light;
        vertex.uv = new Vector4(x * q, y * q, 1f, q);
        vertex.style = style;
        vertex.grain = grain;
    }

    // Un trait plus fin qu'un pixel et demi clignote quand on bouge : on l'élargit, et on baisse sa lumière d'autant.
    void Thicken(Vector3 point, ref float half, ref Color light, float pixels = MinPixels)
    {
        float minimum = (point - eye).magnitude * meterPerPixel * pixels;
        if (half >= minimum || minimum <= 0f)
            return;

        light.a *= Mathf.Max(0.35f, half / minimum);
        half = minimum;
    }

    /// <summary>Taille réduite près de la caméra : « maxAngle » mètres au plus, à un mètre de distance.</summary>
    public float Limit(Vector3 point, float size, float maxAngle)
    {
        return Mathf.Min(size, (point - eye).magnitude * maxAngle);
    }

    // Le côté d'un trait, vu par la caméra.
    Vector3 Side(Vector3 point, Vector3 along)
    {
        Vector3 side = Vector3.Cross(along, eye - point);
        float size = side.magnitude;
        return size > 1e-5f ? side / size : eyeRight;
    }

    void Facing(Vector3 point, out Vector3 x, out Vector3 y)
    {
        Vector3 toEye = eye - point;
        x = Vector3.Cross(eyeUp, toEye);
        float size = x.magnitude;
        x = size > 1e-5f ? x / size : eyeRight;
        y = Vector3.Cross(toEye, x).normalized;
    }

    static void Basis(Vector3 normal, out Vector3 u, out Vector3 v)
    {
        normal = normal.sqrMagnitude > 1e-8f ? normal.normalized : Vector3.up;
        u = Vector3.Cross(normal, Mathf.Abs(normal.y) < 0.95f ? Vector3.up : Vector3.forward).normalized;
        v = Vector3.Cross(normal, u);
    }
}
