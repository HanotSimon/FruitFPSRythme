using System;
using System.IO;

/// <summary>Fabrique tous les sons du jeu et les écrit en .wav (16 bits, 44,1 kHz).</summary>
public static class SoundGenerator
{
    /// <summary>
    /// Nom du fichier d'une version : ShootGood.wav, ShootGood_2.wav, ShootGood_3.wav...
    /// </summary>
    public static string FileName(string sound, int variant)
    {
        return sound + (variant == 0 ? "" : "_" + (variant + 1)) + ".wav";
    }

    /// <summary>
    /// Génère tout dans un dossier. <paramref name="progress"/> reçoit l'avancement (0 à 1) et le nom du son ;
    /// il renvoie faux pour arrêter.
    /// </summary>
    /// <returns>Le nombre de fichiers écrits.</returns>
    public static int GenerateAll(string folder, Func<float, string, bool> progress = null, Predicate<string> only = null)
    {
        Directory.CreateDirectory(folder);
        int written = 0;

        for (int i = 0; i < SoundRecipes.All.Length; i++)
        {
            SoundRecipes.Recipe recipe = SoundRecipes.All[i];
            if (only != null && !only(recipe.name))
                continue;

            for (int v = 0; v < recipe.variants; v++)
            {
                if (progress != null && !progress((i + (float)v / recipe.variants) / SoundRecipes.All.Length, recipe.name))
                    return written;

                WriteWav(Path.Combine(folder, FileName(recipe.name, v)), recipe.make(v));
                written++;
            }
        }

        return written;
    }

    static void WriteWav(string path, SynthSound sound)
    {
        int channels = sound.Channels.Length;
        int bytes = sound.Length * channels * 2;

        using (BinaryWriter file = new BinaryWriter(File.Create(path)))
        {
            file.Write(new[] { 'R', 'I', 'F', 'F' });
            file.Write(36 + bytes);
            file.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
            file.Write(16);
            file.Write((short)1);                               // PCM
            file.Write((short)channels);
            file.Write(SynthSound.Rate);
            file.Write(SynthSound.Rate * channels * 2);
            file.Write((short)(channels * 2));
            file.Write((short)16);
            file.Write(new[] { 'd', 'a', 't', 'a' });
            file.Write(bytes);

            for (int i = 0; i < sound.Length; i++)
                for (int c = 0; c < channels; c++)
                    file.Write((short)Math.Round(SynthCurve.Clamp(sound.Channels[c][i], -1f, 1f) * 32767f));
        }
    }
}
