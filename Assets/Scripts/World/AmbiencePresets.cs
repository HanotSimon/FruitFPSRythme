using System.Collections.Generic;
using UnityEngine;

/// <summary>Ce que le ciel montre, en plus de ses couleurs. Propre à chaque ambiance toute faite.</summary>
public class SkyStyle
{
    /// <summary>Taille du soleil ou de la lune, en degrés (0 = aucun).</summary>
    public float sunSize = 15f;
    /// <summary>Couleur du haut du disque. Le bas prend celle des néons.</summary>
    public Color sunColor = new Color32(255, 206, 92, 255);
    /// <summary>1 = soleil rayé façon rétro.</summary>
    public float stripes = 1f;
    /// <summary>1 = croissant de lune.</summary>
    public float moon;
    public float halo = 0.5f;
    public float stars = 1f;
    public float galaxy;
    public float clouds = 0.35f;
    /// <summary>Force des éclairs dans les nuages, sur le beat.</summary>
    public float storm = 0.8f;
    public float beams;
    /// <summary>Hauteur des montagnes à l'horizon, en degrés.</summary>
    public float ridge = 7f;
    /// <summary>Hauteur du soleil au-dessus de l'horizon, en degrés.</summary>
    public float sunHeight = 23f;
}

/// <summary>Une ambiance toute faite : un nom, des couleurs, un ciel.</summary>
public class AmbiencePreset
{
    public string id;
    public string displayName;
    public AmbienceSettings settings;
    public SkyStyle sky = new SkyStyle();
}

/// <summary>
/// Les ambiances proposées dans le créateur. Pour en ajouter une : ajouter un bloc à la liste.
/// </summary>
public static class AmbiencePresets
{
    /// <summary>« Ne rien changer à la scène » : l'ambiance des deux niveaux d'origine.</summary>
    public const string Original = "origine";
    public const string Default = "neon";

    static readonly SkyStyle DefaultSky = new SkyStyle();

    public static readonly IReadOnlyList<AmbiencePreset> All = new[]
    {
        new AmbiencePreset
        {
            id = "neon", displayName = "Nuit néon",
            settings = Colors("neon", 0x0A0618, 0x96145F, 0x120E1E, 0x181228, 0xFF2D82, 0xC8AFFF, 1.1f, 0.25f),
            sky = new SkyStyle()
        },
        new AmbiencePreset
        {
            id = "enfer", displayName = "Enfer",
            settings = Colors("enfer", 0x160304, 0xB02A08, 0x1A0C0B, 0x26100D, 0xFF5A14, 0xFFC49A, 1.25f, 0.35f),
            sky = new SkyStyle { sunColor = new Color32(255, 170, 60, 255), sunSize = 21f, stripes = 0f, halo = 0.8f, stars = 0f, clouds = 0.72f, storm = 1.6f, ridge = 13f, sunHeight = 20f }
        },
        new AmbiencePreset
        {
            id = "toxique", displayName = "Toxique",
            settings = Colors("toxique", 0x040F0D, 0x4A7A12, 0x0B140E, 0x111E15, 0x96FF46, 0xD8FFC4, 1.05f, 0.45f),
            sky = new SkyStyle { sunColor = new Color32(226, 255, 170, 255), sunSize = 11f, stripes = 0f, moon = 1f, halo = 0.7f, stars = 0.3f, clouds = 0.66f, storm = 1.4f, ridge = 9f, sunHeight = 34f }
        },
        new AmbiencePreset
        {
            id = "crepuscule", displayName = "Crépuscule",
            settings = Colors("crepuscule", 0x2A1660, 0xF0703C, 0x241932, 0x33203F, 0xFFCD3C, 0xFFD2A8, 1.35f, 0.2f),
            sky = new SkyStyle { sunColor = new Color32(255, 232, 130, 255), sunSize = 22f, halo = 0.7f, stars = 0.6f, clouds = 0.45f, storm = 0.2f, ridge = 8f, sunHeight = 21f }
        },
        new AmbiencePreset
        {
            id = "glacier", displayName = "Glacier",
            settings = Colors("glacier", 0x0B2A66, 0x7CC4E0, 0x1C3044, 0x274058, 0x5AE1FF, 0xE4F2FF, 1.4f, 0.3f),
            sky = new SkyStyle { sunColor = new Color32(250, 253, 255, 255), sunSize = 9f, stripes = 0f, halo = 0.6f, stars = 0.8f, galaxy = 0.6f, clouds = 0.42f, storm = 0.3f, ridge = 17f, sunHeight = 38f }
        },
        new AmbiencePreset
        {
            id = "cosmos", displayName = "Cosmos",
            settings = Colors("cosmos", 0x03030C, 0x32146E, 0x0D0D1C, 0x14142A, 0x8A4DFF, 0xC4C8FF, 1.1f, 0f),
            sky = new SkyStyle { sunColor = new Color32(214, 206, 255, 255), sunSize = 19f, stripes = 0f, moon = 1f, halo = 0.25f, stars = 1.8f, galaxy = 1.7f, clouds = 0f, storm = 0f, ridge = 0f, sunHeight = 32f }
        },
        new AmbiencePreset
        {
            id = "concert", displayName = "Concert",
            settings = Colors("concert", 0x05060C, 0x14386E, 0x101218, 0x181B24, 0x2DCDFF, 0xFFF0DC, 1.2f, 0.2f),
            sky = new SkyStyle { sunSize = 0f, stars = 0.5f, clouds = 0.3f, storm = 0.8f, beams = 1.2f, ridge = 4f }
        },
        new AmbiencePreset
        {
            id = "orage", displayName = "Orage",
            settings = Colors("orage", 0x0A0D16, 0x3C4A68, 0x12161F, 0x1B212D, 0xFFE24A, 0xCFDCFF, 1.05f, 0.5f),
            sky = new SkyStyle { sunSize = 0f, stars = 0f, clouds = 0.85f, storm = 2.6f, ridge = 11f }
        },
        new AmbiencePreset
        {
            id = "jour", displayName = "Grand jour",
            settings = Colors("jour", 0x2A78D2, 0xB4DCF0, 0x4A5164, 0x5C6478, 0xFF2D82, 0xFFF6E1, 1.7f, 0.12f),
            sky = new SkyStyle { sunColor = new Color32(255, 252, 232, 255), sunSize = 7f, stripes = 0f, halo = 0.8f, stars = 0f, clouds = 0.5f, storm = 0f, ridge = 6f, sunHeight = 40f }
        }
    };

