using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Le crayon de l'affichage en jeu : cercles, jauges, icônes et cadres sont tous dessinés avec lui.
/// Un trait = un cœur net aux bords lissés, un halo de la même couleur, et une ombre qui le détache du décor
/// même devant un mur blanc.
///
/// Mode d'emploi : poser le repère (<see cref="Place"/>), régler <see cref="Alpha"/>, <see cref="Glow"/> et
/// <see cref="Shadow"/>, puis dessiner. Distances en px d'un écran 1920×1080, angles en degrés (0 = à droite,
/// 90 = en haut).
/// </summary>
public class NeonPen
{
    const int MaxPoints = 200;
    static readonly Color ShadowColor = new Color(0.03f, 0.015f, 0.06f);

    /// <summary>Opacité de tout ce qui est dessiné ensuite.</summary>
    public float Alpha = 1f;

    VertexHelper mesh;

    // La ligne en cours : ses points et, en chacun, la perpendiculaire (vers l'extérieur d'un cercle).
    readonly Vector2[] points = new Vector2[MaxPoints];
    readonly Vector2[] normals = new Vector2[MaxPoints];
    int count;

    // Le repère du dessin.
    Vector2 origin;
    float cos = 1f;
    float sin;
    float scale = 1f;

    float screenPixel = 1f;     // largeur d'un vrai pixel de l'écran
    float pixel = 1f;           // la même, dans le repère du dessin

    float glowSize;
    float glowStrength;
    float shadowSize;
    float shadowStrength;

    // ---------- Réglages ----------

    /// <summary>Prépare le crayon pour un nouvel élément.</summary>
    /// <param name="pixelSize">Largeur d'un pixel d'écran dans l'unité de l'interface (sert au lissage des bords).</param>
    public void Begin(VertexHelper target, float pixelSize)
    {
        mesh = target;
        screenPixel = Mathf.Clamp(pixelSize, 0.2f, 3f);
        Alpha = 1f;
        Glow(0f, 0f);
        Shadow(0f);
        Place(Vector2.zero);
    }

    /// <summary>Déplace, tourne et agrandit tout ce qui sera dessiné ensuite.</summary>
    public void Place(Vector2 position, float degrees = 0f, float size = 1f)
    {
        origin = position;
        cos = Mathf.Cos(degrees * Mathf.Deg2Rad);
        sin = Mathf.Sin(degrees * Mathf.Deg2Rad);
        scale = Mathf.Max(0.001f, size);
        pixel = screenPixel / scale;
    }

    /// <summary>Halo des prochains traits : largeur, et force de 0 (aucun) à 1.</summary>
    public void Glow(float size, float strength)
    {
        glowSize = size;
        glowStrength = strength;
    }

    /// <summary>Ombre sous les prochains traits, de 0 (aucune) à 1.</summary>
    public void Shadow(float strength, float size = 7f)
    {
        shadowStrength = strength;
        shadowSize = size;
    }

    // ---------- Cercles ----------

    public void Ring(Vector2 center, float radius, float width, Color color)
    {
        if (SetArc(center, radius, 0f, 360f, true))
            DrawLine(true, width, width, color);
    }

    /// <summary>Arc de cercle, dans le sens inverse des aiguilles d'une montre si sweep est positif.</summary>
    /// <param name="endWidth">Épaisseur à l'arrivée, pour un trait qui s'affine (-1 = la même partout).</param>
    public void Arc(Vector2 center, float radius, float width, Color color, float from, float sweep, float endWidth = -1f)
    {
        if (SetArc(center, radius, from, sweep, false))
            DrawLine(false, width, endWidth < 0f ? width : endWidth, color);
    }

