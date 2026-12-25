using UnityEngine;

/// <summary>
/// Le menu principal, seul script posé dans MenuScene : tout le reste est créé par code.
/// Le décor est dans <see cref="MenuStage"/>, le son dans <see cref="MenuAudio"/>, et chaque page a son script.
/// </summary>
public class MainMenu : MonoBehaviour
{
    [Tooltip("Tempo de la musique du menu (GameAssets > Menu Music) : le décor danse dessus.")]
    [SerializeField] private float menuMusicBpm = 100f;

    void Start()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        GameFolders.EnsureExist();

        GameAssets assets = GameAssets.Instance;
        MenuAudio.Create(assets != null ? assets.menuMusic : null, menuMusicBpm);
        MenuStage.Create(FindCamera());

        UiScreen.Open<HomeScreen>();
        OpenPage(GameSession.MenuPage);

        if (GameFolders.IsFallback && !warned)
        {
            warned = true;
            Modal.Message("Windows bloque le dossier Documents", "Tes maps et tes musiques sont donc rangées ici :\n" + NeonUI.Plain(GameFolders.Root)
                + "\n\nPour utiliser Documents, autorise le jeu dans Sécurité Windows > Protection contre les ransomwares.");
        }
    }

    static bool warned;

    static void OpenPage(string page)
    {
        switch (page)
        {
            case "jouer": UiScreen.Open<PlayScreen>(); break;
            case "creation": UiScreen.Open<CreationScreen>(); break;
            case "options": UiScreen.Open<OptionsPanel>(); break;
        }
    }

    static Camera FindCamera()
    {
        Camera camera = Camera.main;
        if (camera == null)
            camera = FindAnyObjectByType<Camera>();
        if (camera == null)
            camera = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
        if (FindAnyObjectByType<AudioListener>() == null)
            camera.gameObject.AddComponent<AudioListener>();
        return camera;
    }
}
