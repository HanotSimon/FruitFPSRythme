using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

/// <summary>Les options du joueur, telles qu'elles sont écrites dans options.json.</summary>
[Serializable]
public class SettingsData
{
    [JsonProperty("sensibilite")] public float sensitivity = 1f;
    [JsonProperty("volumeMusique")] public float musicVolume = 0.75f;
    [JsonProperty("volumeEffets")] public float sfxVolume = 0.85f;

    [JsonProperty("champDeVision")] public float fieldOfView = 70f;
    [JsonProperty("tremblementsCamera")] public float cameraShake = 1f;
    [JsonProperty("pleinEcran")] public bool fullscreen = true;

    [JsonProperty("zoneDeTolerance")] public bool showTolerance = true;
    [JsonProperty("aideDesTouches")] public bool showKeys = true;
    /// <summary>Secondes pendant lesquelles un cercle est visible avant son beat.</summary>
    [JsonProperty("dureeDesCercles")] public float approachTime = 1.4f;
    /// <summary>Retard du son en millisecondes (casque Bluetooth...).</summary>
    [JsonProperty("latenceAudioMs")] public float audioLatencyMs = 0f;

    [JsonProperty("couleurs")] public Dictionary<string, Color> colors = new Dictionary<string, Color>();
    [JsonProperty("touches")] public Dictionary<string, string> keys = new Dictionary<string, string>();
}

/// <summary>
/// Accès aux options depuis tout le jeu. Après une modification, appeler <see cref="Apply"/> :
/// tout ce qui en dépend se met à jour tout de suite, même en pleine partie.
/// </summary>
public static class GameSettings
{
    static SettingsData current;

    /// <summary>Une option vient de changer.</summary>
    public static event Action Changed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        current = null;
        Changed = null;
    }

    static string FilePath => Path.Combine(GameFolders.Root, "options.json");

    public static SettingsData Current
    {
        get
        {
            if (current == null)
                current = Load();
            return current;
        }
    }

    /// <summary>Prévient le jeu qu'une option a changé, et l'enregistre si demandé.</summary>
    public static void Apply(bool save = true)
    {
        if (save)
            Save();
        Changed?.Invoke();
    }

    public static void ResetToDefaults()
    {
        current = new SettingsData();
        Apply();
    }

    static SettingsData Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonFiles.Read<SettingsData>(FilePath) ?? new SettingsData();
        }
        catch (Exception e)
        {
            Debug.LogWarning("Options illisibles, retour aux valeurs par défaut : " + e.Message);
        }

        return new SettingsData();
    }

    static void Save()
    {
        try
        {
            JsonFiles.Write(FilePath, Current);
        }
        catch (Exception e)
        {
            Debug.LogWarning("Options non enregistrées : " + e.Message);
        }
    }

    // ---------- Couleurs des beats ----------

    // Versions néon des couleurs d'origine du projet : rose pour le tir, bleu pour le dash, or pour le finisher.
    static readonly Dictionary<BeatAction, Color> DefaultColors = new Dictionary<BeatAction, Color>
    {
        { BeatAction.Shoot, new Color32(255, 70, 110, 255) },
        { BeatAction.Dash, new Color32(45, 205, 255, 255) },
        { BeatAction.Finisher, new Color32(255, 205, 60, 255) },
        { BeatAction.Scream, new Color32(255, 120, 30, 255) },
        { BeatAction.Chainsaw, new Color32(150, 255, 70, 255) }
    };

    static readonly string[] ActionNames = Enum.GetNames(typeof(BeatAction));

    public static Color DefaultColor(BeatAction action)
    {
        return DefaultColors.TryGetValue(action, out Color c) ? c : Color.white;
    }

    public static Color ColorOf(BeatAction action)
    {
        return Current.colors.TryGetValue(ActionNames[(int)action], out Color c) ? c : DefaultColor(action);
    }

    public static void SetColor(BeatAction action, Color color)
    {
        color.a = 1f;
        Current.colors[ActionNames[(int)action]] = color;
    }
}