    /// <summary>Couronne pleine, en dégradé du bord intérieur au bord extérieur.</summary>
    public void Band(Vector2 center, float inner, float outer, Color innerColor, Color outerColor, float from = 0f, float sweep = 360f)
    {
        innerColor.a *= Alpha;
        outerColor.a *= Alpha;
        inner = Mathf.Max(0f, inner);
        if (outer - inner < 0.05f || innerColor.a + outerColor.a < 0.004f)
            return;

        if (sweep < 0f)
        {
            from += sweep;
            sweep = -sweep;
        }

        bool closed = sweep >= 359.9f;
        if (!SetArc(center, outer, from, sweep, closed))
            return;

        // Quatre points par rayon : les bords fondent sur un pixel.
        float feather = Mathf.Min(pixel, (outer - inner) * 0.5f);
        Color32 inside = innerColor, insideEdge = innerColor;
        Color32 outside = outerColor, outsideEdge = outerColor;
        insideEdge.a = 0;
        outsideEdge.a = 0;

        int first = mesh.currentVertCount;
        for (int i = 0; i < count; i++)
        {
            Vector2 n = normals[i];
            Vertex(center + n * (inner - feather * 0.5f), insideEdge, 0f);
            Vertex(center + n * (inner + feather * 0.5f), inside, 0f);
            Vertex(center + n * (outer - feather * 0.5f), outside, 0f);
            Vertex(center + n * (outer + feather * 0.5f), outsideEdge, 0f);
        }

        Join(first, count, closed);
    }

    /// <summary>Disque plein aux bords nets.</summary>
    public void Disc(Vector2 center, float radius, Color color)
    {
        color.a *= Alpha;
        if (color.a < 0.004f || !SetArc(center, radius, 0f, 360f, true))
            return;

        Color32 full = color, edge = color;
        edge.a = 0;

        int middle = mesh.currentVertCount;
        Vertex(center, full, 0f);
        for (int i = 0; i < count; i++)
        {
            Vertex(center + normals[i] * Mathf.Max(0f, radius - pixel * 0.5f), full, 0f);
            Vertex(center + normals[i] * (radius + pixel * 0.5f), edge, 0f);
        }

        for (int i = 0; i < count; i++)
        {
            int a = middle + 1 + i * 2;
            int b = middle + 1 + (i + 1) % count * 2;
            mesh.AddTriangle(middle, a, b);
            mesh.AddTriangle(a, a + 1, b + 1);
            mesh.AddTriangle(a, b + 1, b);
        }
    }

    /// <summary>Lueur ronde et floue.</summary>
    public void Halo(Vector2 center, float radius, Color color)
    {
        color.a *= Alpha;
        if (color.a < 0.004f || radius < 0.5f)
            return;

        const int sides = 28;
        Color32 full = color;
        int middle = mesh.currentVertCount;
        Vertex(center, full, 0f);
        for (int i = 0; i < sides; i++)
        {
            float angle = i * Mathf.PI * 2f / sides;
            Vertex(center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius, full, 1f);
        }

        for (int i = 0; i < sides; i++)
            mesh.AddTriangle(middle, middle + 1 + i, middle + 1 + (i + 1) % sides);
    }

    // ---------- Lignes et formes ----------

    /// <summary>Commence une ligne. La suite avec <see cref="To"/>, puis <see cref="Stroke"/> ou <see cref="Fill(Color)"/>.</summary>
    public void From(float x, float y)
    {
        count = 0;
        To(x, y);
    }

    public void To(float x, float y)
    {
        if (count < MaxPoints)
            points[count++] = new Vector2(x, y);
    }

    public void From(Vector2 point) { From(point.x, point.y); }
    public void To(Vector2 point) { To(point.x, point.y); }

    /// <summary>Rectangle aux coins coupés (en haut à gauche et en bas à droite) : la forme des cadres du jeu.</summary>
    public void CutRect(float x, float y, float width, float height, float cut)
    {
        From(x, y);
        To(x + width - cut, y);
        To(x + width, y + cut);
        To(x + width, y + height);
        To(x + cut, y + height);
        To(x, y + height - cut);
    }

    /// <summary>Parallélogramme penché vers la droite, comme les lettres en italique.</summary>
    public void Slant(float x, float y, float width, float height, float lean)
    {
        From(x, y);
        To(x + width, y);
        To(x + width + lean, y + height);
        To(x + lean, y + height);
    }

