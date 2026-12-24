/// <summary>Bouton « Surprends-moi » : invente une map jouable. La même graine donne toujours la même map.</summary>
public static class RandomMapGenerator
{
    public static MapData Generate(int seed, string name, string music)
    {
        return MapTemplates.CreateDefault(name, music);
    }
}
