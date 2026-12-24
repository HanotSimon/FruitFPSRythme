using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Remplit la banque de sons (Assets/Resources/Sons.asset) avec les sons fabriqués par Assets/Editor/Sons.
/// Relançable : un clip, un volume ou une variation réglés à la main ne sont jamais remplacés.
/// </summary>
public static class AudioSetup
{
    const string BankPath = "Assets/Resources/Sons.asset";
    const string Folder = "Assets/Sounds/Generes/";

    // Les deux sons d'origine du projet : le tir raté et le fruit qui éclate.
    static readonly Dictionary<SoundId, string> OriginalSounds = new Dictionary<SoundId, string>
    {
        { SoundId.ShootOff, "Assets/Sounds/failsound.wav" },
        { SoundId.KillGood, "Assets/Sounds/killsound.mp3" }
    };

    /// <summary>Fabrique les sons s'ils manquent, règle leur import et complète la banque.</summary>
    public static void Run(GameAssets assets)
    {
        if (MissingFiles().Any() && !Generate(MissingFiles().ToArray()))
            return;

        AssetDatabase.Refresh();
        ImportAll();

        SoundBank bank = ProjectSetup.LoadOrCreate<SoundBank>(BankPath);
        Fill(bank);

        if (assets.sounds == null)
            assets.sounds = bank;

        EditorUtility.SetDirty(assets);
        AssetDatabase.SaveAssets();
    }

    /// <summary>À lancer après avoir modifié une recette (Assets/Editor/Sons/Recettes). Compte une à deux minutes.</summary>
    [MenuItem("Pulp Riff/Générer les sons", priority = 41)]
    static void RegenerateAll()
    {
        if (!Generate(null))
            return;

        // Les versions qu'aucune recette ne fabrique plus.
        HashSet<string> wanted = new HashSet<string>(SoundRecipes.All.SelectMany(FilesOf));
        foreach (string path in Directory.GetFiles(Folder, "*.wav").Select(p => p.Replace('\\', '/')))
        {
            if (!wanted.Contains(path))
                AssetDatabase.DeleteAsset(path);
        }

        Run(ProjectSetup.LoadAssets());
        Debug.Log("Sons générés dans " + Folder);
    }

    // ---------- Fabrication ----------

    static IEnumerable<string> FilesOf(SoundRecipes.Recipe recipe)
    {
        for (int i = 0; i < recipe.variants; i++)
            yield return Folder + SoundGenerator.FileName(recipe.name, i);
    }

    // Les sons dont au moins une version n'a pas de fichier.
    static IEnumerable<string> MissingFiles()
    {
        return SoundRecipes.All.Where(recipe => FilesOf(recipe).Any(path => !File.Exists(path))).Select(recipe => recipe.name);
    }

    /// <param name="only">Noms des sons à fabriquer, null pour tous.</param>
    /// <returns>Faux si on a annulé.</returns>
    static bool Generate(string[] only)
    {
        bool cancelled = false;
        try
        {
            SoundGenerator.GenerateAll(Folder, (done, sound) =>
            {
                cancelled = EditorUtility.DisplayCancelableProgressBar("Pulp Riff : les sons", sound, done);
                return !cancelled;
            }, only == null ? null : new Predicate<string>(only.Contains));
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        AssetDatabase.Refresh();
        return !cancelled;
    }

    // ---------- Import ----------

    static void ImportAll()
    {
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (string path in SoundRecipes.All.SelectMany(FilesOf))
                Import(path);
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }
    }

    // Décompressé et chargé d'avance : le son part à l'instant exact où on appuie.
    // Les sons placés dans le monde sont déjà en mono dans leur recette.
    static void Import(string path)
    {
        AudioImporter importer = AssetImporter.GetAtPath(path) as AudioImporter;
        if (importer == null)
            return;

        AudioImporterSampleSettings settings = importer.defaultSampleSettings;
        if (settings.loadType == AudioClipLoadType.DecompressOnLoad && settings.compressionFormat == AudioCompressionFormat.PCM
            && settings.preloadAudioData && !importer.loadInBackground)
            return;

        settings.loadType = AudioClipLoadType.DecompressOnLoad;
        settings.compressionFormat = AudioCompressionFormat.PCM;
        settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
        settings.preloadAudioData = true;
        importer.defaultSampleSettings = settings;
        importer.loadInBackground = false;
        importer.SaveAndReimport();
    }

