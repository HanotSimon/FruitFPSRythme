using UnityEngine;

/// <summary>
/// La partie visible d'un objet qui réagit (jump pad, wall boost) : elle s'écrase, se détend et respire.
/// Le collider n'est jamais touché : l'objet se joue toujours pareil.
/// </summary>
public class SpringBody
{
    static readonly int NeonIntensityId = Shader.PropertyToID("_NeonIntensity");

    const float Stiffness = 420f;
    const float Friction = 15f;

    readonly Transform part;
    readonly Vector3 restPosition;
    readonly Vector3 restScale;
    // Le bas de la pièce, dans son propre repère : elle s'écrase vers lui.
    readonly float foot;
    readonly Renderer[] renderers;
    readonly float[] neonIntensities;
    readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

    float squash;       // -1 = à plat, 0 = au repos, plus de 0 = étirée
    float squashSpeed;
    float shownLight = 1f;

    /// <param name="part">La pièce à animer. Vide : on anime l'image de l'objet lui-même (cas des cubes du niveau 2).</param>
    public SpringBody(GameObject owner, Transform part)
    {
        if (part == null)
            part = VisualOf(owner);

        this.part = part;
        restPosition = part.localPosition;
        restScale = part.localScale;

        MeshFilter filter = part.GetComponent<MeshFilter>();
        foot = filter != null && filter.sharedMesh != null ? filter.sharedMesh.bounds.min.y : 0f;

        renderers = part.GetComponentsInChildren<Renderer>();
        neonIntensities = new float[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
        {
            Material material = renderers[i].sharedMaterial;
            neonIntensities[i] = material != null && material.HasProperty(NeonIntensityId) ? material.GetFloat(NeonIntensityId) : -1f;
        }
    }

    static Transform VisualOf(GameObject owner)
    {
        // Un prefab en plusieurs morceaux : le premier morceau est celui qui bouge, la racine sert de socle.
        foreach (Transform child in owner.transform)
        {
            if (child.GetComponent<Renderer>() != null)
                return child;
        }

        MeshRenderer source = owner.GetComponent<MeshRenderer>();
        MeshFilter filter = owner.GetComponent<MeshFilter>();
        if (source == null || filter == null)
            return owner.transform;

        // L'image et le collider sont sur le même objet : on copie l'image sur un enfant, qu'on peut écraser sans danger.
        GameObject body = new GameObject("Corps");
        body.layer = owner.layer;
        body.transform.SetParent(owner.transform, false);
        body.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
        MeshRenderer copy = body.AddComponent<MeshRenderer>();
        copy.sharedMaterials = source.sharedMaterials;
        copy.shadowCastingMode = source.shadowCastingMode;
        copy.receiveShadows = source.receiveShadows;
        source.enabled = false;
        return body.transform;
    }

    /// <summary>Coup sur la pièce : 1 = complètement écrasée.</summary>
    public void Hit(float strength)
    {
        squash = -Mathf.Clamp01(strength);
        squashSpeed = 0f;
    }

    /// <summary>À appeler à chaque image.</summary>
    /// <param name="swell">Gonflement voulu au repos (0 = aucun, 0,1 = 10 % plus haut).</param>
    /// <param name="light">Force des néons par rapport à la normale.</param>
    public void Tick(float swell, float light, float dt)
    {
        // Ressort amorti, par petits pas pour rester stable même si l'image est longue.
        dt = Mathf.Min(dt, 0.05f);
        for (int i = 0; i < 4; i++)
        {
            squashSpeed += (-squash * Stiffness - squashSpeed * Friction) * dt * 0.25f;
            squash += squashSpeed * dt * 0.25f;
        }

        float height = Mathf.Max(0.12f, 1f + squash * 0.85f + swell);
        // Écrasée, elle s'élargit un peu : on sent la matière.
        float width = 1f - squash * 0.08f;
        part.localScale = new Vector3(restScale.x * width, restScale.y * height, restScale.z * width);
        part.localPosition = restPosition + part.localRotation * Vector3.up * (foot * restScale.y * (1f - height));

        SetLight(light + Mathf.Abs(squash) * 1.5f);
    }

    void SetLight(float value)
    {
        if (Mathf.Abs(value - shownLight) < 0.01f)
            return;

        shownLight = value;
        for (int i = 0; i < renderers.Length; i++)
        {
            if (neonIntensities[i] < 0f || renderers[i] == null)
                continue;

            // Au repos, plus de réglage à part : le rendu est regroupé avec le reste du décor.
            if (Mathf.Abs(value - 1f) < 0.01f)
            {
                renderers[i].SetPropertyBlock(null);
                continue;
            }

            block.SetFloat(NeonIntensityId, neonIntensities[i] * value);
            renderers[i].SetPropertyBlock(block);
        }
    }
}
