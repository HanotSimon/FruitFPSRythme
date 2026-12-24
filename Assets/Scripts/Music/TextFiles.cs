using System;
using System.IO;
using System.Text;

/// <summary>Lecture tolérante des fichiers texte retouchés par les joueurs, et phrases claires quand Windows refuse un fichier.</summary>
public static class TextFiles
{
    /// <summary>Lit un texte UTF-8, UTF-16 ou ANSI français, même s'il est ouvert dans un autre programme.</summary>
    public static string Read(string path)
    {
        using (FileStream stream = OpenRead(path))
        {
            byte[] bytes = new byte[stream.Length];
            int count = 0;
            while (count < bytes.Length)
            {
                int read = stream.Read(bytes, count, bytes.Length - count);
                if (read == 0)
                    break;
                count += read;
            }

            return Decode(bytes, count);
        }
    }

    public static FileStream OpenRead(string path)
    {
        return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
    }

    static string Decode(byte[] bytes, int count)
    {
        if (count >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
            return Encoding.Unicode.GetString(bytes, 2, count - 2);
        if (count >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
            return Encoding.BigEndianUnicode.GetString(bytes, 2, count - 2);

        int start = count >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF ? 3 : 0;

        try
        {
            return new UTF8Encoding(false, true).GetString(bytes, start, count - start);
        }
        catch (ArgumentException)
        {
            // Ancien encodage de Windows : chaque octet est un caractère (é, è, ç... ont la même valeur en Unicode).
            // Fait à la main, car la table 1252 n'est pas toujours fournie dans un build.
            StringBuilder text = new StringBuilder(count);
            for (int i = start; i < count; i++)
                text.Append((char)bytes[i]);
            return text.ToString();
        }
    }

    /// <summary>Pourquoi un fichier n'a pas pu être lu ou écrit, et quoi faire. Sans majuscule : se place après « : ».</summary>
    public static string Explain(Exception e)
    {
        const int sharing = unchecked((int)0x80070020), locked = unchecked((int)0x80070021);
        const int diskFull = unchecked((int)0x80070070), handleDiskFull = unchecked((int)0x80070027);

        if (e is FileNotFoundException || e is DirectoryNotFoundException)
            return "il n'existe plus. Actualise la liste.";
        if (e is PathTooLongException)
            return "son chemin est trop long pour Windows. Raccourcis le nom du dossier ou du fichier.";
        if (e is UnauthorizedAccessException)
            return "Windows refuse l'accès. Vérifie qu'il n'est pas en lecture seule et que ton antivirus laisse le jeu utiliser ce dossier.";
        if (e.HResult == sharing || e.HResult == locked)
            return "un autre programme l'utilise. Ferme-le (Audacity, lecteur audio, Bloc-notes...) puis réessaie.";
        if (e.HResult == diskFull || e.HResult == handleDiskFull)
            return "le disque est plein. Libère un peu de place puis réessaie.";

        return "erreur inattendue (" + e.Message.TrimEnd('.') + ").";
    }
}
