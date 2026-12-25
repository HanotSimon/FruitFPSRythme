using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>Onglet FRUITS : lesquels, combien, à quel rythme.</summary>
public class FruitsPage : CreatorPage
{
    readonly Dictionary<string, NeonButton> chips = new Dictionary<string, NeonButton>();

    static FruitEntry[] AllFruits => GameAssets.Instance != null ? GameAssets.Instance.fruits : new FruitEntry[0];

    protected override void Build()
    {
        Section(Content, "Les fruits de la map");
        Note(Content, "Clique pour inviter un fruit ou le renvoyer.");
        RectTransform grid = NeonUI.Grid(Content, 98f, 104f, 8f);
        foreach (FruitEntry fruit in AllFruits)
        {
            FruitEntry chosen = fruit;
            NeonButton chip = Chip(grid, string.IsNullOrEmpty(fruit.displayName) ? fruit.id : fruit.displayName, () => Switch(chosen))
                .Accent(Color.Lerp(fruit.color, Color.white, 0.15f));
            NeonUI.Picture(chip.Body, Thumbnails.Of(fruit)).Place(TextAnchor.UpperCenter, 0f, 6f, 68f, 68f);
            chips[fruit.id] = chip;
        }

        TextMeshProUGUI crowd = Note(Content, "");
        Follow(() =>
        {
            foreach (KeyValuePair<string, NeonButton> chip in chips)
                chip.Value.Lit = IsInvited(chip.Key);
            crowd.text = Map.fruits.types.Count == 0 ? "Tous les fruits sont de la fête." : "";
            crowd.Show(crowd.text.Length > 0);
        });

        Section(Content, "La foule");
        Slider(Content, "En même temps", "Fruits en même temps", 1f, 30f, 1f, "", () => Map.fruits.maxAlive, v => Map.fruits.maxAlive = Mathf.RoundToInt(v));
        Slider(Content, "Un nouveau fruit toutes les", "Fréquence des fruits", 0f, 10f, 0.1f, "s", () => Map.fruits.spawnInterval, v => Map.fruits.spawnInterval = v)
            .ShowAs(v => v <= 0f ? "auto" : NeonUI.Number(v, 1) + "\u00A0s")
            .Tip("À 0, chaque point d'apparition garde son propre rythme.");
        Slider(Content, "Total dans la map", "Nombre total de fruits", 0f, 500f, 5f, "", () => Map.fruits.total, v => Map.fruits.total = Mathf.RoundToInt(v))
            .ShowAs(v => v <= 0f ? "∞" : NeonUI.Number(Mathf.RoundToInt(v)))
            .Tip("À 0, il en arrive jusqu'à la fin de la musique.");
        Slider(Content, "Fruits explosifs", "Fruits explosifs", 0f, 1f, 0.01f, "", () => Map.fruits.explosiveShare, v => Map.fruits.explosiveShare = v)
            .Percent().Accent(NeonStyle.Orange)
            .Tip("Ils font sauter leurs voisins : de belles réactions en chaîne, et du danger si tu es trop près.");

        TextMeshProUGUI spawns = Note(Content, "");
        Follow(() =>
        {
            int count = CreatorSession.CountOf(ObjectCatalog.FruitSpawn);
            bool original = Map.arena.shape == ArenaShape.Project;
            spawns.text = count == 0
                ? original ? "Les fruits arrivent aux endroits prévus par l'arène d'origine."
                    : "Aucun point d'apparition : les fruits arriveront autour du départ."
                : count == 1 ? "1 point d'apparition dans la map." : count + " points d'apparition dans la map.";
            spawns.color = count == 0 && !original ? NeonStyle.Gold : NeonStyle.TextDim;
        });
    }

    static bool IsInvited(string id)
    {
        return Map.fruits.types.Count == 0 || Map.fruits.types.Contains(id);
    }

    void Switch(FruitEntry fruit)
    {
        List<string> invited = new List<string>();
        foreach (FruitEntry other in AllFruits)
        {
            if (IsInvited(other.id) != (other == fruit))
                invited.Add(other.id);
        }

        if (invited.Count == 0)
        {
            Toast.Info("Garde au moins un fruit : il faut bien quelqu'un à découper.");
            return;
        }

        // Liste vide = tous, y compris ceux qu'on ajoutera au jeu plus tard.
        if (invited.Count == AllFruits.Length)
            invited.Clear();
        CreatorSession.Change("Choix des fruits", () => Map.fruits.types = invited);
    }
}
