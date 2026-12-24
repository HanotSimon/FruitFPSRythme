/// <summary>
/// Crée les réglages des fruits (explosions, rebonds, apparitions) s'ils n'existent pas encore.
/// Relançable : les valeurs changées à la main sont gardées.
/// </summary>
public static class EnemiesSetup
{
    public static void Run(GameAssets assets)
    {
        ProjectSetup.LoadOrCreate<FruitTuning>("Assets/Resources/Fruits.asset");
    }
}
