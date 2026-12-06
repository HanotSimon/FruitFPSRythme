using System.Collections;
using System.Globalization;
using TMPro;
using UnityEngine;

public class ScoreManager : MonoBehaviour
{
    public static ScoreManager Instance;

    [SerializeField] private TextMeshProUGUI scoreText;

    private int score = 0;
    private float displayedScore = 0f;
    private RectTransform scoreRect;
    private Coroutine popRoutine;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        SetupUI();
        UpdateScoreText(0);
    }

    private void Update()
    {
        // Compteur qui "défile" vers le score réel
        displayedScore = Mathf.Lerp(displayedScore, score, 1f - Mathf.Exp(-12f * Time.deltaTime));

        int shown = Mathf.RoundToInt(displayedScore);
        if (Mathf.Abs(score - displayedScore) < 0.5f)
            shown = score;

        UpdateScoreText(shown);
    }

    public void AddScore(int points)
    {
        score += points;

        if (scoreRect != null)
        {
            if (popRoutine != null) StopCoroutine(popRoutine);
            popRoutine = StartCoroutine(PopRoutine());
        }
    }

    public void ResetScore()
    {
        score = 0;
        displayedScore = 0f;
        UpdateScoreText(0);
    }

    public int GetScore()
    {
        return score;
    }

    // ---------- UI ----------

    void SetupUI()
    {
        if (scoreText == null) return;

        scoreText.alignment = TextAlignmentOptions.TopRight;
        scoreText.fontStyle = FontStyles.Bold;
        scoreText.fontSize = 48f;
        scoreText.enableWordWrapping = false;
        scoreText.outlineWidth = 0.2f;
        scoreText.outlineColor = new Color32(0, 0, 0, 255);
        scoreText.raycastTarget = false;
        scoreRect = scoreText.rectTransform;
    }

    void UpdateScoreText(int shown)
    {
        if (scoreText == null) return;

        string formatted = shown.ToString("N0", CultureInfo.InvariantCulture);
        string text = "<size=55%>SCORE</size>\n" + formatted;

        if (scoreText.text != text)
            scoreText.text = text;
    }

    IEnumerator PopRoutine()
    {
        const float duration = 0.15f;
        const float peak = 1.15f;
        float t = 0f;

        while (t < duration)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duration);
            float scale = Mathf.Lerp(peak, 1f, 1f - (1f - k) * (1f - k));
            scoreRect.localScale = Vector3.one * scale;
            yield return null;
        }

        scoreRect.localScale = Vector3.one;
    }
}
