using System.Collections.Generic;
using UnityEngine;

/// <summary>Le sol et les murs d'une arène générée, dans la scène. Se reconstruit sur place sans rien laisser derrière lui.</summary>
public class ArenaView : MonoBehaviour
{
    Mesh floorMesh;
    Mesh bodyMesh;
    MeshRenderer floorRenderer;
    MeshRenderer bodyRenderer;
    Transform colliders;
    GameObject prefabCopy;
    readonly List<Mesh> colliderMeshes = new List<Mesh>();
    MapLook look;
    Material bodyMaterial;

    public void Setup(MapLook mapLook)
    {
        look = mapLook;
    }

    /// <summary>Construit l'arène générée décrite par ces réglages.</summary>
    public void Show(ArenaSettings arena, bool editing)
    {
        Clear();

        if (floorMesh == null)
        {
            floorMesh = new Mesh { name = "Sol" };
            bodyMesh = new Mesh { name = "Murs" };
            floorRenderer = CreatePart("Sol", floorMesh, look.Floor);
            bodyMaterial = look.Take(GameAssets.Instance != null ? GameAssets.Instance.blockMaterial : null, null);
            bodyRenderer = CreatePart("Murs", bodyMesh, bodyMaterial);
        }

        ArenaBuilder.Floor(arena).Fill(floorMesh);
        ArenaBuilder.Body(arena).Fill(bodyMesh);
        floorRenderer.enabled = bodyRenderer.enabled = true;

        colliders = new GameObject("Collisions").transform;
        colliders.SetParent(transform, false);
        ArenaBuilder.AddColliders(colliders, arena, editing, colliderMeshes);
    }

    /// <summary>Remplace l'arène générée par une arène faite dans Unity.</summary>
    public void Show(GameObject arenaInScene)
    {
        Clear();
        prefabCopy = arenaInScene;
    }

    MeshRenderer CreatePart(string partName, Mesh mesh, Material material)
    {
        GameObject part = new GameObject(partName);
        part.transform.SetParent(transform, false);
        part.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer view = part.AddComponent<MeshRenderer>();
        view.sharedMaterial = material;
        // Le sol et les murs reçoivent les ombres mais n'en font pas : l'arène reste claire partout.
        view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return view;
    }

    void Clear()
    {
        if (floorRenderer != null)
            floorRenderer.enabled = bodyRenderer.enabled = false;

        // Destroy n'agit qu'en fin d'image : on désactive d'abord pour que rien ne se cogne dans l'ancienne arène.
        if (colliders != null)
        {
            colliders.gameObject.SetActive(false);
            Destroy(colliders.gameObject);
        }

        if (prefabCopy != null)
        {
            prefabCopy.SetActive(false);
            Destroy(prefabCopy);
        }

        foreach (Mesh mesh in colliderMeshes)
            Destroy(mesh);
        colliderMeshes.Clear();
    }

    void OnDestroy()
    {
        foreach (Mesh mesh in colliderMeshes)
            Destroy(mesh);
        Destroy(floorMesh);
        Destroy(bodyMesh);
        if (look != null)
            look.Release(bodyMaterial);
    }
}
