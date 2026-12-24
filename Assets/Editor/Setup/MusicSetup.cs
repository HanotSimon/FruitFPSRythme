using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// La musique composée par code : le morceau de démonstration (avec ses beats) et la boucle des menus.
/// La partition se trouve dans Assets/Editor/Musique/SongPulpRiff.cs et SongMenuLoop.cs.
/// </summary>
public static class MusicSetup
{
    const string DemoTitle = "Pulp Riff (démo)";
    const string DemoFolder = "Assets/StreamingAssets/Exemples/" + DemoTitle + "/";
    const string DemoWav = DemoFolder + DemoTitle + ".wav";
    const string DemoBeats = DemoFolder + "beats.txt";
    const string LoopPath = "Assets/Sounds/Musique/MenuLoop.wav";

    /// <summary>Fabrique seulement les fichiers qui manquent, puis branche la musique du menu.</summary>
    public static void Run(GameAssets assets)
    {
        Generate(false);
        Import();

        if (assets.menuMusic == null)
        {
            assets.menuMusic = AssetDatabase.LoadAssetAtPath<AudioClip>(LoopPath);
            EditorUtility.SetDirty(assets);
        }

        AssetDatabase.SaveAssets();
    }

    /// <summary>Recompose tout : à lancer après avoir modifié une partition. Compte quelques minutes.</summary>
    [MenuItem("Pulp Riff/Générer la musique", priority = 40)]
    static void RegenerateAll()
    {
        if (Generate(true))
            Run(ProjectSetup.LoadAssets());
    }

    static bool Generate(bool replace)
    {
        try
        {
            if (replace || !File.Exists(DemoWav) || !File.Exists(DemoBeats))
            {
                Directory.CreateDirectory(DemoFolder);
                SongScore score = new SongScore(SongPulpRiff.Sections, SongPulpRiff.Bpm, SongPulpRiff.LeadIn);
                SongFiles.WriteWav(DemoWav, SongStudio.Render(score, (text, done) => Show(text, done * 0.7f)));
                SongFiles.WriteBeats(DemoBeats, score);
            }

            if (replace || !File.Exists(LoopPath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(LoopPath));
                SongFiles.WriteWav(LoopPath, SongMenuLoop.Render((text, done) => Show(text, 0.7f + done * 0.3f)));
            }

            return true;
        }
        catch (FormatException e)
        {
            // Une case en trop ou en moins dans la partition : le message dit exactement où.
            Debug.LogError("Partition à corriger. " + e.Message);
            return false;
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }

    static void Show(string text, float done)
    {
        EditorUtility.DisplayProgressBar("Pulp Riff : la musique", text, done);
    }

    static void Import()
    {
        AssetDatabase.Refresh();

        AudioImporter importer = AssetImporter.GetAtPath(LoopPath) as AudioImporter;
        // userData retient que le réglage est fait : on ne touche plus à ce que Simon changerait ensuite.
        if (importer == null || importer.userData == "pulp")
            return;

        AudioImporterSampleSettings settings = importer.defaultSampleSettings;
        settings.loadType = AudioClipLoadType.Streaming;
        settings.compressionFormat = AudioCompressionFormat.Vorbis;
        settings.quality = 0.7f;
        settings.preloadAudioData = true;
        settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
        importer.defaultSampleSettings = settings;
        importer.loadInBackground = true;
        importer.userData = "pulp";
        importer.SaveAndReimport();
    }
}
