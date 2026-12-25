using System.Collections.Generic;
using UnityEngine;

/// <summary>Enveloppe de lumière dessinée autour d'un objet, sans rien changer à l'objet lui-même.</summary>
public class GlowOutline
{
    static readonly List<MeshFilter> filters = new List<MeshFilter>();
    readonly Material material;

    /// <param name="fill">Lumière au centre des formes, de 0 (contours seuls) à 1.</param>
    public GlowOutline(Color color, float strength, float fill, float inflate)
    {
        Material source = GlowMaterials.Get(GlowShape.Shell);
        if (source == null)
            return;

        material = new Material(source) { name = "Contour du créateur" };
        material.SetColor(GlowMaterials.BaseColor, color);
        material.SetFloat(GlowMaterials.Intensity, strength);
        material.SetFloat("_RimFill", fill);
        material.SetFloat("_RimPower", 2f);
        material.SetFloat("_Inflate", inflate);
        material.SetFloat("_SoftDistance", 0f);
        material.SetFloat("_NearFade", 0f);
        material.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Back);
    }

    public Material Material => material;

    public void SetStrength(float strength)
    {
        if (material != null)
            material.SetFloat(GlowMaterials.Intensity, strength);
    }

    public void Draw(GameObject target)
    {
        if (material == null || target == null)
            return;

        RenderParams look = new RenderParams(material) { shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off, receiveShadows = false };
        target.GetComponentsInChildren(filters);
        foreach (MeshFilter filter in filters)
        {
            Mesh mesh = filter.sharedMesh;
            if (mesh == null || !filter.TryGetComponent(out MeshRenderer view) || !view.enabled)
                continue;
            // Une lueur n'a pas besoin de contour.
            if (view.sharedMaterial != null && view.sharedMaterial.renderQueue >= 3000)
                continue;

            for (int i = 0; i < mesh.subMeshCount; i++)
                Graphics.RenderMesh(look, mesh, i, filter.transform.localToWorldMatrix);
        }
    }

    public void Destroy()
    {
        if (material != null)
            Object.Destroy(material);
    }
}
