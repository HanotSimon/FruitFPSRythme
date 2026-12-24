using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Textes posés dans le monde (« +100 », « ×3 »...) : ils jaillissent, montent, puis s'effacent.
/// Toujours face à la caméra et visibles à travers le décor ; de loin, ils grossissent pour rester lisibles.
/// </summary>
public class WorldTexts
{
    const int Limit = 14;
    const float Life = 0.95f;
    const float LetterHeight = 0.75f;       // taille d'un texte de taille 1, en mètres, vu de près
    const float NearDistance = 12f;         // au-delà, le texte grossit avec la distance

    class Popup
    {
        public Transform root;
        public TextMeshPro face;
        public TextMeshPro shadow;
        public Vector3 position;
        public Color color;
        public float size;
        public float lean;
        public float age;
        public bool active;
    }

    readonly Popup[] popups = new Popup[Limit];
    readonly Transform parent;
    readonly TMP_FontAsset font;
    readonly Material faceMaterial;
    readonly Material shadowMaterial;
    int next;

    public WorldTexts(Transform parent)
    {
        this.parent = parent;
        font = NeonStyle.TitleFont;
        if (font == null)
            return;

        // Les chiffres sont préparés d'avance : dessiner une lettre pour la première fois prend du temps.
        font.TryAddCharacters("0123456789+-×!% PERFECTGOODMISS");

        faceMaterial = CopyMaterial("Texte du monde", 3991);
        faceMaterial.SetColor(ShaderUtilities.ID_FaceColor, new Color(1.2f, 1.2f, 1.2f, 1f));     // un peu plus de 1 : le texte luit
        shadowMaterial = CopyMaterial("Contour du texte", 3990);
        shadowMaterial.SetFloat(ShaderUtilities.ID_FaceDilate, 0.55f);
    }

    Material CopyMaterial(string name, int queue)
    {
        Material material = new Material(font.material) { name = name, renderQueue = queue };
        material.SetFloat("unity_GUIZTestMode", (float)CompareFunction.Always);
        return material;
    }

    public void Show(Vector3 position, string text, Color color, float size)
    {
        if (font == null || string.IsNullOrEmpty(text))
            return;

        Popup popup = popups[next] ?? (popups[next] = Create());
        next = (next + 1) % Limit;

        color.a = 1f;
        popup.position = position;
        popup.color = Color.Lerp(color, Color.white, 0.25f);
        popup.size = size;
        popup.lean = Random.Range(-9f, 4f);
        popup.age = 0f;
        popup.active = true;
        popup.face.text = text;
        popup.shadow.text = text;
        popup.root.gameObject.SetActive(true);
    }

    Popup Create()
    {
        Popup popup = new Popup { root = new GameObject("Texte").transform };
        popup.root.SetParent(parent, false);

        // Pas de mot-clé « contour » du shader (il peut manquer dans un build) : le contour est un second texte, plus gras.
        popup.shadow = CreateText(popup.root, shadowMaterial);
        popup.shadow.color = NeonStyle.Background;
        popup.face = CreateText(popup.root, faceMaterial);
        return popup;
    }

    TextMeshPro CreateText(Transform root, Material material)
    {
        TextMeshPro text = new GameObject("Lettres").AddComponent<TextMeshPro>();
        text.transform.SetParent(root, false);
        text.font = font;
        text.fontSharedMaterial = material;
        text.fontSize = 10f;                    // 10 = un mètre de haut environ, à l'échelle 1
        text.fontStyle = FontStyles.Italic;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;

        MeshRenderer renderer = text.GetComponent<MeshRenderer>();
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return text;
    }

    public void Tick(float dt, Transform camera)
    {
        for (int i = 0; i < Limit; i++)
        {
            Popup popup = popups[i];
            if (popup == null || !popup.active)
                continue;

            float progress = popup.age / Life;
            if (progress >= 1f)
            {
                popup.active = false;
                popup.root.gameObject.SetActive(false);
                continue;
            }

            float distance = Vector3.Distance(camera.position, popup.position);
            float scale = LetterHeight * popup.size * Mathf.Max(1f, Mathf.Pow(distance / NearDistance, 0.8f));
            float pop = FxEase.OutBack(popup.age / 0.2f, 2.6f) * Mathf.Lerp(1f, 0.85f, progress);
            float visible = 1f - FxEase.Smooth((progress - 0.62f) / 0.38f);
            float rise = 0.4f + 1.5f * FxEase.OutCubic(progress);

            popup.root.SetPositionAndRotation(
                popup.position + Vector3.up * (rise * scale),
                camera.rotation * Quaternion.Euler(0f, 0f, popup.lean * (1f - 0.6f * progress)));
            popup.root.localScale = Vector3.one * Mathf.Max(0.001f, scale * pop);

            popup.face.color = NeonStyle.Fade(popup.color, visible);
            popup.shadow.alpha = visible * 0.9f;
            popup.age += dt;
        }
    }
}
