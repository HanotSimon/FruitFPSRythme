using UnityEngine;

// Palette et sprites procéduraux partagés par le HUD rythmique.
// Les sprites sont générés une seule fois (pas d'asset image à importer).
public static class UIStyle
{
    // Couleurs des actions
    // Palette douce (désaturée) pour rester agréable à l'œil pendant le jeu
    public static readonly Color Shoot    = new Color32(226, 128, 136, 255);
    public static readonly Color Dash     = new Color32(122, 184, 210, 255);
    public static readonly Color Finisher = new Color32(226, 196, 130, 255);

    // Couleurs des résultats
    public static readonly Color Perfect  = new Color32(236, 206, 128, 255);
    public static readonly Color Good     = new Color32(150, 206, 178, 255);
    public static readonly Color Miss     = new Color32(214, 130, 146, 255);

    public static readonly Color LaneBackground = new Color32(8, 12, 22, 55);

    private static Sprite circle;
    private static Sprite rounded;

    public static Sprite Circle
    {
        get
        {
            if (circle == null) circle = MakeSprite(128, 0f, true);
            return circle;
        }
    }

    public static Sprite Rounded
    {
        get
        {
            if (rounded == null) rounded = MakeSprite(64, 16f, false);
            return rounded;
        }
    }

    public static Color ColorFor(BeatAction action)
    {
        switch (action)
        {
            case BeatAction.Dash: return Dash;
            case BeatAction.Finisher: return Finisher;
            default: return Shoot;
        }
    }

    // Génère un disque ou un rectangle arrondi anti-aliasé.
    private static Sprite MakeSprite(int size, float radius, bool isCircle)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        var pixels = new Color32[size * size];
        float center = (size - 1) * 0.5f;
        float half = size * 0.5f - 1f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - center;
                float dy = y - center;
                float dist;

                if (isCircle)
                {
                    dist = Mathf.Sqrt(dx * dx + dy * dy) - half;
                }
                else
                {
                    float qx = Mathf.Abs(dx) - (half - radius);
                    float qy = Mathf.Abs(dy) - (half - radius);
                    float outside = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f));
                    float inside = Mathf.Min(Mathf.Max(qx, qy), 0f);
                    dist = outside + inside - radius;
                }

                float alpha = Mathf.Clamp01(0.5f - dist);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply();

        Vector4 border = isCircle ? Vector4.zero : new Vector4(radius + 2f, radius + 2f, radius + 2f, radius + 2f);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
    }
}
