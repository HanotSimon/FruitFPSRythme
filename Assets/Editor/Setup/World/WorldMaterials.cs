using UnityEditor;
using UnityEngine;

/// <summary>
/// Crée les matériaux du décor (sol, blocs, ciel) et les range dans <see cref="GameAssets"/>.
/// Relançable : un matériau déjà là garde les réglages faits à la main.
/// </summary>
public static class WorldMaterials
{
    const string Folder = "Assets/Materials/Pulp/";

    public static void Run(GameAssets assets)
    {
        // Les valeurs de départ sont celles écrites dans les shaders.
        assets.floorMaterial = Prepare(assets.floorMaterial, "Sol", "Pulp/Floor");
        assets.blockMaterial = Prepare(assets.blockMaterial, "Bloc", "Pulp/Block");
        assets.skyMaterial = Prepare(assets.skyMaterial, "Ciel", "Pulp/Sky");
        EditorUtility.SetDirty(assets);
    }

    static Material Prepare(Material current, string name, string shader)
    {
        // Matériau choisi à la main dans GameAssets : on le garde.
        if (current != null)
            return current;

        return ProjectSetup.LoadOrCreateMaterial(Folder + name + ".mat", shader);
    }
}
