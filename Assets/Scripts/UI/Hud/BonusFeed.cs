using TMPro;
using UnityEngine;

/// <summary>
/// Les bonus de style (brochette, salade de fruits, jus pressé...) sous le score : le dernier arrive en haut
/// et pousse les autres vers le bas.
/// </summary>
public class BonusFeed : MonoBehaviour
{
    const int Lines = 5;
    const float LineHeight = 36f;
    const float Duration = 2.4f;

    PopText[] lines;
    int[] ranks;
    ScoreManager score;

    public static BonusFeed Create(Transform parent)
    {
        RectTransform area = HudKit.Area("Bonus", parent, Vector2.one, new Vector2(-40f, -24f - ScorePanel.Height - 34f));
        BonusFeed feed = area.gameObject.AddComponent<BonusFeed>();
        feed.lines = new PopText[Lines];
        feed.ranks = new int[Lines];
        for (int i = 0; i < Lines; i++)
            feed.lines[i] = new PopText(HudKit.Title("Bonus " + (i + 1), area, 32f, NeonStyle.Text, TextAlignmentOptions.Right));
        return feed;
    }

    void Start()
    {
        score = ScoreManager.Instance;
        if (score != null)
            score.BonusEarned += Add;
    }

    void OnDestroy()
    {
        if (score != null)
            score.BonusEarned -= Add;
    }

    void Add(string label, int points)
    {
        // On prend une ligne libre, sinon la plus basse.
        int free = 0;
        for (int i = 0; i < Lines; i++)
        {
            if (!lines[i].Alive)
            {
                free = i;
                break;
            }
            if (ranks[i] > ranks[free])
                free = i;
        }

        for (int i = 0; i < Lines; i++)
            ranks[i]++;
        ranks[free] = 0;

        PopText line = lines[free];
        line.Text.text = label + "  <color=#FFCD3C>+" + points + "</color>";
        line.Show(new Vector2(60f, 0f), Vector2.zero, Duration, 1.35f);
    }

    void LateUpdate()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        for (int i = 0; i < Lines; i++)
        {
            if (!lines[i].Alive)
                continue;
            lines[i].MoveTo(new Vector2(0f, -LineHeight * ranks[i]), dt);
            lines[i].Tick(dt);
        }
    }
}
