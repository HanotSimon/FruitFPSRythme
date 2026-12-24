using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

/// <summary>
/// Lit un fichier de beats au format des labels d'Audacity : une ligne par beat, avec le début,
/// la fin et le label, séparés par des tabulations.
/// </summary>
public static class BeatmapImporter
{
    /// <summary>Durée donnée à une action longue dont la colonne « fin » est vide ou égale au début.</summary>
    public const float DefaultHoldDuration = 1f;
    public const string LabelNames = "Shoot, Dash, Finisher, Scream, Chainsaw";

    const float MinHoldDuration = 0.25f;

    static readonly char[] LooseSeparators = { ' ', ';', '\u00A0' };

    // Les labels reconnus. Les noms du projet d'abord, puis quelques synonymes français.
    static readonly Dictionary<string, BeatAction> Labels = new Dictionary<string, BeatAction>(StringComparer.OrdinalIgnoreCase)
    {
        { "Shoot", BeatAction.Shoot }, { "Tir", BeatAction.Shoot },
        { "Dash", BeatAction.Dash },
        { "Finisher", BeatAction.Finisher },
        { "Scream", BeatAction.Scream }, { "Cri", BeatAction.Scream }, { "Flammes", BeatAction.Scream },
        { "Chainsaw", BeatAction.Chainsaw }, { "Tronçonneuse", BeatAction.Chainsaw }, { "Tronconneuse", BeatAction.Chainsaw }
    };

    public static List<BeatEvent> ImportLabels(string text)
    {
        return ImportLabels(text, null, null);
    }

    /// <summary>
    /// Même chose, en expliquant dans <paramref name="problems"/> ce qui n'a pas pu être lu correctement.
    /// </summary>
    public static List<BeatEvent> ImportLabels(string text, List<string> problems)
    {
        return ImportLabels(text, problems, problems);
    }

    /// <param name="ignored">Reçoit une phrase par ligne ignorée.</param>
    /// <param name="corrected">Reçoit une phrase par ligne gardée, mais corrigée.</param>
    public static List<BeatEvent> ImportLabels(string text, List<string> ignored, List<string> corrected)
    {
        List<BeatEvent> beats = new List<BeatEvent>();
        string[] lines = (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');

        for (int i = 0; i < lines.Length; i++)
        {
            // Le caractère invisible \uFEFF est ajouté au début du fichier par certains éditeurs de texte.
            string line = lines[i].Trim(' ', '\uFEFF');

            // Les lignes qui commencent par « \ » sont des informations de fréquence ajoutées par Audacity.
            if (line.Trim().Length == 0 || line.StartsWith("\\", StringComparison.Ordinal))
                continue;

            int number = i + 1;

            // Fichier retouché à la main : on accepte aussi des espaces ou des points-virgules à la place des tabulations.
            string[] parts = line.IndexOf('\t') >= 0
                ? line.Split('\t')
                : line.Split(LooseSeparators, StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length < 3)
            {
                ignored?.Add($"Ligne {number} (« {Shorten(line)} ») : il faut trois colonnes séparées par des tabulations (début, fin, label).");
                continue;
            }

            if (!TryReadTime(parts[0], out float time))
            {
                ignored?.Add($"Ligne {number} : le début « {Shorten(parts[0])} » n'est pas un nombre de secondes.");
                continue;
            }

            string label = parts[2].Trim();

            if (label.Length == 0)
            {
                ignored?.Add($"Ligne {number} : le label est vide.");
                continue;
            }

            if (!Labels.TryGetValue(label.Normalize(NormalizationForm.FormC), out BeatAction action))
            {
                ignored?.Add($"Ligne {number} : label « {Shorten(label)} » inconnu.");
                continue;
            }

            float duration = 0f;
            if (action.IsHold())
            {
                duration = TryReadTime(parts[1], out float end) ? end - time : 0f;

                if (duration < MinHoldDuration)
                {
                    duration = DefaultHoldDuration;
                    corrected?.Add($"Ligne {number} : « {label} » n'a pas de durée, il durera {DefaultHoldDuration:0} seconde. Mets la fin du son dans la 2e colonne.");
                }
            }

            beats.Add(new BeatEvent { time = time, action = action, duration = duration });
        }

        beats.Sort((a, b) => a.time != b.time ? a.time.CompareTo(b.time) : a.action.CompareTo(b.action));

        return beats;
    }

    // Accepte aussi la virgule, au cas où le fichier a été retouché à la main.
    static bool TryReadTime(string text, out float time)
    {
        return float.TryParse(text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out time)
            && time >= 0f && time < 100000f;
    }

    static string Shorten(string text)
    {
        text = text.Trim().Replace('\t', ' ');
        return text.Length <= 40 ? text : text.Substring(0, 40) + "…";
    }
}
