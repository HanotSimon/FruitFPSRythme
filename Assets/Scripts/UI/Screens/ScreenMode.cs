using UnityEngine;

/// <summary>Applique l'option « plein écran », au lancement et à chaque changement.</summary>
public static class ScreenMode
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin()
    {
        if (Application.isEditor)
            return;

        // Sans limite, la carte graphique tournerait à fond même dans un menu immobile.
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 240;

        GameSettings.Changed += Apply;
        Apply();
    }

    static void Apply()
    {
        bool wanted = GameSettings.Current.fullscreen;
        if (Screen.fullScreen == wanted)
            return;

        Resolution screen = Screen.currentResolution;
        if (wanted)
            Screen.SetResolution(screen.width, screen.height, FullScreenMode.FullScreenWindow);
        else
            Screen.SetResolution(screen.width * 3 / 4, screen.height * 3 / 4, FullScreenMode.Windowed);
    }

    /// <summary>Alt + Entrée change le mode sans prévenir : l'option reprend ce qui est vraiment à l'écran.</summary>
    public static void Sync()
    {
        if (!Application.isEditor)
            GameSettings.Current.fullscreen = Screen.fullScreen;
    }
}
