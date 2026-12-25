using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>Onglet MAP : la musique, la difficulté, l'arène et l'ambiance.</summary>
public class MapPage : CreatorPage
{
    static readonly Difficulty[] Levels = { Difficulty.Easy, Difficulty.Normal, Difficulty.Hard, Difficulty.Hell };
    static readonly ArenaShape[] Shapes =
    {
        ArenaShape.Square, ArenaShape.Circle, ArenaShape.Hexagon, ArenaShape.Corridor, ArenaShape.Cross, ArenaShape.Islands
    };

    protected override void Build()
    {
        BuildMusic();
        BuildDifficulty();
        BuildArena();
        BuildAmbience();
        Foldout(Content, "Réglages fins", "map", BuildFine);
    }

    // ---------- Musique ----------

    void BuildMusic()
    {
        Section(Content, "Musique");
        TextMeshProUGUI title = NeonUI.Label(Content, "", 26f);
        TextMeshProUGUI details = Note(Content, "");
        NeonButton change = NeonUI.Button(Content, "CHANGER", () => SongLibrary.Open(), ButtonStyle.Normal, UiIcon.Music)
            .TextSize(24f).Height(50f);

        Follow(() =>
        {
            SongInfo song = MusicLibrary.Find(Map.music);
            string problem = MenuParts.ProblemOf(Map, song);
            title.text = song != null ? NeonUI.Plain(song.title) : string.IsNullOrEmpty(Map.music) ? "Aucune musique" : "Musique introuvable";
            title.color = problem == null ? NeonStyle.Text : NeonStyle.Danger;
            details.text = problem == null
                ? MenuParts.LengthOf(song) + "  -  " + MenuParts.Beats(song.beats.Count)
                : string.IsNullOrEmpty(Map.music) ? "Choisis-en une pour pouvoir jouer." : NeonUI.Plain(problem);
            change.Text = song == null ? "CHOISIR" : "CHANGER";
            change.Style = song == null ? ButtonStyle.Primary : ButtonStyle.Normal;
        });
    }

    // ---------- Difficulté ----------

    void BuildDifficulty()
    {
        Section(Content, "Difficulté");
        NeonButton[] buttons = new NeonButton[Levels.Length];
        RectTransform row = null;
        for (int i = 0; i < Levels.Length; i++)
        {
            if (i % 2 == 0)
                row = NeonUI.Row(Content, 8f);

            Difficulty level = Levels[i];
            buttons[i] = NeonUI.Button(row, MapRules.NameOf(level), () =>
                CreatorSession.Change("Difficulté : " + MapRules.NameOf(level), () => MapRules.ApplyDifficulty(Map, level)))
                .Accent(MenuParts.ColorOf(level)).TextSize(23f).Height(46f).FillWidth();
        }

        TextMeshProUGUI hint = Note(Content, "");
        Follow(() =>
        {
            for (int i = 0; i < Levels.Length; i++)
                buttons[i].Lit = Levels[i] == Map.difficulty;
            hint.text = HintOf(Map.difficulty);
        });
    }

    static string HintOf(Difficulty difficulty)
    {
        switch (difficulty)
        {
            case Difficulty.Easy: return "Beaucoup de vies, le rythme pardonne.";
            case Difficulty.Hard: return "Moins de vies, plus de fruits, timing serré. Il faut courir pour gagner.";
            case Difficulty.Hell: return "Presque pas de vies, une foule de fruits, timing de machine.";
            default: return "Il faut suivre le tempo, sans être parfait.";
        }
    }

    // ---------- Arène ----------

