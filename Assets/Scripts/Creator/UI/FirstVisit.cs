using System;
using System.IO;
using UnityEngine;

/// <summary>Trois bulles à la toute première visite : où prendre un objet, où régler la map, où la tester.</summary>
public class FirstVisit : MonoBehaviour
{
    static readonly string[] Titles = { "Choisis un objet ici", "Règle la map là", "Teste quand tu veux" };
    static readonly string[] Texts =
    {
        "Clique sur une vignette, puis dans l'arène pour le poser.",
        "Musique, difficulté, ambiance... Tout est déjà réglé, change ce qui t'amuse.",
        "Ta map est déjà jouable. Un clic pour l'essayer, et tu reviens ici."
    };

    RectTransform root;
    NeonFrame bubble;
    int step = -1;
    float leftWidth, rightWidth, barHeight;

    static string SeenFile => Path.Combine(GameFolders.Root, ".createur-vu");

    /// <summary>Vrai tant que le joueur n'a jamais vu les bulles.</summary>
    public static bool Needed
    {
        get
        {
            try { return !File.Exists(SeenFile); }
            catch (Exception) { return false; }
        }
    }

    public static FirstVisit Open(float leftWidth, float rightWidth, float barHeight)
    {
        RectTransform root = NeonUI.CreateCanvas("Première visite", NeonUI.HudOrder + 50);
        FirstVisit visit = root.gameObject.AddComponent<FirstVisit>();
        visit.root = root;
        visit.leftWidth = leftWidth;
        visit.rightWidth = rightWidth;
        visit.barHeight = barHeight;
        CreatorSession.ToolsChanged += visit.OnTools;

        // Noté dès maintenant : même si le jeu est fermé au milieu, on ne les remontre pas.
        try { File.WriteAllText(SeenFile, "Les bulles d'aide du créateur ont été vues. Efface ce fichier pour les revoir."); }
        catch (Exception e) { Debug.LogWarning("Aide du créateur : " + e.Message); }

        visit.Show(0);
        return visit;
    }

    // Il a déjà compris : on passe à la suite sans attendre.
    void OnTools()
    {
        if (step == 0 && CreatorSession.Placing != null)
            Show(1);
    }

    void OnDestroy()
    {
        CreatorSession.ToolsChanged -= OnTools;
    }

    /// <summary>Affiche une bulle (0 à 2). Au-delà, l'aide se ferme.</summary>
    public void Show(int index)
    {
        if (bubble != null)
            Destroy(bubble.gameObject);

        step = index;
        if (index >= Titles.Length)
        {
            Destroy(gameObject);
            return;
        }

        bubble = NeonUI.Card(root, 10f, 22f, NeonStyle.Gold);
        const float width = 430f;
        if (index == 0)
            bubble.Place(TextAnchor.UpperLeft, leftWidth + 40f, barHeight + 150f, width, 0f);
        else if (index == 1)
            bubble.Place(TextAnchor.UpperRight, rightWidth + 40f, barHeight + 150f, width, 0f);
        else
            bubble.Place(TextAnchor.UpperRight, 24f, barHeight + 40f, width, 0f);
        bubble.FitHeight();

        BubbleTip tip = NeonGraphic.Create<BubbleTip>("Pointe", bubble.transform).Free();
        tip.Side = index;
        tip.Stretch();

        NeonUI.Title(bubble, Titles[index], 34f, NeonStyle.Gold);
        NeonUI.Paragraph(bubble, Texts[index], 23f);
        RectTransform row = NeonUI.Row(bubble, 10f);
        NeonUI.Label(row, index + 1 + " / " + Titles.Length, 20f, NeonStyle.TextDim).FillWidth();
        bool last = index == Titles.Length - 1;
        if (!last)
            NeonUI.Button(row, "Passer", () => Show(Titles.Length), ButtonStyle.Quiet).TextSize(22f);
        NeonUI.Button(row, last ? "COMPRIS" : "SUIVANT", () => Show(index + 1)).Accent(NeonStyle.Gold).TextSize(24f);
        UiReveal.Play(bubble, 0f);
    }

    /// <summary>La flèche de la bulle : vers la gauche, la droite ou le haut.</summary>
    class BubbleTip : NeonGraphic
    {
        public int Side;

        protected override void Draw(NeonPen pen)
        {
            Rect r = rectTransform.rect;
            const float size = 18f;
            Vector2 a, b, tip;
            if (Side == 2)
            {
                float x = r.xMax - 110f;
                a = new Vector2(x - size, r.yMax);
                b = new Vector2(x + size, r.yMax);
                tip = new Vector2(x, r.yMax + size * 1.4f);
            }
            else
            {
                float x = Side == 0 ? r.xMin : r.xMax, y = r.yMax - 60f;
                a = new Vector2(x, y - size);
                b = new Vector2(x, y + size);
                tip = new Vector2(x + (Side == 0 ? -size : size) * 1.4f, y);
            }

            pen.Alpha = color.a;
            pen.Glow(16f, 0.5f);
            pen.From(a);
            pen.To(tip);
            pen.To(b);
            pen.Fill(NeonStyle.Gold);
            pen.Glow(0f, 0f);
        }
    }
}
