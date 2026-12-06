using UnityEngine;

/// <summary>
/// Effets "jus" : explosion de fruit, éclaboussures sur le sol et les murs,
/// petites formes colorées pour les télégraphes d'attaque.
/// Tout est généré à partir de primitives (aucun asset à brancher).
/// </summary>
public static class JuiceFx
{
    public enum Shape { Sphere, Cube }

    static Mesh sphereMesh;
    static Mesh cubeMesh;
    static Material baseMaterial;
    static JuiceFxRunner runner;
    static int fruitLayer = -2;
    static readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int ColorId = Shader.PropertyToID("_Color");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        sphereMesh = null;
        cubeMesh = null;
        baseMaterial = null;
        runner = null;
        fruitLayer = -2;
    }

    // ---------- API publique ----------

    /// <summary>Layer "Fruit" (celui que le tir du joueur peut toucher), -1 s'il n'existe pas.</summary>
    public static int FruitLayer
    {
        get
        {
            if (fruitLayer == -2)
                fruitLayer = LayerMask.NameToLayer("Fruit");
            return fruitLayer;
        }
    }

    /// <summary>Tout sauf le layer Fruit : ce qui compte comme décor pour les projectiles et le jus.</summary>
    public static int EnvironmentMask
    {
        get { return FruitLayer < 0 ? ~0 : ~(1 << FruitLayer); }
    }

    /// <summary>Explosion de fruit : jus, morceaux, flash et flaque au sol.</summary>
    public static void Burst(Vector3 center, Vector3 direction, Color juice, Color flesh, float size = 1f)
    {
        GetRunner().Burst(center, direction, juice, flesh, size);
    }

    /// <summary>Tache de jus collée sur une surface.</summary>
    public static void Splat(Vector3 point, Vector3 normal, Color color, float size)
    {
        GetRunner().Splat(point, normal, color, size);
    }

    /// <summary>Tache de jus sur le sol sous un point (rien si le sol est trop loin).</summary>
    public static void GroundSplat(Vector3 from, Color color, float size)
    {
        if (Physics.Raycast(from, Vector3.down, out RaycastHit hit, 8f, EnvironmentMask, QueryTriggerInteraction.Ignore))
            GetRunner().Splat(hit.point, hit.normal, color, size);
    }

    /// <summary>Forme qui gonfle puis disparaît (flash d'explosion, onde de choc quand flat = true).</summary>
    public static void Puff(Vector3 position, Color color, float startSize, float endSize, float duration, bool flat = false)
    {
        GetRunner().Puff(position, color, startSize, endSize, duration, flat);
    }

    /// <summary>Crée un objet visuel coloré sans collider. L'appelant le détruit.</summary>
    public static GameObject CreateVisual(Shape shape, Color color, Vector3 scale, Transform parent = null)
    {
        EnsureAssets();

        GameObject go = new GameObject("JuiceVisual");
        go.transform.SetParent(parent, false);
        go.transform.localScale = scale;

        go.AddComponent<MeshFilter>().sharedMesh = shape == Shape.Sphere ? sphereMesh : cubeMesh;

        MeshRenderer r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = baseMaterial;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        SetColor(r, color);

        return go;
    }

    public static void SetColor(Renderer renderer, Color color)
    {
        renderer.GetPropertyBlock(block);
        block.SetColor(BaseColorId, color);
        block.SetColor(ColorId, color);
        renderer.SetPropertyBlock(block);
    }

    /// <summary>Variation légère de teinte/luminosité pour que le jus ne soit pas uniforme.</summary>
    public static Color Vary(Color color, float amount = 0.18f)
    {
        Color.RGBToHSV(color, out float h, out float s, out float v);
        v = Mathf.Clamp01(v * Random.Range(1f - amount, 1f + amount * 0.6f));
        s = Mathf.Clamp01(s * Random.Range(1f - amount * 0.5f, 1f + amount * 0.3f));
        return Color.HSVToRGB(h, s, v);
    }

    // ---------- interne ----------

    static JuiceFxRunner GetRunner()
    {
        if (runner == null)
        {
            EnsureAssets();
            GameObject go = new GameObject("[JuiceFx]");
            runner = go.AddComponent<JuiceFxRunner>();
        }

        return runner;
    }

    static void EnsureAssets()
    {
        if (sphereMesh != null && cubeMesh != null && baseMaterial != null)
            return;

        GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        sphere.SetActive(false);
        sphereMesh = sphere.GetComponent<MeshFilter>().sharedMesh;
        Material source = sphere.GetComponent<MeshRenderer>().sharedMaterial;
        Object.Destroy(sphere);

        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.SetActive(false);
        cubeMesh = cube.GetComponent<MeshFilter>().sharedMesh;
        Object.Destroy(cube);

        // Matériau de la pipeline en cours (URP Lit ici). Peu brillant : trop de brillance reflète
        // le sol clair et délave les couleurs sombres (une aubergine virait au rose).
        baseMaterial = new Material(source);
        if (baseMaterial.HasProperty("_Smoothness"))
            baseMaterial.SetFloat("_Smoothness", 0.25f);
        if (baseMaterial.HasProperty("_Metallic"))
            baseMaterial.SetFloat("_Metallic", 0f);
    }
}