    /// <summary>Trace la ligne préparée.</summary>
    /// <param name="closed">Relie le dernier point au premier.</param>
    /// <param name="endWidth">Épaisseur à l'arrivée (-1 = la même partout).</param>
    public void Stroke(float width, Color color, bool closed = false, float endWidth = -1f)
    {
        if (count < 2)
            return;

        FindNormals(closed);
        DrawLine(closed, width, endWidth < 0f ? width : endWidth, color);
    }

    public void Line(Vector2 a, Vector2 b, float width, Color color, float endWidth = -1f)
    {
        From(a);
        To(b);
        Stroke(width, color, false, endWidth);
    }

    /// <summary>Éclair brisé. Le même numéro (seed) donne toujours le même éclair.</summary>
    /// <param name="jag">Écart maximum des cassures, en px.</param>
    public void Bolt(Vector2 a, Vector2 b, float jag, int seed, float width, Color color, float endWidth = 0.5f)
    {
        Vector2 along = b - a;
        float length = along.magnitude;
        if (length < 1f)
            return;

        Vector2 across = new Vector2(-along.y, along.x) / length;
        int breaks = Mathf.Clamp(Mathf.RoundToInt(length / 16f), 2, 12);

        From(a);
        for (int i = 1; i < breaks; i++)
        {
            float t = (i + (Noise(seed + i * 7) - 0.5f) * 0.5f) / breaks;
            // Les cassures alternent de côté : c'est ce qui fait « éclair » plutôt que « gribouillis ».
            float side = (i % 2 == 0 ? 1f : -1f) * Mathf.Lerp(0.35f, 1f, Noise(seed + i * 13));
            To(a + along * t + across * (side * jag));
        }
        To(b);
        Stroke(width, color, false, endWidth);
    }

    /// <summary>Pictogramme d'éclair, pointe en bas : la signature du jeu.</summary>
    public void Lightning(Vector2 center, float height, Color color)
    {
        // Le contour d'abord, pour l'ombre et le halo, puis les deux moitiés pleines.
        From(center + Corner(0.35f, 0f, height));
        To(center + Corner(0.8f, 0f, height));
        To(center + Corner(0.58f, 0.38f, height));
        To(center + Corner(0.9f, 0.38f, height));
        To(center + Corner(0.25f, 1f, height));
        To(center + Corner(0.42f, 0.55f, height));
        To(center + Corner(0.12f, 0.55f, height));
        Stroke(pixel, color, true);

        From(center + Corner(0.35f, 0f, height));
        To(center + Corner(0.8f, 0f, height));
        To(center + Corner(0.482f, 0.55f, height));
        To(center + Corner(0.12f, 0.55f, height));
        Fill(color);

        From(center + Corner(0.484f, 0.38f, height));
        To(center + Corner(0.9f, 0.38f, height));
        To(center + Corner(0.25f, 1f, height));
        Fill(color);
    }

    static Vector2 Corner(float x, float y, float height)
    {
        return new Vector2((x - 0.5f) * height * 0.8f, (0.5f - y) * height);
    }

    /// <summary>Remplit la forme préparée, qui doit être convexe.</summary>
    public void Fill(Color color)
    {
        Fill(color, color);
    }

