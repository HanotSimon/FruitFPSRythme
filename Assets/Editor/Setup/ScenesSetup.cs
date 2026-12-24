using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Crée les scènes du menu et du créateur (presque vides : tout s'y construit par code),
/// et règle le build : ordre des scènes, nom du jeu, icône, plein écran.
/// Une scène qui existe déjà n'est pas refaite : on y ajoute seulement ce qui manque.
/// </summary>
public static class ScenesSetup
{
    const string Folder = "Assets/Scenes/";
    const string IconPath = "Assets/UI/Icone.png";

    public static void Run()
    {
        string before = SceneManager.GetActiveScene().path;

        Prepare(GameSession.MenuScene, "Menu", "MainMenu");
        Prepare(GameSession.CreatorScene, "Créateur", "CreatorView", "CreatorUI");

        // Le menu en premier : c'est la scène qui s'ouvre au lancement du jeu.
        EditorBuildSettings.scenes = new[] { GameSession.MenuScene, GameSession.PlayScene, GameSession.CreatorScene }
            .Where(name => File.Exists(PathOf(name)))
            .Select(name => new EditorBuildSettingsScene(PathOf(name), true))
            .ToArray();

        PrepareBuild();

        if (!string.IsNullOrEmpty(before) && File.Exists(before))
            EditorSceneManager.OpenScene(before);
    }

    static string PathOf(string scene)
    {
        return Folder + scene + ".unity";
    }

    static void Prepare(string sceneName, string objectName, params string[] components)
    {
        foreach (string name in components)
        {
            if (Type.GetType(name + ", Assembly-CSharp") == null)
            {
                Debug.LogError("Scène " + sceneName + " pas créée : script introuvable, " + name);
                return;
            }
        }

        string path = PathOf(sceneName);
        Scene scene = File.Exists(path)
            ? EditorSceneManager.OpenScene(path)
            : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        if (UnityEngine.Object.FindAnyObjectByType<Camera>() == null)
        {
            GameObject camera = new GameObject("Main Camera") { tag = "MainCamera" };
            camera.transform.position = new Vector3(0f, 6f, -18f);
            Camera view = camera.AddComponent<Camera>();
            view.nearClipPlane = 0.1f;
            view.farClipPlane = 1500f;
            view.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            camera.AddComponent<AudioListener>();
        }

        if (UnityEngine.Object.FindAnyObjectByType<Light>() == null)
        {
            Light sun = new GameObject("Directional Light").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        if (UnityEngine.Object.FindAnyObjectByType<Volume>() == null)
        {
            Volume volume = new GameObject("Global Volume").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = GameplayProfile();
        }

        foreach (string name in components)
        {
            Type type = Type.GetType(name + ", Assembly-CSharp");
            if (UnityEngine.Object.FindAnyObjectByType(type) != null)
                continue;

            GameObject holder = GameObject.Find(objectName);
            if (holder == null)
                holder = new GameObject(objectName);
            holder.AddComponent(type);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, path);
    }

    // Le même post-traitement partout : on reprend celui de la scène de jeu.
    static VolumeProfile GameplayProfile()
    {
        foreach (string dependency in AssetDatabase.GetDependencies(PathOf(GameSession.PlayScene), false))
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(dependency);
            if (profile != null)
                return profile;
        }

        return null;
    }

    // Aucune scène n'a de brouillard (ce sont les maps qui le règlent) : sans ça, Unity le retirerait du build.
    static void KeepFog()
    {
        SerializedObject graphics = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
        graphics.FindProperty("m_FogStripping").intValue = 1;
        graphics.FindProperty("m_FogKeepLinear").boolValue = true;
        graphics.FindProperty("m_FogKeepExp").boolValue = true;
        graphics.FindProperty("m_FogKeepExp2").boolValue = true;
        graphics.ApplyModifiedPropertiesWithoutUndo();
    }

    static void PrepareBuild()
    {
        PlayerSettings.productName = "Pulp Riff";
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.defaultIsNativeResolution = true;
        PlayerSettings.resizableWindow = true;
        KeepFog();

        TextureImporter importer = AssetImporter.GetAtPath(IconPath) as TextureImporter;
        if (importer == null)
            return;

        if (importer.textureCompression != TextureImporterCompression.Uncompressed || importer.mipmapEnabled)
        {
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }

        Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
    }
}
