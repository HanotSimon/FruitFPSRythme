using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Les actions de la barre du haut qui peuvent demander un avis : enregistrer, tester, quitter, surprendre.</summary>
public static class CreatorDialogs
{
    // Avertissement déjà accepté pour cette map : on ne le répète pas à chaque essai.
    static string acceptedWarning;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        acceptedWarning = null;
    }

    /// <summary>Enregistre et le dit. Faux si ça a raté.</summary>
    public static bool Save()
    {
        string error = CreatorSession.Save();
        if (error == null)
        {
            Toast.Success("Map enregistrée.");
            return true;
        }

        Modal.Message("Map non enregistrée", NeonUI.Plain(error) + "\nTa map est toujours là : tu peux réessayer.");
        return false;
    }

    public static void Leave()
    {
        if (SceneChanger.Busy)
            return;

        if (!CreatorSession.Dirty)
        {
            GoToMenu();
            return;
        }

        Modal.Choose("Quitter le créateur ?", "« " + NeonUI.Plain(CreatorSession.Map.name) + " » a des changements non enregistrés.",
            ("Annuler", null, ButtonStyle.Quiet),
            ("Ne pas enregistrer", GoToMenu, ButtonStyle.Danger),
            ("Enregistrer", () => { if (Save()) GoToMenu(); }, ButtonStyle.Primary));
    }

    /// <summary>Le jeu va se fermer avec des changements non enregistrés.</summary>
    public static void AskBeforeQuit(System.Action quit)
    {
        Modal.Choose("Quitter le jeu ?", "« " + NeonUI.Plain(CreatorSession.Map.name) + " » a des changements non enregistrés.",
            ("Annuler", null, ButtonStyle.Quiet),
            ("Ne pas enregistrer", quit, ButtonStyle.Danger),
            ("Enregistrer", () => { if (Save()) quit(); }, ButtonStyle.Primary));
    }

    /// <summary>Échap : on demande toujours, un appui de trop ne doit pas faire sortir.</summary>
    public static void LeaveFromKeyboard()
    {
        if (CreatorSession.Dirty)
            Leave();
        else if (!SceneChanger.Busy)
            Modal.Confirm("Quitter le créateur ?", "Tout est enregistré.", "Quitter", GoToMenu, no: "Rester");
    }

    static void GoToMenu()
    {
        GameSession.OpenMenu("creation");
    }

    public static void Surprise()
    {
        MapData current = CreatorSession.Map;
        CreatorSession.Placing = null;
        MapData next = RandomMapGenerator.Generate(Random.Range(1, int.MaxValue), current.name, current.music, current.difficulty);
        // L'arène, les fruits et l'ambiance changent ; l'objectif et la fin de la map restent ceux du joueur.
        next.rules.autoScore = current.rules.autoScore;
        next.rules.requiredScore = current.rules.requiredScore;
        next.rules.end = current.rules.end;
        next.rules.endDelay = current.rules.endDelay;
        CreatorSession.Replace("Surprends-moi", next);
        Toast.Info("Voilà une nouvelle map ! Ctrl + Z pour retrouver la tienne.");
    }

    // ---------- Tester ----------

    public static void Test()
    {
        if (SceneChanger.Busy)
            return;

        MapData map = CreatorSession.Map;
        SongInfo song = MusicLibrary.Find(map.music);
        if (song == null || !song.IsPlayable)
        {
            string text = string.IsNullOrEmpty(map.music)
                ? "Il faut une musique pour jouer : choisis-en une et c'est parti."
                : song == null
                    ? "La musique de cette map est introuvable. Remets son dossier dans Musiques puis actualise, ou choisis-en une autre."
                    : NeonUI.Plain(song.errors[0]);
            Modal.Choose("Pas de musique, pas de concert", text,
                ("Fermer", null, ButtonStyle.Quiet),
                ("Choisir une musique", SongLibrary.Open, ButtonStyle.Primary));
            return;
        }

        string warning = WarningOf(map);
        string known = map.id + warning;
        if (warning.Length == 0 || known == acceptedWarning)
        {
            Launch();
            return;
        }

        Modal.Choose("Un détail avant de jouer", warning,
            ("Revenir à la map", null, ButtonStyle.Quiet),
            ("Tester quand même", () =>
            {
                acceptedWarning = known;
                Launch();
            }, ButtonStyle.Primary));
    }

    static void Launch()
    {
        // Le test enregistre la map. Si Windows refuse, on le dit avant de changer de scène.
        string error = CreatorSession.Save();
        if (error == null)
        {
            CreatorSession.Test();
            return;
        }

        Modal.Choose("Map non enregistrée", NeonUI.Plain(error),
            ("Annuler", null, ButtonStyle.Quiet),
            ("Tester sans enregistrer", () => CreatorSession.Test(), ButtonStyle.Normal));
    }

    /// <summary>Ce qui rendrait la partie bizarre, sans l'empêcher. Vide si tout va bien.</summary>
    static string WarningOf(MapData map)
    {
        List<string> problems = new List<string>();

        // L'arène d'origine d'un niveau a déjà son départ et ses apparitions.
        if (map.arena.shape == ArenaShape.Project)
            return "";

        if (CreatorSession.CountOf(ObjectCatalog.FruitSpawn) == 0)
            problems.Add("Aucun point d'apparition des fruits : ils arriveront autour du départ. Pose tes propres points pour choisir où.");

        MapObject start = map.objects.Find(o => o.type == ObjectCatalog.PlayerStart);
        if (start == null)
            problems.Add("Aucun départ du joueur : il partira du centre de l'arène.");
        else if (!HasFloor(map, start))
            problems.Add("Le départ du joueur est au-dessus du vide : la chute risque d'être longue.");

        return string.Join("\n\n", problems);
    }

    static bool HasFloor(MapData map, MapObject start)
    {
        if (start.position.y > -1f && ArenaShapes.Contains(map.arena, start.position))
            return true;

        // Hors du sol de l'arène, une plateforme posée en dessous convient aussi.
        MapObjectInstance own = CreatorSession.InstanceOf(start);
        foreach (RaycastHit hit in Physics.RaycastAll(start.position + Vector3.up, Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (own == null || !hit.transform.IsChildOf(own.transform))
                return true;
        }

        return false;
    }

    // ---------- Raccourcis ----------

    /// <summary>La fiche des raccourcis (« ? » ou F1), avec les touches du clavier branché.</summary>
    public static void Shortcuts()
    {
        Modal sheet = Modal.Custom("RACCOURCIS", 1240f);
        RectTransform columns = NeonUI.Row(sheet.Content, 44f, TextAnchor.UpperLeft);

        RectTransform left = NeonUI.Column(columns, 4f).FillWidth();
        NeonUI.Heading(left, "Se déplacer", NeonStyle.Cyan);
        Line(left, "Clic droit", "Regarder autour");
        Line(left, "+ " + NameOf(Key.W) + " " + NameOf(Key.A) + " " + NameOf(Key.S) + " " + NameOf(Key.D), "Voler (Maj : plus vite)");
        Line(left, "+ " + NameOf(Key.Q) + " / " + NameOf(Key.E), "Descendre et monter");
        Line(left, "Molette", "Avancer, reculer");
        Line(left, "Clic molette", "Glisser la vue");
        Line(left, "Alt + clic gauche", "Tourner autour");
        Line(left, NameOf(Key.F), "Cadrer la sélection");
        Line(left, "5", "Vue de dessus");
        NeonUI.Heading(left, "Poser", NeonStyle.Cyan);
        Line(left, "Clic gauche", "Poser, encore et encore");
        Line(left, "Molette ou " + NameOf(Key.R), "Tourner de 15°");
        Line(left, "Page haut / bas", "Changer la hauteur");
        Line(left, "Échap", "Arrêter de poser");

        RectTransform right = NeonUI.Column(columns, 4f).FillWidth();
        NeonUI.Heading(right, "Modifier", NeonStyle.Cyan);
        Line(right, "Clic", "Choisir (Maj : en ajouter)");
        Line(right, "Glisser dans le vide", "Choisir en rectangle");
        Line(right, "1  2  3", "Déplacer, tourner, agrandir");
        Line(right, "Flèches", "Pousser d'un pas de grille");
        Line(right, "Ctrl maintenu", "Avec ou sans la grille");
        Line(right, "Ctrl + D", "Dupliquer");
        Line(right, "Ctrl + C, Ctrl + V", "Copier, coller");
        Line(right, "Ctrl + A", "Tout choisir");
        Line(right, "Suppr", "Supprimer");
        NeonUI.Heading(right, "La map", NeonStyle.Cyan);
        Line(right, "Ctrl + Z, Ctrl + Y", "Annuler, rétablir");
        Line(right, "Ctrl + S", "Enregistrer");
        Line(right, "F5", "Tester");

        sheet.AddButton("C'EST NOTÉ", null, ButtonStyle.Primary);
    }

    static void Line(Component column, string keys, string what)
    {
        RectTransform row = NeonUI.Row(column, 14f).Height(34f);
        NeonUI.Label(row, keys, 22f, NeonStyle.Gold).Width(230f);
        NeonUI.Label(row, what, 22f).FillWidth();
    }

    // Position physique de la touche -> ce qui est écrit dessus (W devient Z sur un clavier français).
    static string NameOf(Key key)
    {
        Keyboard keyboard = Keyboard.current;
        string name = keyboard != null ? keyboard[key].displayName : null;
        return string.IsNullOrEmpty(name) ? key.ToString() : name.ToUpperInvariant();
    }
}
