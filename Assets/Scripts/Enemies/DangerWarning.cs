using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Alerte "bouge !" : quand le joueur se tient dans la zone d'une charge ou d'un saut qui va le toucher,
/// les bords de l'écran rougissent en pulsant, un "!" apparaît en haut et une flèche indique d'où vient le danger.
/// Plus l'impact approche, plus ça pulse vite. Se met en place toute seule avec <see cref="PlayerSplat"/>.
/// </summary>
public class DangerWarning : MonoBehaviour
{
    [SerializeField] private Color warningColor = new Color(1f, 0.15f, 0.1f);
    [Tooltip("Sous ce délai avant l'impact, l'alerte est au maximum d'intensité.")]
    [SerializeField] private float maxUrgencyTime = 1.5f;
    [SerializeField] private float arrowDistance = 230f;

    static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);

    PlayerSplat player;
    GameObject root;
    Image vignette;
    RectTransform icon;
    RectTransform arrow;
    Image iconImage;
    Image arrowImage;
    TextMeshProUGUI bang;

    float visibility;
    float urgency;
    FruitEnemy lastSource;

    void Awake()
    {
        player = GetComponent<PlayerSplat>();
        BuildUI();
    }

    void Update()
    {
        bool threat = false;
        float timeLeft = 0f;

        if (player != null && !player.IsImmune)
        {
            threat = EnemyDirector.TryGetThreat(player, out FruitEnemy source, out timeLeft);
            if (threat)
                lastSource = source;
        }

        float dt = Time.unscaledDeltaTime;
        visibility = Mathf.MoveTowards(visibility, threat ? 1f : 0f, dt * (threat ? 10f : 5f));

        if (threat)
        {
            float target = 1f - Mathf.Clamp01(timeLeft / maxUrgencyTime);
            urgency = Mathf.MoveTowards(urgency, target, dt * 4f);
        }

        bool show = visibility > 0.001f;
        if (root.activeSelf != show)
            root.SetActive(show);

        if (!show)
            return;

        // Le pouls s'accélère à l'approche de l'impact.
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Mathf.Lerp(6f, 18f, urgency));

        Color v = warningColor;
        v.a = visibility * (0.12f + 0.2f * pulse + 0.18f * urgency);
        vignette.color = v;

        icon.localScale = Vector3.one * ((0.9f + 0.2f * pulse) * Mathf.Lerp(0.6f, 1f, visibility));
        Color ic = iconImage.color;
        ic.a = visibility;
        iconImage.color = ic;
        bang.alpha = visibility;

        UpdateArrow(pulse);
    }

    void UpdateArrow(float pulse)
    {
        Camera cam = Camera.main;
        if (lastSource == null || cam == null)
        {
            arrow.gameObject.SetActive(false);
            return;
        }

        Vector3 forward = cam.transform.forward;
        forward.y = 0f;
        Vector3 to = lastSource.transform.position - cam.transform.position;
        to.y = 0f;

        if (forward.sqrMagnitude < 0.001f || to.sqrMagnitude < 0.001f)
        {
            arrow.gameObject.SetActive(false);
            return;
        }

        // 0° = devant, positif = à droite.
        float angle = Vector3.SignedAngle(forward, to, Vector3.up);
        float rad = angle * Mathf.Deg2Rad;

        arrow.gameObject.SetActive(true);
        arrow.anchoredPosition = new Vector2(Mathf.Sin(rad), Mathf.Cos(rad)) * arrowDistance;
        arrow.localRotation = Quaternion.Euler(0f, 0f, -angle);
        arrow.localScale = Vector3.one * (0.9f + 0.25f * pulse);

        Color c = arrowImage.color;
        c.a = visibility;
        arrowImage.color = c;
    }

    // ---------- Interface générée ----------

    void BuildUI()
    {
        GameObject canvasGo = new GameObject("DangerWarningCanvas", typeof(Canvas), typeof(CanvasScaler));
        canvasGo.transform.SetParent(transform, false);

        Canvas canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;

        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = ReferenceResolution;
        scaler.matchWidthOrHeight = 0.5f;

        root = new GameObject("Warning", typeof(RectTransform));
        root.transform.SetParent(canvasGo.transform, false);
        Stretch(root.GetComponent<RectTransform>());

        // Bords rouges
        vignette = CreateImage("Vignette", root.transform, MakeVignetteSprite());
        Stretch(vignette.rectTransform);
        vignette.color = new Color(warningColor.r, warningColor.g, warningColor.b, 0f);

        // Pastille "!" en haut de l'écran
        iconImage = CreateImage("Icon", root.transform, MakeCircleSprite());
        icon = iconImage.rectTransform;
        icon.anchorMin = icon.anchorMax = new Vector2(0.5f, 0.5f);
        icon.anchoredPosition = new Vector2(0f, 330f);
        icon.sizeDelta = new Vector2(120f, 120f);
        iconImage.color = warningColor;

        GameObject textGo = new GameObject("Bang", typeof(RectTransform), typeof(TextMeshProUGUI));
        textGo.transform.SetParent(icon, false);
        Stretch(textGo.GetComponent<RectTransform>());
        bang = textGo.GetComponent<TextMeshProUGUI>();
        bang.text = "!";
        bang.fontSize = 96;
        bang.fontStyle = FontStyles.Bold;
        bang.alignment = TextAlignmentOptions.Center;
        bang.color = Color.white;
        bang.raycastTarget = false;

        // Flèche vers la source du danger, autour du viseur
        arrowImage = CreateImage("Arrow", root.transform, MakeArrowSprite());
        arrow = arrowImage.rectTransform;
        arrow.anchorMin = arrow.anchorMax = arrow.pivot = new Vector2(0.5f, 0.5f);
        arrow.sizeDelta = new Vector2(70f, 70f);
        arrowImage.color = warningColor;

        root.SetActive(false);
    }

    static Image CreateImage(string name, Transform parent, Sprite sprite)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    // ---------- Sprites générés ----------

    static Sprite vignetteSprite, circleSprite, arrowSprite;

    static Sprite MakeVignetteSprite()
    {
        if (vignetteSprite != null) return vignetteSprite;

        const int size = 128;
        return vignetteSprite = BuildSprite(size, (x, y) =>
        {
            // Transparent au centre, rouge sur les bords.
            float r = Mathf.Sqrt(x * x + y * y) / 1.25f;
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.6f, 1f, r));
        });
    }

    static Sprite MakeCircleSprite()
    {
        if (circleSprite != null) return circleSprite;

        return circleSprite = BuildSprite(128, (x, y) =>
        {
            float d = Mathf.Sqrt(x * x + y * y);
            return Mathf.Clamp01((0.96f - d) * 20f);
        });
    }

    static Sprite MakeArrowSprite()
    {
        if (arrowSprite != null) return arrowSprite;

        // Triangle pointant vers le haut.
        return arrowSprite = BuildSprite(64, (x, y) =>
        {
            float t = (y + 1f) * 0.5f;                  // 0 = bas, 1 = haut
            float halfWidth = (1f - t) * 0.9f;          // se rétrécit vers la pointe
            float inside = Mathf.Clamp01((halfWidth - Mathf.Abs(x)) * 12f);
            float vertical = Mathf.Clamp01(t * 12f) * Mathf.Clamp01((0.95f - t) * 12f + 1f);
            return inside * vertical;
        });
    }

    // x et y vont de -1 à 1 ; le delegate renvoie l'opacité.
    static Sprite BuildSprite(int size, System.Func<float, float, float> alphaAt)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;

        Color[] pixels = new Color[size * size];
        for (int py = 0; py < size; py++)
        {
            for (int px = 0; px < size; px++)
            {
                float x = (px + 0.5f) / size * 2f - 1f;
                float y = (py + 0.5f) / size * 2f - 1f;
                pixels[py * size + px] = new Color(1f, 1f, 1f, Mathf.Clamp01(alphaAt(x, y)));
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }
}
