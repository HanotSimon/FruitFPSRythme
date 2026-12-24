using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Base des éléments d'affichage dessinés par code : il suffit d'écrire <see cref="Draw"/> avec le crayon,
/// et d'appeler <see cref="Redraw"/> quand quelque chose a changé.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public abstract class NeonGraphic : MaskableGraphic
{
    static readonly NeonPen Pen = new NeonPen();
    static Texture2D haloTexture;

    protected abstract void Draw(NeonPen pen);

    /// <summary>Crée un élément dessiné, posé au centre de son parent.</summary>
    public static T Create<T>(string name, Transform parent) where T : NeonGraphic
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
        go.transform.SetParent(parent, false);
        go.GetComponent<RectTransform>().sizeDelta = Vector2.zero;

        T graphic = go.AddComponent<T>();
        graphic.raycastTarget = false;
        return graphic;
    }

    public void Redraw()
    {
        SetVerticesDirty();
    }

    public override Texture mainTexture => haloTexture != null ? haloTexture : haloTexture = CreateHaloTexture();

    protected sealed override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();

        Canvas root = canvas != null ? canvas.rootCanvas : null;
        Pen.Begin(mesh, root != null && root.scaleFactor > 0f ? 1f / root.scaleFactor : 1f);
        Draw(Pen);
    }

    // La façon dont un halo s'éteint, de 0 (contre le trait) à 1 (au bout) : vif au départ, puis longue traîne.
    static Texture2D CreateHaloTexture()
    {
        const int size = 64;
        Texture2D texture = new Texture2D(size, 1, TextureFormat.RGBA32, false);
        texture.name = "Halo";
        texture.wrapMode = TextureWrapMode.Clamp;

        Color32[] pixels = new Color32[size];
        for (int i = 0; i < size; i++)
            pixels[i] = new Color(1f, 1f, 1f, HaloCurve(i / (size - 1f)));

        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    public static float HaloCurve(float t)
    {
        float left = 1f - t;
        return 0.55f * left * left * left * left + 0.45f * left * left;
    }
}
