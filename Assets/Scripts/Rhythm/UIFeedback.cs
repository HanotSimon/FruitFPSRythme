using System.Collections;
using TMPro;
using UnityEngine;

// Popups de résultat (PERFECT / GOOD / MISS + points) qui apparaissent
// à une position aléatoire autour de la lane, chacun animé indépendamment.
public class UIFeedback : MonoBehaviour
{
    public static UIFeedback Instance;

    // Anciennes images de feedback de la scène : désactivées, remplacées par les popups texte.
    public GameObject perfectImage;
    public GameObject goodImage;
    public GameObject missImage;

    // Zone d'apparition autour du centre (px) : jamais pile sur la lane/crosshair.
    private const float maxOffsetX = 170f;
    private const float minOffsetY = 70f;
    private const float maxOffsetY = 140f;
    private const float maxTilt = 8f;

    private Transform popupParent;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        foreach (GameObject go in new[] { perfectImage, goodImage, missImage })
        {
            if (go != null) go.SetActive(false);
        }
    }

    public void ShowFeedback(BeatResult result, int points = 0)
    {
        string label;
        Color color;

        switch (result)
        {
            case BeatResult.Perfect:
                label = "PERFECT";
                color = UIStyle.Perfect;
                break;
            case BeatResult.Good:
                label = "GOOD";
                color = UIStyle.Good;
                break;
            default:
                label = "MISS";
                color = UIStyle.Miss;
                break;
        }

        if (points > 0)
            label += $"  <size=60%>+{points}</size>";

        // Au-dessus ou en dessous de la lane, décalé aléatoirement sur X
        float side = Random.value < 0.5f ? -1f : 1f;
        Vector2 position = new Vector2(
            Random.Range(-maxOffsetX, maxOffsetX),
            side * Random.Range(minOffsetY, maxOffsetY));

        float tilt = Random.Range(-maxTilt, maxTilt);

        StartCoroutine(PopRoutine(CreatePopup(label, color, position, tilt), color, position));
    }

    TextMeshProUGUI CreatePopup(string label, Color color, Vector2 position, float tilt)
    {
        if (popupParent == null)
            popupParent = perfectImage != null ? perfectImage.transform.parent : transform;

        var go = new GameObject("FeedbackPopup", typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(popupParent, false);
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(500f, 90f);
        rt.anchoredPosition = position;
        rt.localRotation = Quaternion.Euler(0f, 0f, tilt);

        var tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontStyle = FontStyles.Bold;
        tmp.fontSize = 46f;
        tmp.enableWordWrapping = false;
        tmp.outlineWidth = 0.2f;
        tmp.outlineColor = new Color32(0, 0, 0, 255);
        tmp.raycastTarget = false;

        return tmp;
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
