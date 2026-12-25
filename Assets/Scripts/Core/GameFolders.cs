using System;
using System.IO;
using UnityEngine;

/// <summary>
/// Le dossier du jeu chez le joueur : Documents\FruitFPSRythme.
/// C'est le même pour l'éditeur Unity et pour le build : une map créée dans l'un se retrouve dans l'autre.
/// </summary>
public static class GameFolders
{
    const string FolderName = "FruitFPSRythme";

    static string root;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        root = null;
    }

    public static string Root
    {
        get
        {
            if (root == null)
                root = FindRoot();
            return root;
        }
    }

    /// <summary>Windows a refusé Documents : le jeu range tout dans son dossier privé. Le menu prévient le joueur.</summary>
    public static bool IsFallback { get; private set; }

    /// <summary>Un sous-dossier par morceau : le fichier audio et le .txt des beats.</summary>
    public static string Music => Path.Combine(Root, "Musiques");

    /// <summary>Un fichier .json par map.</summary>
    public static string Maps => Path.Combine(Root, "Maps");

    /// <summary>Musiques et maps fournies avec le jeu, dans Assets/StreamingAssets/Exemples.</summary>
    public static string Examples => Path.Combine(Application.streamingAssetsPath, "Exemples");

    /// <summary>Crée les dossiers s'ils n'existent pas encore. Sans effet si Windows refuse l'écriture.</summary>
    public static void EnsureExist()
    {
        try
        {
            Directory.CreateDirectory(Music);
            Directory.CreateDirectory(Maps);
        }
        catch (Exception e)
        {
            Debug.LogWarning("Impossible de créer les dossiers du jeu : " + e.Message);
        }
    }

    /// <summary>Ouvre un dossier dans l'explorateur Windows.</summary>
    public static void Open(string path)
    {
        try
        {
            Directory.CreateDirectory(path);
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            // Directement l'explorateur : il accepte tous les noms, même avec des accents, des # ou des %.
            System.Diagnostics.Process.Start("explorer.exe", "\"" + Path.GetFullPath(path) + "\"")?.Dispose();
#else
            Application.OpenURL(new Uri(path).AbsoluteUri);
#endif
        }
        catch (Exception e)
        {
            Debug.LogWarning("Impossible d'ouvrir le dossier " + path + " : " + e.Message);
        }
    }

    // Windows peut interdire l'écriture dans Documents (accès contrôlé aux dossiers) :
    // on se rabat alors sur le dossier privé du jeu, pour que tout continue de marcher.
    static string FindRoot()
    {
        string documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

        if (!string.IsNullOrEmpty(documents))
        {
            string folder = Path.Combine(documents, FolderName);
            if (CanWrite(folder))
                return folder;
        }

        IsFallback = true;
        return Path.Combine(Application.persistentDataPath, FolderName);
    }

    static bool CanWrite(string folder)
    {
        try
        {
            Directory.CreateDirectory(folder);
            string probe = Path.Combine(folder, ".ecriture");
            File.WriteAllText(probe, "ok");
            File.Delete(probe);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }
}
