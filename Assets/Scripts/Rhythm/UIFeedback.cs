using System.Collections;
using TMPro;
using UnityEngine;

// Popups de résultat (PERFECT / GOOD / MISS + points) qui apparaissent à une position
// aléatoire autour du centre, chacun animé indépendamment.
// L'apparence (police, taille, contour) est dans le prefab du popup.
public class UIFeedback : MonoBehaviour
{
    public static UIFeedback Instance;

    [Header("Popup")]
    [SerializeField] private GameObject popupPrefab;

    [Header("Couleurs")]
    [SerializeField] private Color perfectColor = new Color32(236, 206, 128, 255);
    [SerializeField] private Color goodColor = new Color32(150, 206, 178, 255);
    [SerializeField] private Color missColor = new Color32(214, 130, 146, 255);

    [Header("Zone d'apparition autour du centre (px)")]
    [SerializeField] private float maxOffsetX = 170f;
    [SerializeField] private float minOffsetY = 70f;
    [SerializeField] private float maxOffsetY = 140f;
    [SerializeField] private float maxTilt = 8f;

    private void Awake()
    {
        Instance = this;
    }

    public void ShowFeedback(BeatResult result, int points = 0)
    {
        if (popupPrefab == null) return;

        string label;
        Color color;

        switch (result)
        {
            case BeatResult.Perfect:
                label = "PERFECT";
                color = perfectColor;
                break;
            case BeatResult.Good:
                label = "GOOD";
                color = goodColor;
                break;
            default:
                label = "MISS";
                color = missColor;
                break;
        }

        if (points > 0)
            label += $"  <size=60%>+{points}</size>";

        // Au-dessus ou en dessous de la lane, décalé aléatoirement sur X
        float side = Random.value < 0.5f ? -1f : 1f;
        Vector2 position = new Vector2(
            Random.Range(-maxOffsetX, maxOffsetX),
            side * Random.Range(minOffsetY, maxOffsetY));

        GameObject go = Instantiate(popupPrefab, transform);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = position;
        rt.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-maxTilt, maxTilt));

        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.color = color;

        StartCoroutine(PopRoutine(tmp, color, position));
    }

    IEnumerator PopRoutine(TextMeshProUGUI tmp, Color color, Vector2 basePosition)
    {
        const float pop = 0.1f;
        const float hold = 0.3f;
        const float fade = 0.25f;
        float total = pop + hold + fade;
        float t = 0f;

        RectTransform rt = tmp.rectTransform;

        while (t < total)
        {
            t += Time.deltaTime;

            float scale = 1f;
            float alpha = 1f;

            if (t < pop)
            {
                float k = t / pop;
                scale = Mathf.Lerp(1.5f, 1f, 1f - (1f - k) * (1f - k));
            }
            else if (t > pop + hold)
            {
                alpha = 1f - Mathf.Clamp01((t - pop - hold) / fade);
            }

            rt.localScale = Vector3.one * scale;
            rt.anchoredPosition = basePosition + new Vector2(0f, Mathf.Clamp01(t / total) * 24f);
            tmp.color = new Color(color.r, color.g, color.b, alpha);

            yield return null;
        }

        Destroy(tmp.gameObject);
    }
}