    /// <summary>Remplit la forme préparée (convexe) avec un dégradé du bas vers le haut.</summary>
    public void Fill(Color bottom, Color top)
    {
        bottom.a *= Alpha;
        top.a *= Alpha;
        if (count < 3 || bottom.a + top.a < 0.004f)
            return;

        FindNormals(true);

        float low = float.MaxValue, high = float.MinValue, area = 0f;
        for (int i = 0; i < count; i++)
        {
            Vector2 p = points[i], q = points[(i + 1) % count];
            low = Mathf.Min(low, p.y);
            high = Mathf.Max(high, p.y);
            area += p.x * q.y - q.x * p.y;
        }

        // Selon le sens dans lequel la forme a été décrite, l'extérieur est d'un côté ou de l'autre.
        float outward = (area >= 0f ? 0.5f : -0.5f) * pixel;

        int first = mesh.currentVertCount;
        for (int i = 0; i < count; i++)
        {
            Color color = bottom == top ? bottom : Color.Lerp(bottom, top, Mathf.InverseLerp(low, high, points[i].y));
            Color32 full = color, edge = color;
            edge.a = 0;
            Vertex(points[i] - normals[i] * outward, full, 0f);
            Vertex(points[i] + normals[i] * outward, edge, 0f);
        }

        for (int i = 0; i < count; i++)
        {
            int a = first + i * 2;
            int b = first + (i + 1) % count * 2;
            if (i > 0 && i < count - 1)
                mesh.AddTriangle(first, a, b);
            mesh.AddTriangle(a, a + 1, b + 1);
            mesh.AddTriangle(a, b + 1, b);
        }
    }

    // ---------- Mécanique ----------

    /// <summary>Nombre « au hasard » entre 0 et 1, mais toujours le même pour un même numéro.</summary>
    public static float Noise(int seed)
    {
        unchecked
        {
            uint n = (uint)seed * 374761393u + 668265263u;
            n = (n ^ (n >> 13)) * 1274126177u;
            return ((n ^ (n >> 16)) & 0xFFFFFF) / 16777215f;
        }
    }