    // ---------- Banque ----------

    static void Fill(SoundBank bank)
    {
        foreach (Mix mix in Mixes)
        {
            SoundEntry entry = bank.sounds.Find(sound => sound.id == mix.id);
            if (entry == null)
            {
                entry = new SoundEntry { id = mix.id, volume = mix.volume, pitchJitter = mix.pitchJitter };
                bank.sounds.Add(entry);
            }

            entry.name = mix.title;
            if (!HasCustomClip(entry))
                entry.clips = DefaultClips(mix.id);
        }

        // Rangés dans l'ordre du jeu : tir, dash, finisher...
        bank.sounds = bank.sounds.OrderBy(sound => sound.id).ToList();
        bank.Refresh();
        EditorUtility.SetDirty(bank);
    }

    // Un clip qui ne vient pas de nous : la case est à Simon, on n'y touche plus.
    static bool HasCustomClip(SoundEntry entry)
    {
        return entry.clips != null && entry.clips.Any(clip => clip != null
            && !AssetDatabase.GetAssetPath(clip).StartsWith(Folder, StringComparison.OrdinalIgnoreCase));
    }

    static AudioClip[] DefaultClips(SoundId id)
    {
        IEnumerable<string> paths;
        if (OriginalSounds.TryGetValue(id, out string original))
            paths = new[] { original };
        else
            paths = SoundRecipes.All.Where(recipe => recipe.name == id.ToString()).SelectMany(FilesOf);

        AudioClip[] clips = paths.Select(AssetDatabase.LoadAssetAtPath<AudioClip>).Where(clip => clip != null).ToArray();
        if (clips.Length == 0)
            Debug.LogWarning("Aucun son pour " + id);
        return clips;
    }

    // ---------- Dosage de départ ----------

    class Mix
    {
        public SoundId id;
        public string title;
        public float volume;
        public float pitchJitter;
    }

    static Mix Set(SoundId id, string title, float volume, float pitchJitter)
    {
        return new Mix { id = id, title = title + "  (" + id + ")", volume = volume, pitchJitter = pitchJitter };
    }

