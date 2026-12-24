using System;
using TMPro;
using UnityEngine;

/// <summary>
/// Compte les points. Un beat réussi vaut d'autant plus que le joueur va vite.
/// L'affichage est fait par <see cref="ScorePanel"/>, avec le texte posé dans la scène.
/// </summary>
public class ScoreManager : MonoBehaviour
{
    public static ScoreManager Instance;

    [Tooltip("Texte du score. Vide = créé tout seul.")]
    [SerializeField] private TextMeshProUGUI scoreText;

    private int score = 0;

    /// <summary>Un bonus de style vient d'être gagné (son nom, ses points).</summary>
    public event Action<string, int> BonusEarned;

    /// <summary>Le texte du score posé dans la scène (peut être vide).</summary>
    public TextMeshProUGUI SceneText => scoreText;

    /// <summary>Score à atteindre pour gagner (0 = aucun).</summary>
    public int Target { get; private set; }

    private void Awake()
    {
        Instance = this;
    }

    /// <summary>Un beat réussi : ses points sont multipliés par la vitesse du joueur. Renvoie les points gagnés.</summary>
    public int AddBeat(int basePoints)
    {
        float multiplier = SpeedMeter.Instance != null ? SpeedMeter.Instance.Multiplier : 1f;
        int points = Mathf.RoundToInt(basePoints * multiplier);
        AddScore(points);
        return points;
    }

    /// <summary>Bonus de style (réaction en chaîne, plusieurs fruits d'un coup...), lui aussi multiplié par la vitesse.</summary>
    public int AddBonus(int basePoints, string label)
    {
        int points = AddBeat(basePoints);
        BonusEarned?.Invoke(label, points);
        return points;
    }

    public void AddScore(int points)
    {
        score = Mathf.Max(0, score + points);
    }

    public void ResetScore()
    {
        score = 0;
    }

    public int GetScore()
    {
        return score;
    }

    public void SetTarget(int target)
    {
        Target = Mathf.Max(0, target);
    }
}
