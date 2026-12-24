/// <summary>Tout ce que l'écran de fin a besoin de savoir sur la partie.</summary>
public class GameResult
{
    public MapData map;

    public bool won;
    /// <summary>Partie perdue parce que le joueur n'a plus de PV (sinon : score insuffisant).</summary>
    public bool died;

    public int score;
    public int requiredScore;

    // Chaque beat compte une seule fois : perfect + good + miss = beats.
    public int perfect;
    public int good;
    public int miss;
    public int beats;

    public int bestCombo;
    public int kills;
    public float averageMultiplier = 1f;

    /// <summary>Meilleur score avant cette partie (0 = première fois).</summary>
    public int previousBest;
    public bool newBest;

    /// <summary>Précision de 0 à 1 : un Good vaut un demi-Perfect.</summary>
    public float Accuracy => beats > 0 ? (perfect + good * 0.5f) / beats : 0f;

    /// <summary>Note de la partie, de S (presque parfait) à D.</summary>
    public string Rank
    {
        get
        {
            if (Accuracy >= 0.93f) return "S";
            if (Accuracy >= 0.8f) return "A";
            if (Accuracy >= 0.62f) return "B";
            if (Accuracy >= 0.4f) return "C";
            return "D";
        }
    }
}
