using UnityEngine;

/// <summary>Les petites phrases des menus et des écrans de fin. Pour en ajouter une : une ligne dans la bonne liste.</summary>
public static class MenuTexts
{
    /// <summary>Une astuce au hasard, avec les touches choisies par le joueur.</summary>
    public static string Tip(int number)
    {
        string dash = GameInput.NameOf(GameAction.Dash);
        string finisher = GameInput.NameOf(GameAction.Finisher);
        string hold = GameInput.NameOf(GameAction.Hold);
        string knife = GameInput.NameOf(GameAction.Knife);
        string wall = GameInput.NameOf(GameAction.WallDash);

        string[] tips =
        {
            "Cours. Un fruit qui te voit filer te respecte, et tes points grimpent jusqu'à ×3.",
            "Un tir hors rythme tue quand même. Le public, lui, ne paie que le rythme.",
            $"Dash Perfect ({dash}) : il se recharge aussitôt. Deux beats, deux dashs, zéro excuse.",
            $"Le finisher ({finisher}) ne part que sur le beat. La foudre aussi a son solfège.",
            $"Long son ? Garde {hold} enfoncé jusqu'au bout. On ne lâche pas une tronçonneuse en plein refrain.",
            $"Le couteau ({knife}) lancé en rythme explose. Oui, un couteau. Non, on n'expliquera pas.",
            $"Collé à un mur, {wall} te catapulte. Les murs sont tes amis, les melons non.",
            "Une mèche qui brûle ? Attends que ses copains se rapprochent, puis tire.",
            "Quand le cercle touche l'anneau blanc, c'est l'heure du smoothie.",
            "Saute en l'air pile sur un beat, n'importe lequel : tu repars plus haut.",
            "Casque sans fil ? Règle le décalage du son dans les options, ton combo te dira merci.",
            "Cinq fruits par jour, c'est l'échauffement."
        };

        return tips[(int)Mathf.Repeat(number, tips.Length)];
    }

    static readonly string[] WonLines =
    {
        "Le bar à jus est ouvert. C'est toi le patron.",
        "Rappel ! Le public en veut encore, et la pulpe aussi.",
        "Vitamines à volonté. Il y en a jusque dans les amplis.",
        "Même le melon applaudit. Enfin, ce qu'il en reste.",
        "Pressés, mixés, servis bien frais.",
        "Un concert sans pépin."
    };

    static readonly string[] ShortLines =
    {
        "Tu as tout découpé... mais un peu à côté du tempo.",
        "Joli jus. Manque la pulpe.",
        "Le batteur te cherche du regard depuis le premier refrain.",
        "Cours plus vite : la vitesse multiplie tes points.",
        "Le public tape dans ses mains. Suis le public."
    };

    static readonly string[] DiedLines =
    {
        "Tué par un dessert. On n'en parlera à personne.",
        "Cinq fruits par jour, c'est la dose. Tu as dépassé.",
        "Mixé, filtré, servi sans glaçon.",
        "La salade de fruits a gagné par K.-O.",
        "Tu finis en confiture. Du genre artisanale.",
        "Le melon demande si tu veux une revanche."
    };

    public static string EndLine(GameResult result)
    {
        string[] lines = result.won ? WonLines : result.died ? DiedLines : ShortLines;
        return lines[Random.Range(0, lines.Length)];
    }
}
