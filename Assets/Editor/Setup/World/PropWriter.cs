using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Transforme un plan (<see cref="Prop"/>) en vrai prefab : meshes, matériaux, collisions.
/// Un prefab déjà là n'est pas touché (il a pu être réglé à la main), seuls ses meshes sont remis à jour.
/// </summary>
public class PropWriter
{
    public const string PrefabFolder = "Assets/Prefabs/Pulp/";
    const string MeshFolder = "Assets/Models/Pulp/";
    const string MaterialFolder = "Assets/Materials/Pulp/";

    readonly GameAssets assets;
    readonly bool overwrite;
    readonly Dictionary<Finish, Material> materials = new Dictionary<Finish, Material>();

    /// <param name="overwrite">Vrai : refait aussi les prefabs existants (les réglages faits à la main dessus sont perdus).</param>
    public PropWriter(GameAssets assets, bool overwrite)
    {
        this.assets = assets;
        this.overwrite = overwrite;
        Directory.CreateDirectory(PrefabFolder);
        Directory.CreateDirectory(MeshFolder);
        Directory.CreateDirectory(MaterialFolder);
    }

    // ---------- Matériaux ----------

    /// <summary>Le matériau d'une finition, créé au besoin. Ses réglages ne sont écrits qu'à la création.</summary>
    public Material MaterialOf(Finish finish)
    {
        if (materials.TryGetValue(finish, out Material found))
            return found;

        Material material = assets.blockMaterial;
        if (finish != Finish.Ambience)
        {
            PropPalette.Look look = PropPalette.Of(finish);
            string path = MaterialFolder + look.material + ".mat";
            bool isNew = AssetDatabase.LoadAssetAtPath<Material>(path) == null;
            material = ProjectSetup.LoadOrCreateMaterial(path, "Pulp/Block");
            if (material != null && isNew)
            {
                material.SetColor("_BaseColor", look.surface);
                material.SetColor("_NeonColor", look.neon);
                material.SetFloat("_NeonIntensity", look.intensity);
                material.SetFloat("_Smoothness", look.smoothness);
                material.SetFloat("_Equalizer", look.equalizer);
                EditorUtility.SetDirty(material);
            }
        }

        materials[finish] = material;
        return material;
    }

    // ---------- Prefab ----------

    /// <summary>Enregistre l'objet et rend son prefab.</summary>
    /// <param name="wire">Ajoute les composants du jeu sur la racine. Appelé seulement quand le prefab est (re)fait.</param>
    public GameObject Write(string id, Prop prop, System.Action<GameObject> wire)
    {
        Dictionary<string, Mesh> meshes = WriteMeshes(id, prop);

        string path = PrefabFolder + id + ".prefab";
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null && !overwrite)
            return existing;