    // Volumes calculés d'après le volume ressenti de chaque fichier : ce qui récompense passe devant,
    // ce qu'on entend sans arrêt reste derrière. Peu de variation de hauteur sur les sons qui portent une note.
    static readonly Mix[] Mixes =
    {
        // Tir
        Set(SoundId.ShootOff, "Tir hors rythme", 0.91f, 0.04f),
        Set(SoundId.ShootGood, "Tir Good", 0.85f, 0.03f),
        Set(SoundId.ShootPerfect, "Tir Perfect", 0.84f, 0.01f),
        Set(SoundId.KillGood, "Fruit tué, Good", 0.71f, 0.06f),
        Set(SoundId.KillPerfect, "Fruit tué, Perfect", 0.87f, 0.02f),

        // Dash
        Set(SoundId.DashOff, "Dash hors rythme", 0.58f, 0.05f),
        Set(SoundId.DashGood, "Dash Good", 0.67f, 0.02f),
        Set(SoundId.DashPerfect, "Dash Perfect", 0.75f, 0.015f),
        Set(SoundId.DashReady, "Dash rechargé", 0.52f, 0.02f),

        // Finisher
        Set(SoundId.FinisherStart, "Finisher : départ", 0.62f, 0.02f),
        Set(SoundId.FinisherGood, "Finisher : impact Good", 0.9f, 0.03f),
        Set(SoundId.FinisherPerfect, "Finisher : impact Perfect", 0.96f, 0.01f),

        // Sauts et terrain
        Set(SoundId.Jump, "Saut", 0.34f, 0.06f),
        Set(SoundId.AirJumpGood, "Saut en l'air Good", 0.57f, 0.01f),
        Set(SoundId.AirJumpPerfect, "Saut en l'air Perfect", 0.65f, 0.01f),
        Set(SoundId.Land, "Réception", 0.86f, 0.06f),
        Set(SoundId.JumpPad, "Tremplin", 0.77f, 0.015f),
        Set(SoundId.SpeedFloor, "Sol de vitesse", 0.67f, 0.02f),
        Set(SoundId.WallDashOff, "Wall dash hors rythme", 0.52f, 0.04f),
        Set(SoundId.WallDashGood, "Wall dash Good", 0.7f, 0.015f),
        Set(SoundId.WallDashPerfect, "Wall dash Perfect", 0.81f, 0.01f),
        Set(SoundId.WallBoost, "Mur de boost", 0.85f, 0.015f),

        // Couteau
        Set(SoundId.KnifeThrow, "Couteau lancé", 0.56f, 0.05f),
        Set(SoundId.KnifeHit, "Couteau dans un fruit", 0.94f, 0.05f),
        Set(SoundId.KnifeStick, "Couteau dans le décor", 1f, 0.05f),
        Set(SoundId.KnifeExplodeGood, "Couteau explosif Good", 0.81f, 0.04f),
        Set(SoundId.KnifeExplodePerfect, "Couteau explosif Perfect", 0.99f, 0.015f),

        // Fruits explosifs
        Set(SoundId.Explosion, "Explosion", 0.99f, 0.05f),
        Set(SoundId.ChainExplosion, "Réaction en chaîne (de plus en plus aigu)", 0.95f, 0.01f),
        Set(SoundId.Bounce, "Choc entre deux fruits", 0.85f, 0.07f),

        // Actions longues
        Set(SoundId.ScreamStart, "Scream : départ", 0.77f, 0.03f),
        Set(SoundId.ScreamLoop, "Scream : boucle", 0.78f, 0f),
        Set(SoundId.ScreamEnd, "Scream : fin", 0.64f, 0.03f),
        Set(SoundId.ChainsawStart, "Tronçonneuse : départ", 0.84f, 0.03f),
        Set(SoundId.ChainsawLoop, "Tronçonneuse : boucle", 0.93f, 0f),
        Set(SoundId.ChainsawEnd, "Tronçonneuse : fin", 0.79f, 0.03f),
        Set(SoundId.HoldPerfect, "Action longue réussie", 0.85f, 0f),

        // Rythme et partie
        Set(SoundId.BeatMiss, "Beat raté", 0.92f, 0.015f),
        Set(SoundId.Refused, "Action impossible", 0.9f, 0.05f),
        Set(SoundId.ComboUp, "Palier de combo", 0.66f, 0f),
        Set(SoundId.MultiplierUp, "Multiplicateur de vitesse", 0.49f, 0f),
        Set(SoundId.CountTick, "Compte à rebours", 1f, 0f),
        Set(SoundId.CountGo, "C'est parti !", 0.86f, 0f),
        Set(SoundId.Hurt, "Coup reçu", 0.73f, 0.03f),
        Set(SoundId.Death, "Mort", 0.84f, 0f),
        Set(SoundId.Victory, "Victoire", 0.93f, 0f),
        Set(SoundId.Defeat, "Défaite", 0.86f, 0f),
        Set(SoundId.ScoreTick, "Défilement du score", 0.8f, 0.01f),

        // Interface
        Set(SoundId.UiHover, "Survol d'un bouton", 0.66f, 0.02f),
        Set(SoundId.UiClick, "Clic", 0.86f, 0.015f),
        Set(SoundId.UiBack, "Retour", 0.58f, 0.01f),
        Set(SoundId.UiOpen, "Ouverture d'une page", 0.37f, 0.01f),
        Set(SoundId.UiError, "Erreur", 0.54f, 0f),

        // Créateur de maps
        Set(SoundId.CreatorPlace, "Objet posé", 0.79f, 0.01f),
        Set(SoundId.CreatorDelete, "Objet supprimé", 0.6f, 0.05f),
        Set(SoundId.CreatorMove, "Cran de la grille", 0.74f, 0.04f),
        Set(SoundId.CreatorUndo, "Annuler", 0.75f, 0.01f),
        Set(SoundId.CreatorSurprise, "Surprise", 0.62f, 0.01f),
    };
}
