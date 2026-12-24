using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// L'apparence d'une map : ciel, lumière, brouillard, et les matériaux du décor aux couleurs de l'ambiance.
/// Elle travaille sur des copies des matériaux du projet, partagées entre les objets, et les détruit avec la map.
/// </summary>
public class MapLook : MonoBehaviour
{
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int LegacyColorId = Shader.PropertyToID("_Color");
    static readonly int NeonColorId = Shader.PropertyToID("_NeonColor");

    const int ReflectionSize = 32;

    // Une copie de matériau, partagée par tous les objets qui ont la même couleur.
    class Paint
    {
        public Material source;
        public Material copy;
        public Color? color;
        public int users;
    }

    readonly List<Paint> paints = new List<Paint>();
    AmbienceSettings ambience = new AmbienceSettings();
    Material floor;
    Material sky;
    Cubemap reflection;
    Color[] reflectionPixels;

    // La scène telle qu'elle était, pour « origine » et pour la rendre intacte.
    Light sun;
    bool sunIsOurs;
    Color sunColor;
    float sunIntensity;
    bool sunTemperature;
    Material sceneSky;
    bool sceneFog;
    Color sceneFogColor;
    FogMode sceneFogMode;
    float sceneFogDensity;
    AmbientMode sceneAmbientMode;
    Color sceneAmbientSky, sceneAmbientSide, sceneAmbientGround;
    DefaultReflectionMode sceneReflectionMode;
    Texture sceneReflection;
    float sceneReflectionIntensity;
    bool changedScene;

    void Awake()
    {
        sceneSky = RenderSettings.skybox;
        sceneFog = RenderSettings.fog;
        sceneFogColor = RenderSettings.fogColor;
        sceneFogMode = RenderSettings.fogMode;
        sceneFogDensity = RenderSettings.fogDensity;
        sceneAmbientMode = RenderSettings.ambientMode;
        sceneAmbientSky = RenderSettings.ambientSkyColor;
        sceneAmbientSide = RenderSettings.ambientEquatorColor;
        sceneAmbientGround = RenderSettings.ambientGroundColor;
        sceneReflectionMode = RenderSettings.defaultReflectionMode;
        sceneReflection = RenderSettings.customReflectionTexture;
        sceneReflectionIntensity = RenderSettings.reflectionIntensity;
    }

    void OnDestroy()
    {
        // Quand toute la scène s'en va, ces réglages sont peut-être déjà ceux de la scène suivante : on n'y touche pas.
        if (gameObject.scene.isLoaded)
            Restore();

        foreach (Paint paint in paints)
            Destroy(paint.copy);
        paints.Clear();
        Destroy(floor);
        Destroy(sky);
        Destroy(reflection);
    }

    // ---------- Ambiance ----------

    public void Apply(AmbienceSettings settings)
    {
        ambience = settings;

        if (floor != null)
            ColorFloor();
        foreach (Paint paint in paints)
            Repaint(paint);

        if (settings.preset == AmbiencePresets.Original)
        {
            Restore();
            return;
        }

        changedScene = true;
        AmbienceColors colors = AmbienceColors.From(settings);
        ApplySky(settings, colors);

        RenderSettings.fog = settings.fog > 0.001f;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = colors.fog;
        RenderSettings.fogDensity = colors.fogDensity;

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = colors.ambientSky;
        RenderSettings.ambientEquatorColor = colors.ambientSide;
        RenderSettings.ambientGroundColor = colors.ambientGround;

        ApplyReflection(settings);
        ApplySun(settings);
    }

