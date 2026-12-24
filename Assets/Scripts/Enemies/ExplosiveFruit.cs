using UnityEngine;

/// <summary>
/// Ce qui rend un fruit explosif reconnaissable de loin : une lueur rouge-orange qui bat de plus en plus vite près
/// du joueur, une mèche qui crépite sur la tête, un cercle lumineux aux pieds. Sa peau garde ses couleurs de fruit.
/// Ajouté par <see cref="FruitEnemy.MakeExplosive"/> ; l'explosion elle-même est dans <see cref="ChainReaction"/>.
/// </summary>
[DefaultExecutionOrder(50)]     // après la danse du fruit : la mèche suit la tête sans retard
public class ExplosiveFruit : MonoBehaviour
{
    static readonly Color Low = new Color(1f, 0.1f, 0.03f);
    static readonly Color High = new Color(1f, 0.5f, 0.08f);
    static readonly Color Cord = new Color(0.16f, 0.11f, 0.09f);

    const float FuseLength = 0.85f;
    const float CircleRadius = 2.6f;
    const float SparkRange = 45f;

    static Material shellMaterial;
    static Mesh circleMesh;
    static MaterialPropertyBlock block;

    FruitEnemy fruit;
    FruitAnatomy anatomy;
    Transform fuseBone;
    int shellIndex = -1;

    // Mèche et cercle vivent à part : la taille du fruit change sans arrêt, pas la leur.
    GameObject extras;
    Transform fuse;
    Transform tip;
    MeshRenderer tipRenderer;
    Transform circle;
    MeshRenderer circleRenderer;

