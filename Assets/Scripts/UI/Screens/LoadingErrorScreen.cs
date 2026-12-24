using UnityEngine;

/// <summary>La map ne peut pas démarrer : dit pourquoi, et ce qu'il faut corriger.</summary>
public static class LoadingErrorScreen
{
    public static void Show(MapData map, string message)
    {
        UiScreen.Open<LoadingErrorView>(s =>
        {
            s.Map = map;
            s.Message = message;
        });
        Sfx.Play(SoundId.UiError);
    }
}

public class LoadingErrorView : UiScreen
{
    public MapData Map;
    public string Message;

    protected override void Build(RectTransform root)
    {
        NeonUI.Veil(root, 0.88f);

        NeonFrame card = NeonUI.Card(root, 22f, 48f, NeonStyle.Danger);
        card.Place(TextAnchor.MiddleCenter, 0f, 0f, 1120f, 0f).FitHeight();
        card.Corner = true;
        card.Slashes = 4;

        RectTransform title = NeonUI.Row(card, 20f);
        NeonUI.Icon(title, UiIcon.Warning, 58f, NeonStyle.Danger);
        NeonUI.Title(title, "PANNE DE SON", 62f, NeonStyle.Danger);
        if (Map != null)
            NeonUI.Label(card, "« " + NeonUI.Plain(Map.name) + " » ne peut pas démarrer.", 28f);
        NeonUI.Separator(card, NeonStyle.Danger);
        NeonUI.Paragraph(card, NeonUI.Plain(Message), 27f);
        NeonUI.Paragraph(card, "Une fois le fichier corrigé, clique sur Réessayer : pas besoin de relancer le jeu.", 23f, NeonStyle.TextDim);
        NeonUI.Space(card, 6f);

        RectTransform buttons = NeonUI.Row(card, 16f);
        NeonUI.Button(buttons, GameSession.IsTest ? "Retour à l'éditeur" : "Retour", GameSession.Leave, ButtonStyle.Quiet, UiIcon.Left).Height(68f);
        NeonUI.Space(buttons);
        NeonUI.Button(buttons, "Ouvrir le dossier des musiques", () => GameFolders.Open(GameFolders.Music), ButtonStyle.Normal, UiIcon.Folder).Height(68f);
        NeonUI.Button(buttons, "RÉESSAYER", Retry, ButtonStyle.Primary, UiIcon.Refresh).Height(68f);
    }

    static void Retry()
    {
        MusicLibrary.Refresh();
        GameSession.Restart();
    }

    protected override void OnEnter()
    {
        Retry();
    }

    protected override void OnEscape()
    {
        Sfx.Play(SoundId.UiBack);
        GameSession.Leave();
    }
}
