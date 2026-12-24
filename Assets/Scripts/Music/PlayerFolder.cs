using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using UnityEngine;

/// <summary>
/// Prépare Documents\FruitFPSRythme : les dossiers, le LISEZ-MOI, et les musiques d'exemple fournies avec le jeu.
/// Sans effet, et sans gêner le jeu, si Windows refuse l'écriture.
/// </summary>
public static class PlayerFolder
{
    public const string ReadmeName = "LISEZ-MOI.txt";

    /// <summary>Ce que le jeu a déjà déposé chez le joueur, gardé dans un petit fichier caché.</summary>
    class Installed
    {
        /// <summary>Un exemple supprimé par le joueur ne doit pas revenir.</summary>
        [JsonProperty("exemplesCopies")] public List<string> examples = new List<string>();
        /// <summary>Empreinte du LISEZ-MOI écrit par le jeu : s'il a changé depuis, il est au joueur.</summary>
        [JsonProperty("lisezMoi")] public string readme = "";
    }

    static string StatePath => Path.Combine(GameFolders.Root, ".installation.json");

    public static void Prepare()
    {
        GameFolders.EnsureExist();

        try
        {
            Installed installed = ReadState();
            bool changed = WriteReadme(installed);
            changed |= CopyExamples(installed);

            if (changed)
                WriteState(installed);
        }
        catch (Exception e)
        {
            Debug.LogWarning("Dossier du joueur non préparé : " + e.Message);
        }
    }

    // ---------- LISEZ-MOI ----------

    static bool WriteReadme(Installed installed)
    {
        string path = Path.Combine(GameFolders.Music, ReadmeName);
        string text = ReadmeText.Replace("\r\n", "\n").Replace("\n", "\r\n");
        string current = File.Exists(path) ? TextFiles.Read(path) : null;

        if (current == text)
        {
            bool known = installed.readme == Fingerprint(text);
            installed.readme = Fingerprint(text);
            return !known;
        }

        if (current != null && Fingerprint(current) != installed.readme)
            return false;

        File.WriteAllText(path, text, new UTF8Encoding(true));
        installed.readme = Fingerprint(text);
        return true;
    }

    static string Fingerprint(string text)
    {
        using (MD5 md5 = MD5.Create())
            return BitConverter.ToString(md5.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-", "");
    }

    // ---------- Exemples ----------

    /// <summary>Les musiques d'exemple : un sous-dossier par morceau. Le dossier « Maps » contient des maps, pas une musique.</summary>
    static bool CopyExamples(Installed installed)
    {
        if (!Directory.Exists(GameFolders.Examples))
            return false;

        bool changed = false;

        foreach (string source in Directory.GetDirectories(GameFolders.Examples))
        {
            string name = Path.GetFileName(source);
            if (name.Equals(MapStorage.ExampleMapsFolder, StringComparison.OrdinalIgnoreCase) || installed.examples.Contains(name))
                continue;

            string target = Path.Combine(GameFolders.Music, name);
            if (!Directory.Exists(target))
                CopyFolder(source, target);

            installed.examples.Add(name);
            changed = true;
        }

        return changed;
    }

    // Copie sous un nom provisoire puis renomme : si le jeu est coupé au milieu, pas de morceau à moitié copié.
    static void CopyFolder(string source, string target)
    {
        string temporary = Path.Combine(GameFolders.Root, ".copie");
        if (Directory.Exists(temporary))
            Directory.Delete(temporary, true);
        Directory.CreateDirectory(temporary);

        foreach (string file in Directory.GetFiles(source))
        {
            // Les .meta sont des fichiers de Unity, présents seulement dans l'éditeur.
            if (!file.EndsWith(".meta", StringComparison.OrdinalIgnoreCase))
                File.Copy(file, Path.Combine(temporary, Path.GetFileName(file)));
        }

        Directory.Move(temporary, target);
    }

    // ---------- Mémoire ----------

    static Installed ReadState()
    {
        try
        {
            if (File.Exists(StatePath))
                return JsonFiles.Read<Installed>(StatePath) ?? new Installed();
        }
        catch (JsonException)
        {
            // Abîmé : on repart de zéro. Au pire, un exemple supprimé revient une fois.
        }

        return new Installed();
    }

    static void WriteState(Installed installed)
    {
        JsonFiles.Write(StatePath, installed);
        File.SetAttributes(StatePath, FileAttributes.Hidden);
    }

    // ---------- Texte ----------

    const string ReadmeText =
@"PULP RIFF : AJOUTER TES MUSIQUES
================================

Ce dossier contient tes morceaux : UN SOUS-DOSSIER PAR MORCEAU, avec dedans
  1. le fichier audio (.mp3, .ogg ou .wav)
  2. le fichier .txt qui dit où sont les beats

Exemple :

  Musiques
    Mon morceau
      musique.mp3
      beats.txt

Le nom du sous-dossier est le nom affiché dans le jeu. Les noms des fichiers sont libres.
Quand c'est prêt : menu Création de maps, musiques, bouton « Actualiser ».


FAIRE LE FICHIER DES BEATS AVEC AUDACITY (gratuit)
--------------------------------------------------
  1. Ouvre ton morceau dans Audacity.
  2. Lance la lecture et appuie sur Ctrl+M à chaque beat : un marqueur apparaît.
     Tu peux aussi cliquer à un endroit précis puis faire Ctrl+B.
  3. Écris dans chaque marqueur l'action à faire (voir les labels plus bas).
  4. Pour un long son (cri, solo...), sélectionne tout le son à la souris
     puis fais Ctrl+B : le marqueur garde le début ET la fin.
  5. Menu Fichier, Exporter, Exporter les marqueurs (« Export Labels » en anglais).
  6. Enregistre le .txt dans le sous-dossier du morceau.


LES LABELS
----------
  Label       Ce que fait le joueur            Touche de départ
  Shoot       tire                             clic gauche
  Dash        fonce en avant                   Maj gauche
  Finisher    exécute le fruit visé            E
  Scream      crache des flammes (long son)    R, maintenue
  Chainsaw    tronçonneuse (long son)          R, maintenue

Majuscules ou minuscules, c'est pareil.


À QUOI RESSEMBLE LE .TXT
------------------------
Une ligne par beat, trois colonnes séparées par des TABULATIONS :
début, fin, label. Les temps sont en secondes.

  12.500000	12.500000	Shoot
  13.250000	13.250000	Dash
  14.000000	14.000000	Finisher
  16.000000	19.500000	Scream

Shoot, Dash et Finisher sont instantanés : la fin est égale au début.
Pour Scream et Chainsaw, la 2e colonne est la FIN DU SON : ici, le joueur
crache des flammes de 16 à 19,5 secondes.


UN PROBLÈME ?
-------------
Le jeu affiche à côté de chaque musique ce qu'il faut corriger. Les plus courants :

- Le morceau n'apparaît pas : ses fichiers doivent être dans un sous-dossier,
  pas directement ici. Pense aussi à « Actualiser ».
- .m4a, .flac, .wma... : ouvre le fichier dans Audacity et exporte-le en MP3.
- Label inconnu : vérifie l'orthographe avec le tableau ci-dessus.
- Tous les beats sont décalés : règle « décalage audio » dans la map,
  ou la latence dans les Options si tu joues avec un casque sans fil.

Tes maps sont dans le dossier voisin « Maps », un fichier par map. Pour en partager
une, envoie son fichier .json ET le sous-dossier de sa musique.
";
}
