using TMPro;
using UnityEngine;

/// <summary>
/// L'écran de chargement : cache la map tant que la partie n'est pas prête, avec son nom et un conseil,
/// puis s'efface pour laisser place au compte à rebours.
/// </summary>
public class LoadingView : NeonGraphic
{
    const float FadeTime = 0.35f;
    // Un chargement presque instantané n'affiche pas de texte : il ne ferait que clignoter.
    const float TextDelay = 0.2f;

    static readonly string[] Tips =
    {
        "Plus tu vas vite, plus chaque beat rapporte : jusqu'à ×3.",
        "Un dash Perfect se recharge aussitôt. Enchaîne.",
        "Le finisher traverse toute l'arène. Vise loin.",
        "Saute en l'air pile sur un beat, n'importe lequel.",
        "Lance ton couteau en rythme : il explose.",
        "Un fruit explosif en fait sauter d'autres. Attends qu'ils se regroupent.",
        "Colle-toi à un mur et repars d'un coup : la vitesse, c'est des points.",
        "Tirer hors rythme tue quand même, mais ne rapporte rien.",
        "Perds un beat et ton combo repart de zéro.",
        "Le cercle touche l'anneau blanc ? C'est maintenant."
    };

    /// <summary>Secondes depuis l'apparition, pour l'animation.</summary>
    public float clock;

    CanvasGroup group;
    CanvasGroup texts;

    public static LoadingView Create(Transform parent)
    {
        LoadingView view = Create<LoadingView>("Chargement", parent);
        view.group = view.gameObject.AddComponent<CanvasGroup>();

        RectTransform area = HudKit.Area("Textes", view.transform, new Vector2(0.5f, 0.5f), Vector2.zero);
        view.texts = area.gameObject.AddComponent<CanvasGroup>();
        view.texts.alpha = 0f;

        MapData map = GameSession.Map;
        if (map != null)
            Write(HudKit.Title("Nom", area, 92f, NeonStyle.Text), 96f, map.name.ToUpperInvariant());
        Write(HudKit.Title("Chargement", area, 40f, NeonStyle.Pink), -52f, "CHARGEMENT...");
        Write(HudKit.Label("Conseil", area, 25f, NeonStyle.TextDim), -118f, Tips[Random.Range(0, Tips.Length)]);
        Write(HudKit.Label("Annuler", area, 20f, NeonStyle.TextDim), -176f, "Échap : revenir");
        return view;
    }

    static void Write(TextMeshProUGUI text, float y, string content)
    {
        text.rectTransform.anchoredPosition = new Vector2(0f, y);
        text.text = content;
    }

    void LateUpdate()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

        // La partie existe dès que la musique est prête. Si le chargement échoue, le fond noir reste
        // derrière le message d'erreur.
        if (GameStateManager.Instance != null)
        {
            group.alpha -= dt / FadeTime;
            if (group.alpha <= 0f)
                gameObject.SetActive(false);
            return;
        }

        clock += dt;
        bool showTexts = LevelManager.Loading && clock > TextDelay;
        texts.alpha = Mathf.MoveTowards(texts.alpha, showTexts ? 1f : 0f, dt * 6f);
        Redraw();
    }

    protected override void Draw(NeonPen pen)
    {
        // Assez grand pour déborder de tous les écrans.
        pen.From(-2400f, -1200f);
        pen.To(2400f, -1200f);
        pen.To(2400f, 1200f);
        pen.To(-2400f, 1200f);
        pen.Fill(Color.Lerp(NeonStyle.Background, NeonStyle.Panel, 0.8f), NeonStyle.Background);

        DrawDecor(pen);

        pen.Alpha = texts != null ? texts.alpha : 1f;
        DrawTrack(pen);
    }

    // Deux grands éclairs en retrait et des diagonales : la scène avant que les lumières s'allument.
    void DrawDecor(NeonPen pen)
    {
        float breath = 0.5f + 0.5f * Mathf.Sin(clock * 4f);
        for (int side = -1; side <= 1; side += 2)
        {
            Color tint = side < 0 ? NeonStyle.Violet : NeonStyle.Pink;
            pen.Alpha = 1f;
            pen.Glow(46f, 0.8f);
            pen.Lightning(new Vector2(side * 640f, 0f), 640f, Color.Lerp(NeonStyle.Background, tint, 0.16f + 0.08f * breath));

            pen.Alpha = 0.3f;
            pen.Glow(14f, 0.6f);
            for (int i = 0; i < 3; i++)
            {
                float x = side * (820f + i * 46f);
                pen.Line(new Vector2(x - 150f, -620f), new Vector2(x + 150f, 620f), 4f - i, tint);
            }
        }
        pen.Glow(0f, 0f);
    }

    // Un éclair qui court le long d'un trait : on voit que ça travaille.
    void DrawTrack(NeonPen pen)
    {
        const float width = 620f;
        Vector2 left = new Vector2(-width * 0.5f, 6f), right = new Vector2(width * 0.5f, 6f);
        pen.Line(left, right, 2f, NeonStyle.Fade(NeonStyle.TextDim, 0.35f));

        float head = Mathf.Repeat(clock * 0.75f, 1.3f);
        float tail = Mathf.Clamp01(head - 0.3f);
        head = Mathf.Clamp01(head);
        if (head - tail < 0.02f)
            return;

        pen.Glow(16f, 0.8f);
        pen.Bolt(Vector2.Lerp(left, right, tail), Vector2.Lerp(left, right, head), 13f,
                 Mathf.FloorToInt(clock / 0.06f) * 17, 1.5f, NeonStyle.Pink, 5f);
    }
}