    void ApplySky(AmbienceSettings settings, AmbienceColors colors)
    {
        if (sky == null)
        {
            Material source = GameAssets.Instance != null ? GameAssets.Instance.skyMaterial : null;
            if (source == null)
                return;
            sky = new Material(source) { name = "Ciel (map)" };
        }

        SkyStyle style = AmbiencePresets.SkyOf(settings.preset);
        sky.SetColor("_TopColor", settings.skyTop);
        sky.SetColor("_HorizonColor", settings.skyHorizon);
        sky.SetColor("_NeonColor", settings.neon);
        sky.SetFloat("_HorizonGlow", colors.horizonGlow);

        float height = style.sunHeight * Mathf.Deg2Rad;
        Vector3 flat = Quaternion.Euler(0f, 18f, 0f) * Vector3.forward;
        sky.SetVector("_SunDirection", flat * Mathf.Cos(height) + Vector3.up * Mathf.Sin(height));
        sky.SetColor("_SunColor", style.sunColor);
        sky.SetColor("_SunLowColor", colors.sunLow);
        sky.SetFloat("_SunSize", style.sunSize);
        sky.SetFloat("_SunStripes", style.stripes);
        sky.SetFloat("_Moon", style.moon);
        sky.SetFloat("_SunHalo", style.halo);
        sky.SetFloat("_Stars", style.stars);
        sky.SetFloat("_Galaxy", style.galaxy);
        sky.SetFloat("_Clouds", style.clouds);
        sky.SetColor("_CloudColor", colors.clouds);
        sky.SetFloat("_Storm", style.storm);
        sky.SetFloat("_Beams", style.beams);
        sky.SetFloat("_Ridge", style.ridge);
        sky.SetColor("_RidgeColor", colors.ridge);

        RenderSettings.skybox = sky;
    }

    // Les surfaces brillantes reflètent un petit ciel calculé, pas celui de la scène d'origine.
    void ApplyReflection(AmbienceSettings settings)
    {
        if (reflection == null)
        {
            reflection = new Cubemap(ReflectionSize, TextureFormat.RGBAHalf, true) { name = "Reflets (map)", filterMode = FilterMode.Trilinear };
            reflectionPixels = new Color[ReflectionSize * ReflectionSize];
        }

        for (int face = 0; face < 6; face++)
        {
            for (int y = 0; y < ReflectionSize; y++)
            {
                for (int x = 0; x < ReflectionSize; x++)
                {
                    float u = (x + 0.5f) / ReflectionSize * 2f - 1f, v = 1f - (y + 0.5f) / ReflectionSize * 2f;
                    // Seule la hauteur compte : faces de côté, dessus (2) et dessous (3).
                    float height = face == 2 ? 1f : face == 3 ? -1f : v;
                    height /= Mathf.Sqrt(1f + u * u + v * v);
                    reflectionPixels[y * ReflectionSize + x] = AmbienceColors.SkyAt(settings, height).linear;
                }
            }

            reflection.SetPixels(reflectionPixels, (CubemapFace)face);
        }

        reflection.Apply(true);
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
        RenderSettings.customReflectionTexture = reflection;
        RenderSettings.reflectionIntensity = 1f;
    }

    void ApplySun(AmbienceSettings settings)
    {
        if (sun == null)
            FindSun();

        // La couleur choisie est la couleur vue : on coupe la correction de température.
        sun.useColorTemperature = false;
        sun.color = settings.light;
        sun.intensity = settings.lightIntensity;
    }

    void FindSun()
    {
        sun = RenderSettings.sun;
        if (sun == null)
        {
            foreach (Light candidate in FindObjectsByType<Light>())
            {
                if (candidate.type == LightType.Directional && (sun == null || candidate.intensity > sun.intensity))
                    sun = candidate;
            }
        }

        if (sun == null)
        {
            GameObject created = new GameObject("Lumière de la map");
            created.transform.SetParent(transform, false);
            created.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            sun = created.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sunIsOurs = true;
        }

        sunColor = sun.color;
        sunIntensity = sun.intensity;
        sunTemperature = sun.useColorTemperature;
    }

