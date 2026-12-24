using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;
using UnityEngine;

/// <summary>
/// Lecture et écriture des fichiers .json du jeu (maps, options, scores), dans un format agréable à lire :
/// vecteurs sur une ligne, couleurs en #RRGGBB, noms en français.
///
/// Ces fichiers peuvent être modifiés à la main : une valeur illisible est ignorée (celle par défaut reste)
/// au lieu de faire perdre tout le fichier. Seule une faute de ponctuation rend le fichier illisible.
/// </summary>
public static class JsonFiles
{
    static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
    {
        Formatting = Formatting.Indented,
        // Absent ou null dans le fichier : la valeur par défaut reste.
        NullValueHandling = NullValueHandling.Ignore,
        // Une liste lue dans le fichier remplace celle par défaut au lieu de s'y ajouter.
        ObjectCreationHandling = ObjectCreationHandling.Replace,
        // Un nom de map qui ressemble à une date reste un nom.
        DateParseHandling = DateParseHandling.None,
        Culture = CultureInfo.InvariantCulture,
        Converters = new List<JsonConverter>
        {
            new Vector3Converter(),
            new HexColorConverter(),
            new RoundedFloatConverter(),
            new StringEnumConverter { AllowIntegerValues = false }
        }
    };

    public static string ToJson(object value)
    {
        return JsonConvert.SerializeObject(value, Settings);
    }

    /// <summary>
    /// Lève une JsonException si le texte n'est pas du JSON. Les valeurs illisibles gardent leur valeur
    /// par défaut, et leur emplacement est ajouté à <paramref name="ignored"/>.
    /// </summary>
    public static T FromJson<T>(string json, List<string> ignored = null)
    {
        JToken root = Parse(json);
        if (root == null)
            return default;

        JsonSerializer serializer = JsonSerializer.Create(Settings);

        // La ponctuation est déjà vérifiée par Parse : ici, une erreur ne concerne qu'une valeur.
        // À la racine, elle veut dire que ce n'est pas du tout le bon genre de fichier.
        serializer.Error += (sender, args) =>
        {
            string path = args.ErrorContext.Path;
            if (string.IsNullOrEmpty(path))
                return;

            ignored?.Add(path);
            args.ErrorContext.Handled = true;
        };

        using (JTokenReader reader = new JTokenReader(root))
            return serializer.Deserialize<T>(reader);
    }

    /// <summary>Le contenu brut, ou null si le texte est vide. Lève une JsonReaderException, avec le numéro de ligne, s'il est mal écrit.</summary>
    static JToken Parse(string json)
    {
        using (JsonTextReader reader = new JsonTextReader(new StringReader(json ?? "")) { DateParseHandling = DateParseHandling.None })
        {
            if (!reader.Read())
                return null;

            JToken root = JToken.Load(reader);

            // Un reste après la fin (accolade en trop, deux fichiers collés) cache presque toujours une erreur.
            while (reader.Read())
            {
                if (reader.TokenType != JsonToken.Comment)
                    throw new JsonReaderException("Texte en trop après la fin.", reader.Path, reader.LineNumber, reader.LinePosition, null);
            }

            return root;
        }
    }

    /// <summary>Copie complète et indépendante d'un objet.</summary>
    public static T Clone<T>(T value)
    {
        return FromJson<T>(ToJson(value));
    }

    /// <summary>Écrit d'abord à côté puis remplace : une coupure pendant l'écriture n'abîme jamais le fichier.</summary>
    public static void Write(string path, object value)
    {
        string json = ToJson(value);
        Directory.CreateDirectory(Path.GetDirectoryName(path));

        string temporary = path + ".tmp";
        File.WriteAllText(temporary, json);

        if (!File.Exists(path))
        {
            File.Move(temporary, path);
            return;
        }

        try
        {
            File.Replace(temporary, path, null);
        }
        catch (Exception e) when (e is IOException || e is PlatformNotSupportedException)
        {
            // Certains disques (clé USB, réseau) ne savent pas remplacer un fichier d'un seul coup.
            try
            {
                File.Copy(temporary, path, true);
            }
            finally
            {
                File.Delete(temporary);
            }
        }
    }

