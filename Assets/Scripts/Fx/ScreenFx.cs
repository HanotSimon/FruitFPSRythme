using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Ce qui se passe sur l'écran lui-même, sous l'affichage du jeu : voile de couleur et lignes de vitesse.
/// Le centre reste toujours dégagé, pour viser. Animé en temps réel, même quand le jeu est figé.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class ScreenFx : MaskableGraphic
{
    const int LineCount = 52;
    const float RedrawsPerSecond = 20f;     // les lignes changent de place vingt fois par seconde
    const int VeilSteps = 6;                // finesse du dégradé du voile

    Canvas screenCanvas;
    Color veilColor;
    float veilAlpha;
    float veilAge;
    float veilDuration;
    float wantedSpeed;
    float speed;
    float lineClock;
    int lineSeed;
    bool drawn;

    /// <summary>Crée le canvas des effets d'écran.</summary>
    public static ScreenFx Create(Transform parent)
    {
        GameObject go = new GameObject("Effets d'écran");
        go.transform.SetParent(parent, false);
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -20;

        GameObject child = new GameObject("Voile et vitesse", typeof(RectTransform));
        child.transform.SetParent(go.transform, false);
        RectTransform rect = (RectTransform)child.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;

        ScreenFx screen = child.AddComponent<ScreenFx>();
        screen.screenCanvas = canvas;
        screen.raycastTarget = false;
        canvas.enabled = false;
        return screen;
    }

    /// <summary>Voile de couleur sur tout l'écran, plus léger au centre.</summary>
    public void Flash(Color flash, float alpha, float duration)
    {
        // Un voile plus faible n'efface pas celui en cours.
        if (alpha <= 0f || alpha < VeilNow())
            return;

        veilColor = flash;
        veilAlpha = Mathf.Clamp01(alpha);
        veilDuration = Mathf.Max(0.02f, duration);
        veilAge = 0f;
    }

    /// <summary>Lignes de vitesse : à rappeler à chaque image tant qu'elles doivent rester.</summary>
    public void Lines(float strength)
    {
        wantedSpeed = Mathf.Max(wantedSpeed, Mathf.Clamp01(strength));
    }

    float VeilNow()
    {
        if (veilAge >= veilDuration)
            return 0f;
        float left = 1f - veilAge / veilDuration;
        return veilAlpha * left * left;
    }

    void LateUpdate()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

        // Elles apparaissent d'un coup et s'effacent en douceur.
        speed = Mathf.MoveTowards(speed, wantedSpeed, dt * (wantedSpeed > speed ? 9f : 3.5f));
        wantedSpeed = 0f;

        lineClock += dt * RedrawsPerSecond;
        if (lineClock >= 1f)
        {
            lineClock %= 1f;
            lineSeed++;
        }

        bool visible = speed > 0.01f || VeilNow() > 0.002f;
        if (screenCanvas.enabled != visible)
            screenCanvas.enabled = visible;

        if (visible || drawn)
            SetVerticesDirty();
        drawn = visible;

        veilAge += dt;
    }

    // ---------- Dessin ----------

    protected override void OnPopulateMesh(VertexHelper shape)
    {
        shape.Clear();
        Rect rect = GetPixelAdjustedRect();
        if (rect.width <= 0f || rect.height <= 0f)
            return;

        float veil = VeilNow();
        if (veil > 0.002f)
            Veil(shape, rect, veil);
        if (speed > 0.01f)
            SpeedLines(shape, rect);
    }

    // Grille dont l'opacité monte vers les bords : on devine le flash sans perdre sa cible.
    void Veil(VertexHelper shape, Rect rect, float alpha)
    {
        int first = shape.currentVertCount;
        for (int y = 0; y <= VeilSteps; y++)
        {
            for (int x = 0; x <= VeilSteps; x++)
            {
                Vector2 place = new Vector2((float)x / VeilSteps, (float)y / VeilSteps);
                float edge = Mathf.Clamp01((place * 2f - Vector2.one).magnitude / 1.15f);
                Color tint = veilColor;
                tint.a = alpha * Mathf.Lerp(0.42f, 1f, edge * edge);
                shape.AddVert(new Vector3(rect.x + place.x * rect.width, rect.y + place.y * rect.height), tint, Vector4.zero);
            }
        }

        int row = VeilSteps + 1;
        for (int y = 0; y < VeilSteps; y++)
        {
            for (int x = 0; x < VeilSteps; x++)
            {
                int a = first + y * row + x;
                shape.AddTriangle(a, a + row, a + 1);
                shape.AddTriangle(a + 1, a + row, a + row + 1);
            }
        }
    }

    // Des éclats de lumière qui pointent vers le centre, comme dans une planche de manga.
    void SpeedLines(VertexHelper shape, Rect rect)
    {
        Vector2 center = rect.center;
        Vector2 half = rect.size * 0.5f;
        float pixel = rect.height / 1080f;
        int count = Mathf.RoundToInt(LineCount * Mathf.Lerp(0.45f, 1f, speed));

        for (int i = 0; i < count; i++)
        {
            float a = Hash(i, 0), b = Hash(i, 1), c = Hash(i, 2);
            float angle = (i + a * 0.9f) / count * Mathf.PI * 2f;
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

            // Une ellipse aux proportions de l'écran : les lignes s'arrêtent à la même distance du bord partout.
            Vector2 outward = new Vector2(direction.x * half.x, direction.y * half.y);
            float tip = Mathf.Lerp(1.02f, 0.66f, speed) + b * 0.42f;
            Vector2 start = center + outward * tip;
            Vector2 end = center + outward * 1.55f;

            Vector2 along = outward.normalized;
            Vector2 side = new Vector2(-along.y, along.x) * (pixel * Mathf.Lerp(2f, 9f, c * c) * (0.6f + 0.4f * speed));

            Color light = Color.Lerp(NeonStyle.Text, NeonStyle.Cyan, c * 0.35f);
            Color faint = light;
            light.a = (0.14f + 0.3f * a) * speed;
            faint.a = 0f;

            int first = shape.currentVertCount;
            shape.AddVert(start, faint, Vector4.zero);
            shape.AddVert(end - side, light, Vector4.zero);
            shape.AddVert(end + side, light, Vector4.zero);
            shape.AddTriangle(first, first + 1, first + 2);
        }
    }

    // Hasard stable entre deux changements de lignes, sans rien garder en mémoire.
    float Hash(int line, int channel)
    {
        float value = Mathf.Sin((line * 12.9898f + channel * 78.233f + lineSeed * 37.719f) % 6283f) * 43758.547f;
        return value - Mathf.Floor(value);
    }
}