    // Remet la scène comme on l'a trouvée.
    void Restore()
    {
        if (!changedScene)
            return;

        changedScene = false;
        RenderSettings.skybox = sceneSky;
        RenderSettings.fog = sceneFog;
        RenderSettings.fogColor = sceneFogColor;
        RenderSettings.fogMode = sceneFogMode;
        RenderSettings.fogDensity = sceneFogDensity;
        RenderSettings.ambientMode = sceneAmbientMode;
        RenderSettings.ambientSkyColor = sceneAmbientSky;
        RenderSettings.ambientEquatorColor = sceneAmbientSide;
        RenderSettings.ambientGroundColor = sceneAmbientGround;
        RenderSettings.defaultReflectionMode = sceneReflectionMode;
        RenderSettings.customReflectionTexture = sceneReflection;
        RenderSettings.reflectionIntensity = sceneReflectionIntensity;

        if (sun == null || sunIsOurs)
            return;
        sun.color = sunColor;
        sun.intensity = sunIntensity;
        sun.useColorTemperature = sunTemperature;
    }

    // ---------- Matériaux du décor ----------

    /// <summary>Le matériau du sol de cette map.</summary>
    public Material Floor
    {
        get
        {
            if (floor == null && GameAssets.Instance != null && GameAssets.Instance.floorMaterial != null)
            {
                floor = new Material(GameAssets.Instance.floorMaterial) { name = "Sol (map)" };
                ColorFloor();
            }

            return floor;
        }
    }

    void ColorFloor()
    {
        floor.SetColor(BaseColorId, ambience.floor);
        floor.SetColor(NeonColorId, ambience.neon);
    }

    /// <summary>
    /// Le matériau à utiliser à la place de « source ». Le matériau commun des blocs prend les couleurs de l'ambiance ;
    /// les autres ne changent que si une couleur est choisie. À rendre avec <see cref="Release"/>.
    /// </summary>
    public Material Take(Material source, Color? color)
    {
        if (source == null || (!IsBlock(source) && !color.HasValue))
            return source;
        if (!source.HasProperty(NeonColorId) && !source.HasProperty(BaseColorId) && !source.HasProperty(LegacyColorId))
            return source;

        foreach (Paint paint in paints)
        {
            if (paint.source == source && SameColor(paint.color, color))
            {
                paint.users++;
                return paint.copy;
            }
        }

        Paint created = new Paint { source = source, color = color, users = 1, copy = new Material(source) { name = source.name + " (map)" } };
        Repaint(created);
        paints.Add(created);
        return created.copy;
    }

    /// <summary>Rend un matériau pris avec <see cref="Take"/>. Quand plus personne ne s'en sert, il est détruit.</summary>
    public void Release(Material material)
    {
        for (int i = 0; i < paints.Count; i++)
        {
            if (paints[i].copy != material)
                continue;

            if (--paints[i].users <= 0)
            {
                Destroy(paints[i].copy);
                paints.RemoveAt(i);
            }

            return;
        }
    }

    static bool IsBlock(Material material)
    {
        return GameAssets.Instance != null && material == GameAssets.Instance.blockMaterial;
    }

    static bool SameColor(Color? a, Color? b)
    {
        return a.HasValue == b.HasValue && (!a.HasValue || a.Value == b.Value);
    }

    void Repaint(Paint paint)
    {
        if (IsBlock(paint.source))
        {
            paint.copy.SetColor(BaseColorId, ambience.walls);
            paint.copy.SetColor(NeonColorId, paint.color ?? ambience.neon);
            return;
        }

        if (!paint.color.HasValue)
            return;

        Color color = paint.color.Value;
        if (paint.copy.HasProperty(NeonColorId))
        {
            paint.copy.SetColor(NeonColorId, color);
            return;
        }

        int id = paint.copy.HasProperty(BaseColorId) ? BaseColorId : LegacyColorId;
        color.a = paint.source.GetColor(id).a;
        paint.copy.SetColor(id, color);
        if (id == BaseColorId && paint.copy.HasProperty(LegacyColorId))
            paint.copy.SetColor(LegacyColorId, color);
    }
}
