using UnityEngine;

/// <summary>
/// Le résultat de chaque beat (PERFECT, GOOD, MISS et les points gagnés), à droite du viseur : hors des cercles,
/// à la même hauteur que le combo. Un nouveau résultat pousse les précédents vers le haut.
/// </summary>
public class UIFeedback : MonoBehaviour
{
    public static UIFeedback Instance;

    [Header("Place (px depuis le viseur, écran 1920×1080)")]
    [Tooltip("Garder au moins 500 px à droite, sinon le texte passe sur les cercles.")]
    [SerializeField] private Vector2 place = new Vector2(520f, 24f);
    [SerializeField] private float lineHeight = 66f;

    [Header("Taille")]
    [SerializeField] private float perfectSize = 74f;
    [SerializeField] private float goodSize = 50f;
    [SerializeField] private float missSize = 46f;

    [Header("Durée à l'écran (secondes)")]
    [SerializeField] private float perfectTime = 0.75f;
    [SerializeField] private float otherTime = 0.55f;

    const int Lines = 4;

    readonly PopText[] lines = new PopText[Lines];
    readonly int[] ranks = new int[Lines];
    WordSparks sparks;
    int next;
    int missesInARow;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        RectTransform area = HudKit.Area("Résultats", GameHud.Create().Front, new Vector2(0.5f, 0.5f), place);
        area.SetAsFirstSibling();   // sous l'écran de chargement
        sparks = NeonGraphic.Create<WordSparks>("Éclats", area);
        for (int i = 0; i < Lines; i++)
            lines[i] = new PopText(HudKit.Title("Résultat " + (i + 1), area, goodSize, Color.white));
    }

    public void ShowFeedback(BeatResult result, int points = 0)
    {
        PlayMissSound(result);
        if (sparks == null)
            return;

        for (int i = 0; i < Lines; i++)
        {
            ranks[i]++;
            lines[i].Hurry();
        }

        PopText line = lines[next];
        ranks[next] = 0;
        next = (next + 1) % Lines;

        switch (result)
        {
            case BeatResult.Perfect:
                Fill(line, "PERFECT", points, perfectSize, NeonStyle.Perfect);
                line.Show(Vector2.zero, Vector2.zero, perfectTime, 1.9f, Random.Range(-5f, 5f));
                sparks.Play(Vector2.zero, new Vector2(points > 0 ? 180f : 126f, 34f), NeonStyle.Perfect, 0.75f);
                break;
            case BeatResult.Good:
                Fill(line, "GOOD", points, goodSize, NeonStyle.Good);
                line.Show(Vector2.zero, Vector2.zero, otherTime, 1.45f, Random.Range(-3f, 3f));
                break;
            default:
                Fill(line, "MISS", 0, missSize, NeonStyle.Miss);
                line.Show(Vector2.zero, new Vector2(0f, -34f), otherTime, 1.15f, Random.Range(-10f, 10f));
                break;
        }
    }

    static void Fill(PopText line, string word, int points, float size, Color color)
    {
        line.Text.fontSize = size;
        line.Text.color = color;
        line.Text.text = points > 0 ? word + "  <size=52%><color=#FFF4E8>+" + points + "</color></size>" : word;
    }

    // Quand on laisse passer toute une série de beats, le son se fait vite discret.
    void PlayMissSound(BeatResult result)
    {
        if (result != BeatResult.Miss)
        {
            missesInARow = 0;
            return;
        }

        Sfx.Play(SoundId.BeatMiss, Mathf.Max(0.3f, 1f - 0.25f * missesInARow));
        missesInARow++;
    }

    private void LateUpdate()
    {
        if (sparks == null)
            return;

        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        for (int i = 0; i < Lines; i++)
        {
            if (!lines[i].Alive)
                continue;
            lines[i].MoveTo(new Vector2(0f, lineHeight * ranks[i]), dt);
            lines[i].Tick(dt);
        }
    }
}