    bool SetArc(Vector2 center, float radius, float from, float sweep, bool closed)
    {
        count = 0;
        if (radius < 0.1f || Mathf.Abs(sweep) < 0.05f)
            return false;

        // Assez de côtés pour que l'œil voie un vrai rond, pas plus.
        float step = 2f * Mathf.Sqrt(2f * 0.3f * Mathf.Min(1f, pixel) / radius);
        float total = Mathf.Clamp(sweep, -360f, 360f) * Mathf.Deg2Rad;
        int sides = Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(total) / step), closed ? 12 : 2, MaxPoints - 2);
        count = closed ? sides : sides + 1;

        // On tourne d'un pas fixe à chaque point : pas de cosinus à recalculer.
        float angle = from * Mathf.Deg2Rad;
        float stepCos = Mathf.Cos(total / sides), stepSin = Mathf.Sin(total / sides);
        float x = Mathf.Cos(angle), y = Mathf.Sin(angle);
        float side = sweep >= 0f ? 1f : -1f;

        for (int i = 0; i < count; i++)
        {
            normals[i] = new Vector2(x * side, y * side);
            points[i] = new Vector2(center.x + x * radius, center.y + y * radius);
            float nextX = x * stepCos - y * stepSin;
            y = x * stepSin + y * stepCos;
            x = nextX;
        }

        return true;
    }

    // Perpendiculaire en chaque point ; dans un angle, elle s'allonge pour garder la même épaisseur.
    void FindNormals(bool closed)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 before = closed || i > 0 ? Direction((i + count - 1) % count, i) : Direction(0, 1);
            Vector2 after = closed || i < count - 1 ? Direction(i, (i + 1) % count) : before;

            Vector2 n = new Vector2(before.y + after.y, -before.x - after.x);
            float length = n.magnitude;
            if (length < 0.01f)
            {
                normals[i] = new Vector2(after.y, -after.x);
                continue;
            }

            n /= length;
            float straight = n.x * after.y - n.y * after.x;
            normals[i] = n / Mathf.Max(0.35f, straight);
        }
    }

    Vector2 Direction(int a, int b)
    {
        Vector2 d = points[b] - points[a];
        float length = d.magnitude;
        return length > 0.0001f ? d / length : Vector2.right;
    }

    void DrawLine(bool closed, float width, float endWidth, Color color)
    {
        color.a *= Alpha;
        if (color.a < 0.004f)
            return;

        float half = width * 0.5f;
        float endHalf = endWidth * 0.5f;

        if (shadowStrength > 0f)
        {
            // Racine carrée : l'ombre d'un trait presque effacé reste assez marquée pour qu'on le voie sur du blanc.
            Color shadow = ShadowColor;
            shadow.a = Mathf.Sqrt(color.a) * shadowStrength;
            Strip(closed, half, endHalf, shadowSize, shadow, true);
        }

        if (glowStrength > 0f)
        {
            Color glow = color;
            glow.a *= glowStrength;
            Strip(closed, half, endHalf, glowSize, glow, true);
        }

        // Un trait plus fin qu'un pixel devient transparent plutôt que de scintiller.
        float widest = Mathf.Max(width, endWidth);
        if (widest < pixel)
            color.a *= widest / pixel;

        Strip(closed, half - pixel * 0.5f, endHalf - pixel * 0.5f, pixel, color, false);
    }

    // Une bande le long de la ligne : pleine jusqu'à « half » de chaque côté, puis fondue sur « feather ».
    // soft : fondu en forme de halo (dans la texture) ; sinon simple lissage du bord.
    void Strip(bool closed, float half, float endHalf, float feather, Color color, bool soft)
    {
        if (color.a < 0.004f)
            return;

        Color32 full = color;
        Color32 edge = full;
        float edgeFade = 0f;
        if (soft)
            edgeFade = 1f;
        else
            edge.a = 0;

        int first = mesh.currentVertCount;
        int sections = count;

        if (!closed)
        {
            Vector2 back = new Vector2(normals[0].y, -normals[0].x) * feather;
            Section(points[0] + back, normals[0], Mathf.Max(0f, half), feather, edge, edgeFade, edge, edgeFade);
            sections += 2;
        }

        for (int i = 0; i < count; i++)
        {
            float h = closed || count < 2 ? half : Mathf.Lerp(half, endHalf, i / (count - 1f));
            Section(points[i], normals[i], Mathf.Max(0f, h), feather, full, 0f, edge, edgeFade);
        }

        if (!closed)
        {
            Vector2 forward = new Vector2(-normals[count - 1].y, normals[count - 1].x) * feather;
            Section(points[count - 1] + forward, normals[count - 1], Mathf.Max(0f, endHalf), feather, edge, edgeFade, edge, edgeFade);
        }

        Join(first, sections, closed);
    }

    void Section(Vector2 point, Vector2 normal, float half, float feather, Color32 inside, float insideFade, Color32 outside, float outsideFade)
    {
        // Dans un angle très pointu la perpendiculaire s'allonge : le trait en a besoin, pas son halo.
        float stretch = normal.sqrMagnitude;
        if (stretch > 1.7f)
            feather *= 1.3f / Mathf.Sqrt(stretch);

        Vector2 near = normal * half;
        Vector2 far = normal * (half + feather);
        Vertex(point - far, outside, outsideFade);
        Vertex(point - near, inside, insideFade);
        Vertex(point + near, inside, insideFade);
        Vertex(point + far, outside, outsideFade);
    }

    // Relie des sections de quatre points entre elles.
    void Join(int first, int sections, bool closed)
    {
        int links = closed ? sections : sections - 1;
        for (int i = 0; i < links; i++)
        {
            int a = first + i * 4;
            int b = first + (i + 1) % sections * 4;
            for (int j = 0; j < 3; j++)
            {
                mesh.AddTriangle(a + j, a + j + 1, b + j + 1);
                mesh.AddTriangle(a + j, b + j + 1, b + j);
            }
        }
    }

    // « fade » : 0 = plein, 1 = éteint, en suivant la courbe de halo de la texture (voir NeonGraphic).
    void Vertex(Vector2 p, Color32 color, float fade)
    {
        Vector3 position = new Vector3(
            origin.x + (p.x * cos - p.y * sin) * scale,
            origin.y + (p.x * sin + p.y * cos) * scale,
            0f);
        mesh.AddVert(position, color, new Vector4(fade, 0.5f, 0f, 0f));
    }
}
