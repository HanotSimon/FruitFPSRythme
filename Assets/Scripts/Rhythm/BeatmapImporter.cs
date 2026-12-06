using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

public static class BeatmapImporter
{
    // Parse un fichier de labels (format Audacity : début, fin, label, séparés par des tabulations).
    public static List<BeatEvent> ImportLabels(string text)
    {
        List<BeatEvent> beats = new List<BeatEvent>();

        string[] lines = text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

        foreach (string line in lines)
        {
            string[] parts = line.Split('\t');

            if (parts.Length < 3)
                continue;

            if (!float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float time))
                continue;

            string label = parts[2].Trim();

            if (!Enum.TryParse(label, true, out BeatAction action))
                continue;

            beats.Add(new BeatEvent
            {
                time = time,
                action = action
            });
        }

        beats.Sort((a, b) => a.time.CompareTo(b.time));

        return beats;
    }
}
