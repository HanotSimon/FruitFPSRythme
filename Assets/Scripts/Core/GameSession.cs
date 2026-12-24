using UnityEngine;

/// <summary>
/// Se souvient de la map à jouer quand on change de scène, et de l'endroit où revenir ensuite.
/// </summary>
public static class GameSession
{
    public const string MenuScene = "MenuScene";
    public const string PlayScene = "GameplayScene";
    public const string CreatorScene = "CreatorScene";

    /// <summary>Map à jouer (null : la scène de jeu a été lancée directement depuis Unity).</summary>
    public static MapData Map { get; private set; }

    /// <summary>Partie lancée par le bouton « Tester » du créateur : on y revient à la fin.</summary>
    public static bool IsTest { get; private set; }

    /// <summary>Map à ouvrir dans le créateur (null = nouvelle map).</summary>
    public static MapData CreatorMap { get; private set; }

    /// <summary>Page du menu à afficher à l'arrivée (« jouer », « creation », « options », vide = accueil).</summary>
    public static string MenuPage { get; private set; } = "";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Map = null;
        IsTest = false;
        CreatorMap = null;
        MenuPage = "";
    }

    public static void Play(MapData map)
    {
        Map = map;
        IsTest = false;
        SceneChanger.Go(PlayScene);
    }

    /// <summary>Essaie une map depuis le créateur. Le créateur garde lui-même son état pour le retour.</summary>
    public static void Test(MapData map)
    {
        Map = map;
        IsTest = true;
        SceneChanger.Go(PlayScene);
    }

    public static void Restart()
    {
        SceneChanger.Go(PlayScene);
    }

    /// <summary>Quitte la partie : retour au créateur après un test, sinon à la liste des maps.</summary>
    public static void Leave()
    {
        if (IsTest)
            SceneChanger.Go(CreatorScene);
        else
            OpenMenu("jouer");
    }

    public static void OpenMenu(string page = "")
    {
        MenuPage = page;
        SceneChanger.Go(MenuScene);
    }

    public static void OpenCreator(MapData map)
    {
        CreatorMap = map;
        SceneChanger.Go(CreatorScene);
    }

    /// <summary>Le créateur a pris la map en charge.</summary>
    public static MapData TakeCreatorMap()
    {
        MapData map = CreatorMap;
        CreatorMap = null;
        return map;
    }
}