    public static T Read<T>(string path, List<string> ignored = null)
    {
        return FromJson<T>(TextFiles.Read(path), ignored);
    }

    // ---------- Formats lisibles ----------

    /// <summary>[x, y, z] arrondis au millimètre.</summary>
    class Vector3Converter : JsonConverter<Vector3>
    {
        public override void WriteJson(JsonWriter writer, Vector3 v, JsonSerializer serializer)
        {
            writer.WriteRawValue("[" + Number(v.x) + ", " + Number(v.y) + ", " + Number(v.z) + "]");
        }

        public override Vector3 ReadJson(JsonReader reader, Type type, Vector3 existing, bool hasExisting, JsonSerializer serializer)
        {
            JToken token = JToken.Load(reader);

            if (token is JArray a && a.Count == 3)
                return new Vector3(ToFloat(a[0]), ToFloat(a[1]), ToFloat(a[2]));

            if (token is JObject o && o["x"] != null && o["y"] != null && o["z"] != null)
                return new Vector3(ToFloat(o["x"]), ToFloat(o["y"]), ToFloat(o["z"]));

            throw new JsonSerializationException("Il faut trois nombres : [x, y, z].");
        }
    }

    /// <summary>"#RRGGBB"</summary>
    class HexColorConverter : JsonConverter
    {
        public override bool CanConvert(Type type)
        {
            return type == typeof(Color) || type == typeof(Color?);
        }

        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
            Color32 c = (Color)value;
            writer.WriteValue("#" + c.r.ToString("X2") + c.g.ToString("X2") + c.b.ToString("X2"));
        }

        public override object ReadJson(JsonReader reader, Type type, object existing, JsonSerializer serializer)
        {
            JToken token = JToken.Load(reader);
            if (token.Type == JTokenType.Null && type == typeof(Color?))
                return null;

            string text = token.ToString().Trim().TrimStart('#');

            // Formes courtes et avec transparence, courantes sur le web : #F28 et #FF2D82FF.
            if (text.Length == 3)
                text = new string(new[] { text[0], text[0], text[1], text[1], text[2], text[2] });
            else if (text.Length == 8)
                text = text.Substring(0, 6);

            if (text.Length != 6 || !int.TryParse(text, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out int rgb))
                throw new JsonSerializationException("Une couleur s'écrit #RRGGBB.");

            return (Color)new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        }
    }

    /// <summary>0.15 et pas 0.150000006.</summary>
    class RoundedFloatConverter : JsonConverter<float>
    {
        public override void WriteJson(JsonWriter writer, float value, JsonSerializer serializer)
        {
            writer.WriteRawValue(Number(value));
        }

        public override float ReadJson(JsonReader reader, Type type, float existing, bool hasExisting, JsonSerializer serializer)
        {
            return ToFloat(JToken.Load(reader));
        }
    }

    // Accepte aussi "1,5" entre guillemets.
    static float ToFloat(JToken token)
    {
        float value;

        if (token.Type == JTokenType.Integer || token.Type == JTokenType.Float)
            value = (float)token;
        else if (token.Type != JTokenType.String
            || !float.TryParse(((string)token).Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value))
            throw new JsonSerializationException("Il faut un nombre.");

        if (float.IsNaN(value) || float.IsInfinity(value))
            throw new JsonSerializationException("Il faut un nombre.");

        return value;
    }

    static string Number(float value)
    {
        if (float.IsNaN(value) || float.IsInfinity(value))
            value = 0f;

        double rounded = Math.Round(value, 3);
        return (rounded == 0 ? 0 : rounded).ToString("0.###", CultureInfo.InvariantCulture);
    }
}
