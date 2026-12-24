using UnityEngine;

/// <summary>Couleurs des matériaux du décor de scène.</summary>
public static class PropPalette
{
    public struct Look
    {
        public string material;     // nom du fichier
        public Color32 surface;
        public Color32 neon;
        public float intensity;
        public float smoothness;
        public float equalizer;
    }

    static readonly Color32 Dark = new Color32(26, 21, 38, 255);

    public static Look Of(Finish finish)
    {
        switch (finish)
        {
            case Finish.Pink: return Make("Neon rose", Dark, new Color32(255, 45, 130, 255));
            case Finish.Cyan: return Make("Neon cyan", Dark, new Color32(45, 205, 255, 255));
            case Finish.Gold: return Make("Neon or", Dark, new Color32(255, 190, 50, 255), 1.9f);
            case Finish.Orange: return Make("Neon orange", Dark, new Color32(255, 105, 25, 255), 2.4f);
            case Finish.Green: return Make("Neon vert", Dark, new Color32(130, 255, 60, 255), 1.7f);
            case Finish.Violet: return Make("Neon violet", Dark, new Color32(138, 77, 255, 255), 2.8f);
            case Finish.Bone: return Make("Os", new Color32(176, 164, 150, 255), new Color32(255, 70, 40, 255), 2.6f, 0.3f);
            case Finish.Marble: return Make("Peau claire", new Color32(186, 182, 196, 255), new Color32(255, 45, 130, 255), 2f, 0.35f);
            case Finish.Screen: return Make("Ecran", Dark, new Color32(45, 205, 255, 255), 3.4f, 0.45f, 1f);
            default: return Make("", new Color32(24, 18, 40, 255), new Color32(255, 45, 130, 255));
        }
    }

    static Look Make(string material, Color32 surface, Color32 neon, float intensity = 2.2f, float smoothness = 0.45f, float equalizer = 0.35f)
    {
        return new Look { material = material, surface = surface, neon = neon, intensity = intensity, smoothness = smoothness, equalizer = equalizer };
    }
}
