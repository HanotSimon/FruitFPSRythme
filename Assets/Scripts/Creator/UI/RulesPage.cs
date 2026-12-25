using TMPro;
using UnityEngine;

/// <summary>Onglet RÈGLES : le score à atteindre, les vies, et les réglages fins du joueur.</summary>
public class RulesPage : CreatorPage
{
    static readonly string[] Ends = { "Après le dernier beat", "Fin de la musique" };

    protected override void Build()
    {
        Section(Content, "Score à atteindre");
        TextMeshProUGUI score = NeonUI.Title(Content, "", 40f, NeonStyle.Gold);
        TextMeshProUGUI how = Note(Content, "");
        NeonToggle automatic = NeonUI.Toggle(Content, "Automatique", Map.rules.autoScore, SetAutomatic)
            .Tip("Le score suit le nombre de beats de la musique et la difficulté.");
        NeonSlider manual = Slider(Content, "Score", "Score à atteindre", 0f, 60000f, 100f, "",
            () => Map.rules.requiredScore, v => Map.rules.requiredScore = Mathf.RoundToInt(v)).ShowAs(v => NeonUI.Number(Mathf.RoundToInt(v)));

        Follow(() =>
        {
            SongInfo song = MusicLibrary.Find(Map.music);
            bool known = song != null && song.beats.Count > 0;
            int advised = known ? MapRules.SuggestedScore(song.beats, Map.difficulty) : 0;

            automatic.SetValue(Map.rules.autoScore, false);
            manual.Show(!Map.rules.autoScore);
            // Une réglette à l'échelle de la musique : utile pour 20 beats comme pour 600.
            float top = Mathf.Max(2000f, Mathf.Ceil(Mathf.Max(advised * 3f, Map.rules.requiredScore) / 1000f) * 1000f);
            if (!Mathf.Approximately(top, scoreTop))
            {
                scoreTop = top;
                manual.SetRange(0f, top);
                manual.SetValue(Map.rules.requiredScore, false);
            }

            int required = Map.rules.autoScore ? advised : Map.rules.requiredScore;
            score.text = known || !Map.rules.autoScore ? NeonUI.Number(required) + " points" : "?";
            how.text = !known ? "Choisis une musique : le score se calcule d'après ses beats."
                : Map.rules.autoScore ? MenuParts.Beats(song.beats.Count) + " en " + MapRules.NameOf(Map.difficulty) + " = " + NeonUI.Number(advised) + " points"
                : "Conseillé pour " + MenuParts.Beats(song.beats.Count) + " : " + NeonUI.Number(advised) + " points";
        });

        Section(Content, "Vies");
        Slider(Content, "Points de vie", "Points de vie", 1f, 20f, 1f, "", () => Map.rules.health, v => Map.rules.health = Mathf.RoundToInt(v))
            .Accent(NeonStyle.Pink);

        Foldout(Content, "Réglages fins", "regles", BuildFine);
    }

    float scoreTop;

    static void SetAutomatic(bool on)
    {
        CreatorSession.Change(on ? "Score automatique" : "Score choisi à la main", () =>
        {
            // On part du score conseillé : c'est un bon point de départ pour le régler soi-même.
            SongInfo song = MusicLibrary.Find(Map.music);
            if (!on && Map.rules.requiredScore <= 0 && song != null)
                Map.rules.requiredScore = MapRules.SuggestedScore(song.beats, Map.difficulty);
            Map.rules.autoScore = on;
        });
    }

    void BuildFine(RectTransform part)
    {
        Section(part, "Timing");
        RectTransform frame = NeonUI.NewRect("Schéma", part).Height(44f);
        TimingPicture picture = TimingPicture.Create(frame).Stretch(0f, 8f, 0f, 8f);
        Note(part, "Au centre, le beat. En or, Perfect. En menthe, Good.");
        Slider(part, "Perfect : avant et après le beat", "Fenêtre Perfect", 20f, 300f, 5f, "ms", () => Map.rules.perfectWindow * 1000f, v =>
        {
            Map.rules.perfectWindow = v / 1000f;
            Map.rules.goodWindow = Mathf.Max(Map.rules.goodWindow, Map.rules.perfectWindow);
        }).Accent(NeonStyle.Perfect);
        Slider(part, "Good : avant et après le beat", "Fenêtre Good", 20f, 450f, 5f, "ms", () => Map.rules.goodWindow * 1000f, v =>
        {
            Map.rules.goodWindow = v / 1000f;
            Map.rules.perfectWindow = Mathf.Min(Map.rules.perfectWindow, Map.rules.goodWindow);
        }).Accent(NeonStyle.Good);
        Follow(() => picture.Set(Map.rules.perfectWindow, Map.rules.goodWindow));

        Section(part, "Joueur");
        Slider(part, "Vitesse", "Vitesse du joueur", 0f, 30f, 0.5f, "m/s", () => Map.rules.playerSpeed, v => Map.rules.playerSpeed = v)
            .ShowAs(v => OrNormal(v, "m/s")).Tip("Tout à gauche : la vitesse normale du jeu.");
        Slider(part, "Gravité", "Gravité", 0f, 60f, 1f, "m/s²", () => Map.rules.gravity, v => Map.rules.gravity = v)
            .ShowAs(v => OrNormal(v, "m/s²")).Tip("Petite : on plane. Grande : on retombe vite. Tout à gauche : la gravité normale du jeu.");
        Slider(part, "Hauteur du saut", "Hauteur du saut", 0f, 12f, 0.1f, "m", () => Map.rules.jumpHeight, v => Map.rules.jumpHeight = v)
            .ShowAs(v => OrNormal(v, "m")).Tip("Tout à gauche : la hauteur normale du jeu.");

        Section(part, "Fin de la map");
        NeonDropdown end = NeonUI.Dropdown(part, "", Ends, (int)Map.rules.end,
            i => CreatorSession.Change("Fin de la map", () => Map.rules.end = (MapEnd)i));
        NeonSlider delay = Slider(part, "Attente après le dernier beat", "Attente de fin", 0f, 30f, 0.5f, "s", () => Map.rules.endDelay, v => Map.rules.endDelay = v);
        Follow(() =>
        {
            end.SetIndex((int)Map.rules.end, false);
            delay.Show(Map.rules.end == MapEnd.AfterLastBeat);
        });
    }

    static string OrNormal(float value, string unit)
    {
        return value <= 0f ? "normale" : NeonUI.Number(value, 1) + "\u00A0" + unit;
    }
}
