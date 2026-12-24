using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using Newtonsoft.Json;
using UnityEngine;

/// <summary>
/// Tout ce qui décrit une map. C'est exactement ce qui est écrit dans son fichier .json, et c'est aussi
/// la seule chose que le jeu sait charger : les niveaux du projet (<see cref="LevelData"/>) sont convertis
/// en MapData. Tout le monde passe donc par le même chargement et les mêmes règles.
/// </summary>
[Serializable]
public class MapData
{
    public const int CurrentVersion = 1;

    [JsonProperty("version")] public int version = CurrentVersion;
    /// <summary>Identifiant unique, gardé même si la map change de nom (il sert au meilleur score).</summary>
    [JsonProperty("id")] public string id = "";
    [JsonProperty("nom")] public string name = "Nouvelle map";
    /// <summary>Identifiant de la musique, voir <see cref="MusicLibrary"/>.</summary>
    [JsonProperty("musique")] public string music = "";
    /// <summary>Décale tous les beats par rapport à la musique (positif = beats plus tard).</summary>
    [JsonProperty("decalageAudioMs")] public float audioOffsetMs = 0f;
    [JsonProperty("difficulte")] public Difficulty difficulty = Difficulty.Normal;

    [JsonProperty("arene")] public ArenaSettings arena = new ArenaSettings();
    [JsonProperty("ambiance")] public AmbienceSettings ambience = new AmbienceSettings();
    [JsonProperty("fruits")] public FruitSettings fruits = new FruitSettings();
    [JsonProperty("regles")] public RuleSettings rules = new RuleSettings();
    [JsonProperty("objets")] public List<MapObject> objects = new List<MapObject>();

    /// <summary>Niveau fourni avec le jeu : on peut le dupliquer, pas le modifier.</summary>
    [JsonIgnore] public bool builtIn;
    /// <summary>Fichier d'où vient la map (vide tant qu'elle n'est pas enregistrée).</summary>
    [JsonIgnore] public string filePath = "";

    public MapData Clone()
    {
        MapData copy = JsonFiles.Clone(this);
        copy.builtIn = builtIn;
        copy.filePath = filePath;

        // Le numéro des objets n'est pas écrit dans le fichier : l'éditeur s'en sert pour s'y retrouver.
        for (int i = 0; i < objects.Count && i < copy.objects.Count; i++)
            copy.objects[i].uid = objects[i].uid;

        return copy;
    }
}

public enum Difficulty
{
    [EnumMember(Value = "facile")] Easy,
    [EnumMember(Value = "normal")] Normal,
    [EnumMember(Value = "difficile")] Hard,
    [EnumMember(Value = "enfer")] Hell
}

/// <summary>Forme du sol. Project = une arène faite dans Unity (celles des niveaux du projet).</summary>
public enum ArenaShape
{
    [EnumMember(Value = "carre")] Square,
    [EnumMember(Value = "rond")] Circle,
    [EnumMember(Value = "hexagone")] Hexagon,
    [EnumMember(Value = "couloir")] Corridor,
    [EnumMember(Value = "croix")] Cross,
    [EnumMember(Value = "iles")] Islands,
    [EnumMember(Value = "projet")] Project
}

public enum MapEnd
{
    [EnumMember(Value = "dernierBeat")] AfterLastBeat,
    [EnumMember(Value = "finDeLaMusique")] EndOfMusic
}

[Serializable]
public class ArenaSettings
{
    [JsonProperty("forme")] public ArenaShape shape = ArenaShape.Square;
    /// <summary>Nom du prefab d'arène quand la forme est « projet ».</summary>
    [JsonProperty("arene")] public string prefab;
    /// <summary>Largeur de l'arène en mètres.</summary>
    [JsonProperty("taille")] public float size = 70f;
    /// <summary>Hauteur des murs du bord en mètres (0 = pas de murs, on peut tomber).</summary>
    [JsonProperty("hauteurMurs")] public float wallHeight = 10f;
}