        GameObject root = new GameObject(prop.name);
        try
        {
            Build(root, prop, meshes);
            wire?.Invoke(root);
            return PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    void Build(GameObject root, Prop prop, Dictionary<string, Mesh> meshes)
    {
        // La zone qui réagit d'abord : les composants du jeu la cherchent sur la racine.
        bool hasTrigger = prop.triggerSize != Vector3.zero;
        if (hasTrigger)
        {
            BoxCollider zone = root.AddComponent<BoxCollider>();
            zone.isTrigger = true;
            zone.center = prop.triggerCenter;
            zone.size = prop.triggerSize;
        }

        Dictionary<PropPart, Transform> made = new Dictionary<PropPart, Transform>();
        foreach (PropPart part in prop.parts)
        {
            GameObject go = root;
            if (part != prop.Body)
            {
                go = new GameObject(part.name);
                Transform parent = part.parent != null && part.parent != prop.Body ? made[part.parent] : root.transform;
                go.transform.SetParent(parent, false);
                go.transform.localPosition = part.position;
                go.transform.localRotation = Quaternion.Euler(part.euler);
            }

            made[part] = go.transform;
            if (part.mesh.IsEmpty)
                continue;

            go.AddComponent<MeshFilter>().sharedMesh = meshes[part.name];
            go.AddComponent<MeshRenderer>().sharedMaterial = MaterialOf(part.finish);
        }

        for (int i = 0; i < prop.solids.Count; i++)
        {
            PropSolid solid = prop.solids[i];
            // À part de la zone qui réagit : le joueur doit pouvoir toucher l'une sans l'autre.
            GameObject holder = root;
            if (hasTrigger || solid.euler != Vector3.zero || solid.shape != null)
            {
                holder = new GameObject("Collision " + (i + 1));
                holder.transform.SetParent(root.transform, false);
            }

            if (solid.shape != null)
            {
                MeshCollider shape = holder.AddComponent<MeshCollider>();
                shape.convex = solid.convex;
                shape.sharedMesh = meshes["Collision " + (i + 1)];
                continue;
            }

            BoxCollider box = holder.AddComponent<BoxCollider>();
            box.size = solid.size;
            if (holder == root)
            {
                box.center = solid.center;
            }
            else
            {
                holder.transform.localPosition = solid.center;
                holder.transform.localRotation = Quaternion.Euler(solid.euler);
            }
        }
    }

    // ---------- Meshes ----------

    // Un fichier par objet, avec tous ses morceaux dedans. Un mesh déjà là est rempli sur place : les prefabs le gardent.
    Dictionary<string, Mesh> WriteMeshes(string id, Prop prop)
    {
        string path = MeshFolder + id + ".asset";
        Dictionary<string, Mesh> old = new Dictionary<string, Mesh>();
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
        {
            if (asset is Mesh mesh)
                old[mesh.name] = mesh;
        }

        Dictionary<string, Mesh> result = new Dictionary<string, Mesh>();
        bool hasFile = old.Count > 0;
        bool grown = false;
        Mesh main = null;

        foreach (PropPart part in prop.parts)
        {
            if (!part.mesh.IsEmpty)
                Save(part.name, part.mesh);
        }

        for (int i = 0; i < prop.solids.Count; i++)
        {
            if (prop.solids[i].shape != null)
                Save("Collision " + (i + 1), prop.solids[i].shape);
        }

        // Écrit tout de suite : le prefab qui suit doit pouvoir citer les nouveaux meshes.
        if (grown)
            AssetDatabase.SaveAssetIfDirty(main);
        return result;

        void Save(string key, MeshBuilder builder)
        {
            // Unity donne toujours au premier mesh le nom du fichier : autant le lui donner nous-mêmes, pour le retrouver.
            string name = main == null ? id : key;
            if (old.TryGetValue(name, out Mesh mesh) && mesh != null)
            {
                builder.Fill(mesh);
                EditorUtility.SetDirty(mesh);
            }
            else
            {
                mesh = builder.ToMesh(name);
                if (hasFile)
                    AssetDatabase.AddObjectToAsset(mesh, path);
                else
                    AssetDatabase.CreateAsset(mesh, path);
                hasFile = true;
                grown = true;
            }

            if (main == null)
                main = mesh;
            result[key] = mesh;
        }
    }

    // ---------- Aide pour brancher les composants ----------

    /// <summary>Règle un champ privé d'un composant, comme dans l'inspecteur.</summary>
    public static void Set(Component component, string field, object value)
    {
        SerializedObject data = new SerializedObject(component);
        SerializedProperty property = data.FindProperty(field);
        if (property == null)
        {
            Debug.LogError("Champ introuvable : " + component.GetType().Name + "." + field);
            return;
        }

        switch (value)
        {
            case float number: property.floatValue = number; break;
            case int number: property.intValue = number; break;
            case Transform[] list:
                property.arraySize = list.Length;
                for (int i = 0; i < list.Length; i++)
                    property.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
                break;
            case Object reference: property.objectReferenceValue = reference; break;
            default: Debug.LogError("Type non géré pour " + field); break;
        }

        data.ApplyModifiedPropertiesWithoutUndo();
    }
}
