/// <summary>Maps de départ : ce qu'on obtient en cliquant sur « Nouvelle map ». Jouable sans rien changer.</summary>
public static class MapTemplates
{
    public static MapData CreateDefault(string name, string music)
    {
        return new MapData { id = MapRules.NewId(), name = name, music = music };
    }
}
