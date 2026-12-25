using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// La version à envoyer aux testeurs, sans les niveaux du projet ni leurs musiques, qui sont des morceaux du commerce.
/// Les niveaux sont retirés de GameAssets le temps du build, puis remis, même si le build échoue.
/// Le contenu est relu à la fin : si une de ces musiques s'y trouve encore, le build est effacé et aucun zip n'est créé.
/// </summary>
public static class TestBuild
{
    const string OutputFolder = "Builds";
    const string Suffix = "-test";

    [MenuItem("Pulp Riff/Construire la version test (sans les musiques du commerce)", priority = 60)]
    public static void Run()
    {
        GameAssets assets = ProjectSetup.LoadAssets();
        byte[] originalAssets = File.ReadAllBytes(ProjectSetup.AssetsPath);
        LevelData[] originalLevels = assets.levels;
        string originalVersion = PlayerSettings.bundleVersion;
        HashSet<string> forbidden = SongsOf(originalLevels);

        string version = originalVersion + Suffix;
        string name = "PulpRiff-" + version;
        string folder = Path.Combine(OutputFolder, name);
        string zip = folder + ".zip";

        try
        {
            Directory.CreateDirectory(OutputFolder);
            if (Directory.Exists(folder))
                Directory.Delete(folder, true);
            File.Delete(zip);

            assets.levels = Array.Empty<LevelData>();
            EditorUtility.SetDirty(assets);
            PlayerSettings.bundleVersion = version;
            AssetDatabase.SaveAssets();

            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = Path.Combine(folder, "PulpRiff.exe"),
                target = BuildTarget.StandaloneWindows64,
                // Le contrôle du contenu a besoin de la liste complète : pas de morceau repris d'un ancien build.
                options = BuildOptions.CleanBuildCache
            });

            if (report.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError("Version test : le build a échoué (" + report.summary.totalErrors + " erreurs).");
                return;
            }

            List<string> content = report.packedAssets.SelectMany(p => p.contents).Select(c => c.sourceAssetPath).Distinct().ToList();
            List<string> found = content.Where(forbidden.Contains).ToList();
            if (content.Count == 0 || found.Count > 0)
            {
                Directory.Delete(folder, true);
                Debug.LogError(found.Count > 0
                    ? "Version test annulée, des musiques du commerce sont encore dans le build : " + string.Join(", ", found)
                    : "Version test annulée : impossible de contrôler le contenu du build.");
                return;
            }

            // Fichiers de débogage d'Unity, inutiles aux joueurs.
            foreach (string extra in Directory.GetDirectories(folder, "*DoNotShip*"))
                Directory.Delete(extra, true);

            File.WriteAllText(Path.Combine(folder, "LISEZ-MOI.txt"), ReadMe(version), new System.Text.UTF8Encoding(true));
            ZipFile.CreateFromDirectory(folder, zip, System.IO.Compression.CompressionLevel.Optimal, true);
            Debug.Log("Version test prête : " + Path.GetFullPath(zip) + " (" + new FileInfo(zip).Length / (1024 * 1024) + " Mo)");
        }
        finally
        {
            // Le build recharge les assets : « assets » n'existe plus ici, on remet donc le fichier d'origine.
            PlayerSettings.bundleVersion = originalVersion;
            AssetDatabase.SaveAssets();
            File.WriteAllBytes(ProjectSetup.AssetsPath, originalAssets);
            AssetDatabase.ImportAsset(ProjectSetup.AssetsPath, ImportAssetOptions.ForceUpdate);
            if (ProjectSetup.LoadAssets().levels.Length != originalLevels.Length)
                Debug.LogError("Version test : les niveaux n'ont pas été remis dans " + ProjectSetup.AssetsPath + ". Récupère ce fichier avec git.");
        }
    }

    // Les niveaux, leurs beatmaps et leurs musiques.
    static HashSet<string> SongsOf(LevelData[] levels)
    {
        HashSet<string> paths = new HashSet<string>();
        foreach (LevelData level in levels)
        {
            if (level == null || level.beatmap == null)
                continue;

            paths.Add(AssetDatabase.GetAssetPath(level));
            paths.Add(AssetDatabase.GetAssetPath(level.beatmap));
            if (level.beatmap.musicClip != null)
                paths.Add(AssetDatabase.GetAssetPath(level.beatmap.musicClip));
        }

        return paths;
    }

    static string ReadMe(string version)
    {
        return string.Join("\r\n",
            "PULP RIFF, version " + version,
            "",
            "Merci de tester !",
            "",
            "LANCER LE JEU",
            "1. Dézippe tout le dossier (ne lance pas le jeu depuis le zip).",
            "2. Lance PulpRiff.exe.",
            "3. Si Windows affiche « Windows a protégé votre ordinateur » : Informations complémentaires, puis Exécuter quand même.",
            "",
            "PAR OÙ COMMENCER",
            "- Jouer > Pulp Riff : la démo",
            "- Création de maps > Nouvelle map > Surprends-moi",
            "- Casque sans fil : Options > Son > Mesurer le décalage",
            "",
            "TES FICHIERS",
            "Tes maps et tes musiques sont dans Documents\\FruitFPSRythme.",
            "",
            "UN BUG ?",
            "Dis ce que tu faisais, le numéro de version, et joins ce fichier (colle le chemin dans l'Explorateur) :",
            "%USERPROFILE%\\AppData\\LocalLow\\" + PlayerSettings.companyName + "\\" + PlayerSettings.productName + "\\Player.log",
            "");
    }
}