    void BuildArena()
    {
        Section(Content, "Arène");
        TextMeshProUGUI original = Note(Content, "Cette map garde l'arène de son niveau d'origine. Choisir une forme la remplace.", NeonStyle.Gold);
        RectTransform grid = NeonUI.Grid(Content, 98f, 98f, 8f);
        NeonButton[] chips = new NeonButton[Shapes.Length];
        for (int i = 0; i < Shapes.Length; i++)
        {
            ArenaShape shape = Shapes[i];
            chips[i] = Chip(grid, MapRules.NameOf(shape), () =>
            {
                if (Map.arena.shape == shape)
                    return;

                CreatorSession.Change("Forme : " + MapRules.NameOf(shape), () =>
                {
                    // L'arène d'origine d'un niveau contient son départ et ses apparitions : on les remplace en même temps qu'elle.
                    if (Map.arena.shape == ArenaShape.Project)
                        MapTemplates.AddStarts(Map);
                    Map.arena.shape = shape;
                });
            });
            ShapePicture.Create(chips[i].Body, shape).Stretch(14f, 10f, 14f, 34f);
        }

        NeonSlider size = Slider(Content, "Taille", "Taille de l'arène", 20f, 200f, 1f, "m",
            () => Map.arena.size, v => Map.arena.size = v);
        NeonSlider walls = Slider(Content, "Hauteur des murs", "Hauteur des murs", 0f, 40f, 1f, "m",
            () => Map.arena.wallHeight, v => Map.arena.wallHeight = v)
            .ShowAs(v => v <= 0f ? "aucun" : Mathf.RoundToInt(v) + "\u00A0m");
        walls.Tip("Sans murs, on peut tomber dans le vide.");

        Follow(() =>
        {
            bool project = Map.arena.shape == ArenaShape.Project;
            original.Show(project);
            size.interactable = walls.interactable = !project;
            for (int i = 0; i < Shapes.Length; i++)
                chips[i].Lit = Shapes[i] == Map.arena.shape;
        });
    }

    // ---------- Ambiance ----------

    void BuildAmbience()
    {
        Section(Content, "Ambiance");
        RectTransform grid = NeonUI.Grid(Content, 98f, 90f, 8f);
        List<NeonButton> chips = new List<NeonButton>();
        foreach (AmbiencePreset preset in AmbiencePresets.All)
        {
            NeonButton chip = Chip(grid, preset.displayName, () =>
                CreatorSession.Change("Ambiance : " + preset.displayName, () => Map.ambience = AmbiencePresets.Create(preset.id)))
                .Tip(preset.displayName);
            AmbiencePicture.Create(chip.Body, preset).Stretch(8f, 8f, 8f, 32f);
            chips.Add(chip);
        }

        Follow(() =>
        {
            for (int i = 0; i < chips.Count; i++)
                chips[i].Lit = AmbiencePresets.All[i].id == Map.ambience.preset;
        });
    }

    // ---------- Réglages fins ----------

    void BuildFine(RectTransform part)
    {
        Slider(part, "Décalage du son", "Décalage du son", -1000f, 1000f, 5f, "ms", () => Map.audioOffsetMs, v => Map.audioOffsetMs = v)
            .Tip("Si les beats tombent à côté de la musique : positif = beats plus tard, négatif = plus tôt.");

        TextMeshProUGUI locked = Note(part, "Choisis d'abord une ambiance ci-dessus pour changer ses couleurs.", NeonStyle.Gold);
        List<NeonWidget> looks = new List<NeonWidget>
        {
            Tint(part, "Haut du ciel", () => Map.ambience.skyTop, c => Map.ambience.skyTop = c),
            Tint(part, "Horizon", () => Map.ambience.skyHorizon, c => Map.ambience.skyHorizon = c),
            Tint(part, "Sol", () => Map.ambience.floor, c => Map.ambience.floor = c),
            Tint(part, "Murs", () => Map.ambience.walls, c => Map.ambience.walls = c),
            Tint(part, "Néons", () => Map.ambience.neon, c => Map.ambience.neon = c),
            Tint(part, "Lumière", () => Map.ambience.light, c => Map.ambience.light = c),
            Slider(part, "Force de la lumière", "Force de la lumière", 0f, 4f, 0.05f, "", () => Map.ambience.lightIntensity, v => Map.ambience.lightIntensity = v),
            Slider(part, "Brouillard", "Brouillard", 0f, 1f, 0.01f, "", () => Map.ambience.fog, v => Map.ambience.fog = v).Percent()
        };

        Follow(() =>
        {
            // L'ambiance « origine » laisse la scène telle quelle : ses couleurs n'auraient aucun effet.
            bool original = Map.ambience.preset == AmbiencePresets.Original;
            locked.Show(original);
            foreach (NeonWidget look in looks)
                look.interactable = !original;
        });
    }

    NeonColorField Tint(Component parent, string label, Func<Color> get, Action<Color> set)
    {
        return ColorPick(parent, label, "Couleur : " + label.ToLowerInvariant(), get, set);
    }
}