[Serializable]
public class AmbienceSettings
{
    /// <summary>Nom du préréglage d'origine. « origine » = ne rien changer à la scène.</summary>
    [JsonProperty("preset")] public string preset = "neon";
    [JsonProperty("cielHaut")] public Color skyTop = new Color32(10, 6, 24, 255);
    [JsonProperty("cielHorizon")] public Color skyHorizon = new Color32(150, 20, 95, 255);
    [JsonProperty("sol")] public Color floor = new Color32(18, 14, 30, 255);
    [JsonProperty("murs")] public Color walls = new Color32(24, 18, 40, 255);
    [JsonProperty("neons")] public Color neon = new Color32(255, 45, 130, 255);
    [JsonProperty("lumiere")] public Color light = new Color32(200, 175, 255, 255);
    [JsonProperty("intensiteLumiere")] public float lightIntensity = 1.1f;
    /// <summary>0 = air pur, 1 = brouillard épais.</summary>
    [JsonProperty("brouillard")] public float fog = 0.25f;
}

[Serializable]
public class FruitSettings
{
    /// <summary>Identifiants des fruits qui apparaissent (vide = tous).</summary>
    [JsonProperty("types")] public List<string> types = new List<string>();
    /// <summary>Nombre total de fruits de la map (0 = sans limite).</summary>
    [JsonProperty("total")] public int total = 0;
    [JsonProperty("enMemeTemps")] public int maxAlive = 8;
    /// <summary>Secondes entre deux apparitions (0 = chaque point d'apparition garde son propre rythme).</summary>
    [JsonProperty("secondesEntreDeux")] public float spawnInterval = 1.5f;
    /// <summary>De 0 (aucun) à 1 (tous).</summary>
    [JsonProperty("partExplosifs")] public float explosiveShare = 0.15f;
}

[Serializable]
public class RuleSettings
{
    /// <summary>Vrai : le score à atteindre suit le nombre de beats (voir <see cref="MapRules"/>).</summary>
    [JsonProperty("scoreAutomatique")] public bool autoScore = true;
    [JsonProperty("scoreRequis")] public int requiredScore = 0;
    [JsonProperty("pointsDeVie")] public int health = 5;
    /// <summary>En secondes, avant et après le beat.</summary>
    [JsonProperty("fenetrePerfect")] public float perfectWindow = 0.12f;
    [JsonProperty("fenetreGood")] public float goodWindow = 0.22f;
    /// <summary>En m/s. 0 = la valeur de l'inspecteur du joueur.</summary>
    [JsonProperty("vitesseJoueur")] public float playerSpeed = 11f;
    /// <summary>En m/s² (Terre = 9,8). 0 = la valeur de l'inspecteur du joueur.</summary>
    [JsonProperty("gravite")] public float gravity = 20f;
    /// <summary>En mètres. 0 = la valeur de l'inspecteur du joueur.</summary>
    [JsonProperty("hauteurSaut")] public float jumpHeight = 1.8f;
    [JsonProperty("fin")] public MapEnd end = MapEnd.AfterLastBeat;
    /// <summary>Secondes entre le dernier beat et l'écran de fin.</summary>
    [JsonProperty("secondesApresDernierBeat")] public float endDelay = 3f;
}

/// <summary>Un objet posé dans la map.</summary>
[Serializable]
public class MapObject
{
    /// <summary>Identifiant dans le catalogue, voir <see cref="ObjectCatalog"/>.</summary>
    [JsonProperty("type")] public string type = "";
    [JsonProperty("position")] public Vector3 position;
    [JsonProperty("rotation")] public Vector3 rotation;
    [JsonProperty("taille")] public Vector3 scale = Vector3.one;
    /// <summary>Couleur choisie pour cet objet (absente = celle de l'ambiance).</summary>
    [JsonProperty("couleur")] public Color? color;
    /// <summary>Réglages propres à l'objet, par exemple la force d'un jump pad.</summary>
    [JsonProperty("reglages")] public Dictionary<string, float> settings;

    /// <summary>Numéro propre à l'éditeur de maps, jamais écrit dans le fichier.</summary>
    [JsonIgnore] public int uid;
}
