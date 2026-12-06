using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Points de vie du joueur + affichage en bas à gauche de l'écran.
/// Ajouté automatiquement sur le joueur par <see cref="PlayerSplat"/> : aucune configuration de scène nécessaire.
/// Les dégâts passent par <see cref="TakeDamage"/> (appelé quand un ennemi touche le joueur).
/// </summary>
public class PlayerHealth : MonoBehaviour
{
    [SerializeField] private int maxHealth = 5;
    [Tooltip("Pastilles de vie (une par PV).")]
    [SerializeField] private Color fullColor = new Color32(232, 72, 96, 255);
    [SerializeField] private Color emptyColor = new Color32(30, 20, 28, 170);

    public int Current { get; private set; }
    public int Max => maxHealth;
    public bool IsDead => Current <= 0;

    /// <summary>Déclenché à chaque changement de PV (valeur actuelle, maximum).</summary>
    public event Action<int, int> Changed;
    public event Action Died;

    static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);

    Image[] pips;
    RectTransform pipsRoot;
    TextMeshProUGUI label;
    Coroutine hurtRoutine;

    void Awake()
    {
        Current = maxHealth;
        BuildHud();
        Refresh();
    }

    void Update()
    {
        // Dernier PV : les pastilles pulsent doucement pour prévenir.
        if (pips == null || IsDead)
            return;

        float pulse = Current == 1 ? 1f + 0.12f * Mathf.Sin(Time.unscaledTime * 9f) : 1f;
        if (hurtRoutine == null)
            pipsRoot.localScale = Vector3.one * pulse;
    }

    /// <summary>Retire des PV. Renvoie true si le joueur meurt de ce coup.</summary>
    public bool TakeDamage(int amount = 1)
    {
        if (IsDead)
            return false;

        Current = Mathf.Max(0, Current - amount);
        Refresh();
        Changed?.Invoke(Current, maxHealth);

        if (hurtRoutine != null) StopCoroutine(hurtRoutine);
        hurtRoutine = StartCoroutine(HurtFlash());

        if (IsDead)
        {
            Died?.Invoke();
            return true;
        }

        return false;
    }

    // ---------- HUD ----------

    void Refresh()
    {
        if (pips == null)
            return;

        for (int i = 0; i < pips.Length; i++)
            pips[i].color = i < Current ? fullColor : emptyColor;

        label.text = "PV";
    }

    IEnumerator HurtFlash()
    {
        const float duration = 0.45f;
        float t = 0f;

        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / duration);

            // Petit "shake" qui s'éteint + flash blanc sur les pastilles pleines.
            float shake = (1f - k) * 10f * Mathf.Sin(k * 40f);
            pipsRoot.anchoredPosition = new Vector2(40f + shake, 40f);
            pipsRoot.localScale = Vector3.one * Mathf.Lerp(1.25f, 1f, k);

            for (int i = 0; i < Mathf.Min(Current, pips.Length); i++)
                pips[i].color = Color.Lerp(Color.white, fullColor, k);

            yield return null;
        }

        pipsRoot.anchoredPosition = new Vector2(40f, 40f);
        pipsRoot.localScale = Vector3.one;
        Refresh();
        hurtRoutine = null;
    }

    void BuildHud()
    {
        GameObject canvasGo = new GameObject("HealthHudCanvas", typeof(Canvas), typeof(CanvasScaler));
        canvasGo.transform.SetParent(transform, false);

        Canvas canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = ReferenceResolution;
        scaler.matchWidthOrHeight = 0.5f;

        // Conteneur ancré en bas à gauche.
        GameObject rootGo = new GameObject("Health", typeof(RectTransform));
        rootGo.transform.SetParent(canvasGo.transform, false);
        pipsRoot = rootGo.GetComponent<RectTransform>();
        pipsRoot.anchorMin = pipsRoot.anchorMax = pipsRoot.pivot = Vector2.zero;
        pipsRoot.anchoredPosition = new Vector2(40f, 40f);

        const float pipWidth = 58f;
        const float pipHeight = 26f;
        const float spacing = 8f;
        const float labelWidth = 70f;

        pipsRoot.sizeDelta = new Vector2(labelWidth + maxHealth * (pipWidth + spacing), pipHeight);

        // Libellé "PV"
        GameObject labelGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelGo.transform.SetParent(pipsRoot, false);
        RectTransform labelRect = labelGo.GetComponent<RectTransform>();
        labelRect.anchorMin = labelRect.anchorMax = labelRect.pivot = new Vector2(0f, 0.5f);
        labelRect.anchoredPosition = Vector2.zero;
        labelRect.sizeDelta = new Vector2(labelWidth, 40f);
        label = labelGo.GetComponent<TextMeshProUGUI>();
        label.fontSize = 34;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.color = Color.white;
        label.outlineWidth = 0.25f;
        label.outlineColor = new Color32(20, 10, 20, 255);
        label.raycastTarget = false;

        // Une pastille arrondie par PV.
        Sprite pipSprite = MakeRoundedSprite();
        pips = new Image[maxHealth];

        for (int i = 0; i < maxHealth; i++)
        {
            GameObject pipGo = new GameObject("Pip" + i, typeof(RectTransform), typeof(Image));
            pipGo.transform.SetParent(pipsRoot, false);

            RectTransform rect = pipGo.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(labelWidth + i * (pipWidth + spacing), 0f);
            rect.sizeDelta = new Vector2(pipWidth, pipHeight);

            Image image = pipGo.GetComponent<Image>();
            image.sprite = pipSprite;
            image.type = Image.Type.Sliced;
            image.raycastTarget = false;
            pips[i] = image;
        }
    }

    static Sprite roundedSprite;

    static Sprite MakeRoundedSprite()
    {
        if (roundedSprite != null)
            return roundedSprite;

        const int size = 32;
        const float radius = 12f;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;

        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // Distance au coin le plus proche pour arrondir les angles.
                float cx = Mathf.Clamp(x + 0.5f, radius, size - radius);
                float cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(radius - d + 0.5f));
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();

        Vector4 border = new Vector4(radius, radius, radius, radius);
        roundedSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                                      SpriteMeshType.FullRect, border);
        return roundedSprite;
    }
}
