using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>Meilleur score de chaque map, gardé dans Documents\FruitFPSRythme\scores.json.</summary>
public static class BestScores
{
    // Lu une seule fois, puis gardé en mémoire.
    static Dictionary<string, int> scores;

    static string FilePath => Path.Combine(GameFolders.Root, "scores.json");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        scores = null;
    }

    static Dictionary<string, int> Scores => scores ?? (scores = Load());

    /// <summary>0 si la map n'a jamais été terminée.</summary>
    public static int Get(string mapId)
    {
        return !string.IsNullOrEmpty(mapId) && Scores.TryGetValue(mapId, out int score) ? score : 0;
    }

    /// <summary>Enregistre un score. Renvoie true si c'est un nouveau record.</summary>
    public static bool Submit(string mapId, int score)
    {
        if (string.IsNullOrEmpty(mapId) || score <= Get(mapId))
            return false;

        Scores[mapId] = score;
        Save();
        return true;
    }

    public static void Forget(string mapId)
    {
        if (!string.IsNullOrEmpty(mapId) && Scores.Remove(mapId))
            Save();
    }

    static Dictionary<string, int> Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonFiles.Read<Dictionary<string, int>>(FilePath) ?? new Dictionary<string, int>();
        }
        catch (Exception e)
        {
            Debug.LogWarning("Scores illisibles, on repart de zéro : " + e.Message);
            KeepDamagedFile();
        }

        return new Dictionary<string, int>();
    }

    // Mis de côté avant d'être remplacé : on peut encore y retrouver ses scores à la main.
    static void KeepDamagedFile()
    {
        try
        {
            File.Copy(FilePath, Path.Combine(GameFolders.Root, "scores abîmés.json"), true);
        }
        catch (Exception)
        {
            // Tant pis pour la copie : l'important est que le jeu continue.
        }
    }

    static void Save()
    {
        try
        {
            JsonFiles.Write(FilePath, Scores);
        }
        catch (Exception e)
        {
            Debug.LogWarning("Score non enregistré : " + e.Message);
        }
    }
}