    public static AmbiencePreset Find(string id)
    {
        foreach (AmbiencePreset preset in All)
        {
            if (preset.id == id)
                return preset;
        }

        return null;
    }

    /// <summary>Une copie des réglages d'une ambiance, prête à être mise dans une map et modifiée. Ambiance inconnue = Nuit néon.</summary>
    public static AmbienceSettings Create(string id)
    {
        AmbiencePreset preset = Find(id) ?? All[0];
        return JsonFiles.Clone(preset.settings);
    }

    /// <summary>Le ciel qui va avec un préréglage (même si ses couleurs ont été changées depuis).</summary>
    public static SkyStyle SkyOf(string id)
    {
        AmbiencePreset preset = Find(id);
        return preset != null ? preset.sky : DefaultSky;
    }

    static AmbienceSettings Colors(string id, int top, int horizon, int floor, int walls, int neon, int light, float intensity, float fog)
    {
        return new AmbienceSettings
        {
            preset = id,
            skyTop = Hex(top),
            skyHorizon = Hex(horizon),
            floor = Hex(floor),
            walls = Hex(walls),
            neon = Hex(neon),
            light = Hex(light),
            lightIntensity = intensity,
            fog = fog
        };
    }

    static Color Hex(int rgb)
    {
        return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }
}

/// <summary>
/// Tout ce qui se déduit des quelques couleurs choisies : lumière d'ambiance, brouillard, soleil, nuages, reflets.
/// Seulement des calculs, pour que l'aperçu et le jeu donnent la même chose.
/// </summary>
public struct AmbienceColors
{
    public Color ambientSky, ambientSide, ambientGround;
    public Color fog;
    public float fogDensity;
    public Color sunLow, clouds, ridge;
    public float horizonGlow;

    public static AmbienceColors From(AmbienceSettings a)
    {
        AmbienceColors c = new AmbienceColors();
        float day = Brightness(a.skyTop);

        // Les fruits doivent se détacher même dans une ambiance très sombre : l'ombre n'est jamais noire.
        c.ambientSky = Mix(a.skyTop, a.light, 0.32f);
        c.ambientSide = Mix(a.skyHorizon, a.light, 0.30f) * 0.62f;
        c.ambientGround = Mix(a.floor, a.neon, 0.22f) * 0.8f;
        c.ambientSky.a = c.ambientSide.a = c.ambientGround.a = 1f;

        c.fog = Mix(a.skyHorizon, a.skyTop, 0.45f) * Mathf.Lerp(0.75f, 1f, day);
        c.fog.a = 1f;
        c.fogDensity = 0.03f * Mathf.Pow(Mathf.Clamp01(a.fog), 1.5f);

        c.sunLow = Mix(a.neon, a.skyHorizon, 0.35f);
        // De nuit les nuages sont des masses sombres, de jour ils sont clairs.
        c.clouds = day > 0.35f ? Mix(a.light, a.skyHorizon, 0.25f) : Mix(a.skyTop, a.skyHorizon, 0.16f);
        c.ridge = Mix(a.floor, a.skyTop, 0.5f) * (day > 0.35f ? 1f : 0.55f);
        c.ridge.a = c.clouds.a = 1f;
        c.horizonGlow = Mathf.Lerp(0.9f, 0.15f, Mathf.InverseLerp(0.1f, 0.5f, day));
        return c;
    }

    /// <summary>Couleur du ciel dans une direction (hauteur de -1 à 1) : sert aux reflets.</summary>
    public static Color SkyAt(AmbienceSettings a, float height)
    {
        if (height < 0f)
            return Mix(a.skyHorizon * 0.35f, a.floor * 0.5f, Mathf.Clamp01(-height * 3f));
        // L'horizon est assombri : en vrai, ce sont les murs de l'arène qui s'y reflètent.
        return Mix(a.skyHorizon * 0.5f, a.skyTop, 1f - Mathf.Exp(-height * 4f));
    }

    static Color Mix(Color a, Color b, float t)
    {
        return new Color(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, 1f);
    }

    static float Brightness(Color c)
    {
        return c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
    }
}