    float phase;
    float nextSpark;
    bool lit;
    Vector3 scaleBeforeSwelling;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        shellMaterial = null;
        circleMesh = null;
        block = null;
    }

    public void Setup(FruitEnemy owner)
    {
        fruit = owner;
        anatomy = FruitAnatomy.Of(name);
        fuseBone = FruitAnatomy.FindBone(transform, anatomy.fuseBone);
        phase = Random.value * 6f;
        if (block == null)
            block = new MaterialPropertyBlock();

        AddShell();
        BuildExtras();
        LateUpdate();
    }

    void OnDestroy()
    {
        if (extras != null)
            Destroy(extras);
    }

    // ---------- Construction ----------

    // Une coque lumineuse par-dessus la peau : un deuxième matériau sur le même modèle.
    void AddShell()
    {
        Material shell = Shell();
        if (shell == null || fruit.Skin == null)
            return;

        Material[] materials = fruit.Skin.sharedMaterials;
        shellIndex = materials.Length;
        System.Array.Resize(ref materials, materials.Length + 1);
        materials[shellIndex] = shell;
        fruit.Skin.sharedMaterials = materials;
    }

    static Material Shell()
    {
        if (shellMaterial == null)
        {
            Material source = GlowMaterials.Get(GlowShape.Shell);
            if (source == null)
                return null;

            shellMaterial = new Material(source) { name = "Coque explosive" };
            shellMaterial.SetFloat("_Inflate", 0.07f);
            shellMaterial.SetFloat("_RimPower", 1.8f);
            shellMaterial.SetFloat("_RimFill", 0.16f);
        }

        return shellMaterial;
    }

    void BuildExtras()
    {
        extras = new GameObject("Mèche et cercle");

        fuse = new GameObject("Mèche").transform;
        fuse.SetParent(extras.transform, false);

        // Deux morceaux un peu pliés : ça ressemble à une corde, pas à un bâton.
        GameObject low = JuiceFx.CreateVisual(JuiceFx.Shape.Cube, Cord, new Vector3(0.12f, FuseLength * 0.55f, 0.12f), fuse);
        low.transform.localPosition = new Vector3(0f, FuseLength * 0.24f, 0f);
        GameObject high = JuiceFx.CreateVisual(JuiceFx.Shape.Cube, Cord, new Vector3(0.1f, FuseLength * 0.55f, 0.1f), fuse);
        high.transform.localPosition = new Vector3(0.1f, FuseLength * 0.7f, 0f);
        high.transform.localRotation = Quaternion.Euler(0f, 0f, -24f);

        GameObject ember = JuiceFx.CreateVisual(JuiceFx.Shape.Sphere, High, Vector3.one * 0.35f, fuse);
        tip = ember.transform;
        tip.localPosition = new Vector3(0.22f, FuseLength * 0.98f, 0f);
        tipRenderer = ember.GetComponent<MeshRenderer>();

        Material glow = GlowMaterials.Get(GlowShape.Full);
        if (glow != null)
            tipRenderer.sharedMaterial = glow;

        Material line = GlowMaterials.Get(GlowShape.Auto);
        if (line == null)
            return;

        GameObject go = new GameObject("Cercle");
        circle = go.transform;
        circle.SetParent(extras.transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = CircleMesh();
        circleRenderer = go.AddComponent<MeshRenderer>();
        circleRenderer.sharedMaterial = line;
        circleRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        circleRenderer.receiveShadows = false;
    }

    // Anneau plat de rayon 1. U constant hors de 0-1 : le shader le lit comme un trait sans bouts.
    static Mesh CircleMesh()
    {
        if (circleMesh != null)
            return circleMesh;

        const int segments = 48;
        const float halfWidth = 0.11f;
        Vector3[] vertices = new Vector3[(segments + 1) * 2];
        Vector2[] uv = new Vector2[vertices.Length];
        Vector3[] normals = new Vector3[vertices.Length];
        Color[] colors = new Color[vertices.Length];
        int[] triangles = new int[segments * 6];

        for (int i = 0; i <= segments; i++)
        {
            float angle = i * Mathf.PI * 2f / segments;
            Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            for (int side = 0; side < 2; side++)
            {
                int v = i * 2 + side;
                vertices[v] = direction * (1f + (side * 2 - 1) * halfWidth);
                uv[v] = new Vector2(3f, side);
                normals[v] = Vector3.up;
                colors[v] = Color.white;
            }
        }

        for (int i = 0; i < segments; i++)
        {
            int v = i * 2, t = i * 6;
            triangles[t] = v; triangles[t + 1] = v + 2; triangles[t + 2] = v + 1;
            triangles[t + 3] = v + 1; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
        }

        circleMesh = new Mesh { name = "Cercle explosif", vertices = vertices, uv = uv, normals = normals, colors = colors, triangles = triangles };
        return circleMesh;
    }

    // ---------- Vie ----------

    void LateUpdate()
    {
        if (extras == null)
            return;

        PlaceFuse();
        if (lit)
            return;     // la mort du fruit est animée par Swell

        PlayerController player = PlayerController.Instance;
        float distance = player != null ? Vector3.Distance(player.transform.position, transform.position) : 30f;

        // De un battement par seconde au loin à six quand on est tout près.
        float speed = Mathf.Lerp(6f, 1.1f, Mathf.InverseLerp(4f, 26f, distance));
        phase += Time.deltaTime * speed;
        float beat = 0.5f - 0.5f * Mathf.Cos(phase * Mathf.PI * 2f);
        beat *= beat;

        Color color = Color.Lerp(Low, High, beat);
        SetShell(color, Mathf.Lerp(0.55f, 2.8f, beat));

        tip.localScale = Vector3.one * Random.Range(0.26f, 0.44f);
        SetGlow(tipRenderer, High, 4f);
        Crackle(distance);

        if (circle != null)
        {
            bool visible = fruit.IsStanding;
            if (circleRenderer.enabled != visible)
                circleRenderer.enabled = visible;
            circle.position = transform.position + Vector3.up * 0.08f;
            circle.localScale = Vector3.one * (CircleRadius * Mathf.Lerp(1f, 1.12f, beat));
            SetGlow(circleRenderer, color, Mathf.Lerp(0.5f, 2.2f, beat));
        }
    }

    void PlaceFuse()
    {
        // On ne garde de l'os que son inclinaison : son orientation autour du fruit dépend du modèle.
        Quaternion pose = fuseBone != null
            ? Quaternion.FromToRotation(transform.up, fuseBone.up) * transform.rotation
            : transform.rotation;
        Vector3 origin = fuseBone != null ? fuseBone.position : transform.position + transform.up * (fruit.Size.height - 1f);
        fuse.SetPositionAndRotation(origin + pose * anatomy.fuseOffset, pose);
    }

    void Crackle(float distance)
    {
        if (Time.time < nextSpark || distance > SparkRange)
            return;

        nextSpark = Time.time + Random.Range(0.06f, 0.16f);
        Fx.Sparks(tip.position, Vector3.up + Random.insideUnitSphere * 0.8f, High, 2, 3.5f);
    }

    // ---------- Mise à feu ----------

    /// <summary>Le fruit est mort et va exploser : il gonfle, tremble et devient incandescent.</summary>
    /// <param name="progress">De 0 à 1, juste avant l'explosion.</param>
    public void Swell(float progress, Color color)
    {
        if (!lit)
        {
            lit = true;
            scaleBeforeSwelling = transform.localScale;
            if (fruit.Animator != null)
                fruit.Animator.speed = 0f;
            if (circleRenderer != null)
                circleRenderer.enabled = false;
        }

        float eased = 1f - (1f - progress) * (1f - progress);
        Vector3 shake = Random.insideUnitSphere * (0.05f * progress);
        transform.localScale = Vector3.Scale(scaleBeforeSwelling, Vector3.one * (1f + 0.26f * eased) + shake);

        SetShell(Color.Lerp(color, Color.white, progress * 0.5f), Mathf.Lerp(3f, 9f, progress));
        tip.localScale = Vector3.one * Mathf.Lerp(0.5f, 1.3f, progress);
        SetGlow(tipRenderer, color, 7f);
    }

    void SetShell(Color color, float intensity)
    {
        if (shellIndex < 0 || fruit.Skin == null)
            return;

        block.Clear();
        block.SetColor(GlowMaterials.BaseColor, NeonStyle.Glow(color, intensity));
        fruit.Skin.SetPropertyBlock(block, shellIndex);
    }

    static void SetGlow(Renderer target, Color color, float intensity)
    {
        block.Clear();
        block.SetColor(GlowMaterials.BaseColor, NeonStyle.Glow(color, intensity));
        target.SetPropertyBlock(block);
    }
}
