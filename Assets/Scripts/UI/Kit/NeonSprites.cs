using System;
using UnityEngine;

/// <summary>
/// Toutes les images de l'interface, dessinées par code à la première utilisation puis gardées en mémoire.
/// Elles sont blanches : c'est la couleur de l'Image qui les teinte.
/// Icônes et formes partagent une seule grande texture, pour que l'interface s'affiche en peu d'appels.
/// </summary>
public static class NeonSprites
{
    const int IconSize = 80;        // px dans la texture
    const int Gap = 8;              // vide entre deux images, pour qu'elles ne bavent pas l'une sur l'autre
    const int AtlasWidth = 1024;

    static Sprite[] icons;
    static Sprite panel, panelOutline, panelGlow, circle, ring, softCircle;
    static Sprite gradientUp, gradientRight, gradientEdges, noise, white;
    static Texture2D hues;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        icons = null;
        panel = panelOutline = panelGlow = circle = ring = softCircle = null;
        gradientUp = gradientRight = gradientEdges = noise = white = null;
        hues = null;
    }

    // ---------- Formes ----------

    /// <summary>Panneau plein à coins coupés (9 tranches : Image.Type.Sliced).</summary>
    public static Sprite Panel { get { Prepare(); return panel; } }

    /// <summary>Liseré du même panneau.</summary>
    public static Sprite PanelOutline { get { Prepare(); return panelOutline; } }

    /// <summary>Halo flou du même panneau : à poser dessous, plus grand de 24 px de chaque côté.</summary>
    public static Sprite PanelGlow { get { Prepare(); return panelGlow; } }

    public static Sprite Circle { get { Prepare(); return circle; } }
    public static Sprite Ring { get { Prepare(); return ring; } }
    /// <summary>Tache de lumière ronde et floue.</summary>
    public static Sprite SoftCircle { get { Prepare(); return softCircle; } }

    /// <summary>Une icône du jeu (null pour UiIcon.None).</summary>
    public static Sprite Icon(UiIcon icon)
    {
        Prepare();
        return icons[(int)icon];
    }

    // ---------- Dégradés et matières ----------

    /// <summary>Transparent en bas, plein en haut.</summary>
    public static Sprite GradientUp =>
        gradientUp != null ? gradientUp : gradientUp = Paint("Dégradé vers le haut", 4, 64, TextureWrapMode.Clamp, (x, y) => Smooth(y));

    /// <summary>Transparent à gauche, plein à droite.</summary>
    public static Sprite GradientRight =>
        gradientRight != null ? gradientRight : gradientRight = Paint("Dégradé vers la droite", 64, 4, TextureWrapMode.Clamp, (x, y) => Smooth(x));

    /// <summary>Plein au centre, transparent aux deux bouts (lignes de séparation, bandeaux).</summary>
    public static Sprite GradientEdges =>
        gradientEdges != null ? gradientEdges : gradientEdges = Paint("Dégradé vers les bords", 64, 4, TextureWrapMode.Clamp, (x, y) => Smooth(1f - Mathf.Abs(x * 2f - 1f)));

    /// <summary>Grain qui se répète (Image.Type.Tiled), pour casser un aplat.</summary>
    public static Sprite Noise
    {
        get
        {
            if (noise == null)
            {
                System.Random random = new System.Random(7);
                noise = Paint("Grain", 128, 128, TextureWrapMode.Repeat, (x, y) => (float)random.NextDouble());
            }
            return noise;
        }
    }

    public static Sprite White => white != null ? white : white = Paint("Blanc", 4, 4, TextureWrapMode.Clamp, (x, y) => 1f);

    /// <summary>Toutes les teintes, de gauche à droite.</summary>
    public static Texture2D Hues
    {
        get
        {
            if (hues == null)
            {
                hues = NewTexture("Teintes", 128, 1, 1, TextureWrapMode.Clamp);
                for (int x = 0; x < 128; x++)
                    hues.SetPixel(x, 0, Color.HSVToRGB(x / 127f, 1f, 1f));
                hues.Apply(false, true);
            }
            return hues;
        }
    }

    // ---------- Fabrication ----------

    static void Prepare()
    {
        if (icons != null && panel != null)
            return;

        int count = Enum.GetValues(typeof(UiIcon)).Length;
        int perRow = AtlasWidth / (IconSize + Gap);
        int iconRows = (count + perRow - 1) / perRow;
        int shapesY = iconRows * (IconSize + Gap);
        int height = shapesY <= 512 - 136 ? 512 : 1024;

        float[] alpha = new float[AtlasWidth * height];
        IconPen pen = new IconPen(alpha, AtlasWidth);

        RectInt[] iconAreas = new RectInt[count];
        for (int i = 1; i < count; i++)
        {
            iconAreas[i] = new RectInt(i % perRow * (IconSize + Gap) + Gap / 2, i / perRow * (IconSize + Gap) + Gap / 2, IconSize, IconSize);
            pen.Begin(iconAreas[i].x, iconAreas[i].y, IconSize);
            NeonIcons.Draw((UiIcon)i, pen);
        }

        // Les formes, sur une ligne sous les icônes. Dessinées en double pour rester nettes sur un grand écran.
        int y0 = shapesY + Gap / 2;
        RectInt panelArea = new RectInt(4, y0, 64, 64);
        RectInt outlineArea = new RectInt(76, y0, 64, 64);
        RectInt glowArea = new RectInt(148, y0, 112, 112);
        RectInt circleArea = new RectInt(268, y0, 128, 128);
        RectInt ringArea = new RectInt(404, y0, 128, 128);
        RectInt softArea = new RectInt(540, y0, 128, 128);

        const float cut = 24f;
        Fill(alpha, panelArea, p => Mathf.Clamp01(0.5f - CutBox(p, 32f, cut)));
        Fill(alpha, outlineArea, p => Mathf.Clamp01(2f - Mathf.Abs(CutBox(p, 32f, cut) + 2.5f)));
        Fill(alpha, glowArea, p =>
        {
            float outside = Mathf.Max(0f, CutBox(p, 32f, cut * 0.5f)) / 24f;
            return outside >= 1f ? 0f : (1f - outside) * (1f - outside);
        });
        Fill(alpha, circleArea, p => Mathf.Clamp01(63f - p.magnitude));
        Fill(alpha, ringArea, p => Mathf.Clamp01(5f - Mathf.Abs(p.magnitude - 57f)));
        Fill(alpha, softArea, p => Mathf.Pow(Mathf.Clamp01(1f - p.magnitude / 63f), 2f));

        Texture2D atlas = NewTexture("Interface", AtlasWidth, height, 4, TextureWrapMode.Clamp);
        Color32[] pixels = new Color32[alpha.Length];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha[i]) * 255f + 0.5f));
        atlas.SetPixels32(pixels);
        atlas.Apply(true, true);

        panel = Cut(atlas, "Panneau", panelArea, 200f, 28f);
        panelOutline = Cut(atlas, "Liseré", outlineArea, 200f, 28f);
        panelGlow = Cut(atlas, "Halo", glowArea, 100f, 52f);
        circle = Cut(atlas, "Disque", circleArea, 100f, 0f);
        ring = Cut(atlas, "Anneau", ringArea, 100f, 0f);
        softCircle = Cut(atlas, "Lueur", softArea, 100f, 0f);

        icons = new Sprite[count];
        for (int i = 1; i < count; i++)
            icons[i] = Cut(atlas, ((UiIcon)i).ToString(), iconAreas[i], 100f, 0f);
    }

    static void Fill(float[] alpha, RectInt area, Func<Vector2, float> shape)
    {
        for (int y = 0; y < area.height; y++)
        {
            for (int x = 0; x < area.width; x++)
            {
                Vector2 fromCenter = new Vector2(x + 0.5f - area.width * 0.5f, y + 0.5f - area.height * 0.5f);
                alpha[(area.y + y) * AtlasWidth + area.x + x] = Mathf.Clamp01(shape(fromCenter));
            }
        }
    }

    // Distance au bord d'un carré aux coins coupés en haut à gauche et en bas à droite (négative à l'intérieur).
    static float CutBox(Vector2 p, float half, float cut)
    {
        float box = Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)) - half;
        float corner = (Mathf.Abs(p.y - p.x) - (half * 2f - cut)) * 0.7071f;
        return Mathf.Max(box, corner);
    }

    static float Smooth(float t)
    {
        return t * t * (3f - 2f * t);
    }

    static Sprite Paint(string name, int width, int height, TextureWrapMode wrap, Func<float, float, float> alpha)
    {
        Texture2D texture = NewTexture(name, width, height, 1, wrap);
        Color32[] pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
                pixels[y * width + x] = new Color(1f, 1f, 1f, alpha(x / (width - 1f), y / (height - 1f)));
        }

        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return Cut(texture, name, new RectInt(0, 0, width, height), 100f, 0f);
    }

    static Texture2D NewTexture(string name, int width, int height, int mipCount, TextureWrapMode wrap)
    {
        return new Texture2D(width, height, TextureFormat.RGBA32, mipCount, false)
        {
            name = name,
            wrapMode = wrap,
            filterMode = mipCount > 1 ? FilterMode.Trilinear : FilterMode.Bilinear,
            hideFlags = HideFlags.DontSave
        };
    }

    static Sprite Cut(Texture2D texture, string name, RectInt area, float pixelsPerUnit, float border)
    {
        Sprite sprite = Sprite.Create(texture, new Rect(area.x, area.y, area.width, area.height), new Vector2(0.5f, 0.5f),
            pixelsPerUnit, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        sprite.name = name;
        sprite.hideFlags = HideFlags.DontSave;
        return sprite;
    }
}
