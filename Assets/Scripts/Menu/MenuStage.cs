using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Le concert derrière les menus : une vraie map, construite comme les autres avec le catalogue,
/// des fruits qui dansent et une caméra qui dérive. Le sujet est à droite : les boutons sont à gauche.
/// </summary>
public class MenuStage : MonoBehaviour
{
    static readonly Vector3 CameraPlace = new Vector3(-3.5f, 4.6f, -11f);
    static readonly Vector3 CameraTarget = new Vector3(-7.5f, 5.4f, 24f);
    const float FieldOfView = 55f;
    const float PodiumHeight = 1.4f;

    readonly List<MenuFruit> fruits = new List<MenuFruit>();
    new Camera camera;
    int beats;

    public static MenuStage Create(Camera camera)
    {
        MenuStage stage = new GameObject("Concert").AddComponent<MenuStage>();
        stage.camera = camera;
        stage.Build();
        return stage;
    }

    void OnDestroy()
    {
        if (MenuAudio.Instance != null)
            MenuAudio.Instance.Beat -= OnBeat;
    }

    void Start()
    {
        if (MenuAudio.Instance != null)
            MenuAudio.Instance.Beat += OnBeat;
    }

    // ---------- Le décor ----------

    void Build()
    {
        MapData map = new MapData { name = "Menu" };
        map.arena = new ArenaSettings { shape = ArenaShape.Hexagon, size = 90f, wallHeight = 0f };
        map.ambience = AmbiencePresets.Create("neon");
        List<MapObject> o = map.objects;

        // La scène : podium, mur d'amplis, portique, et la mascotte au milieu
        Add(o, ObjectCatalog.Platform, 0f, 0f, 25f, 0f, new Vector3(34f, PodiumHeight, 13f));
        Add(o, "mur_amplis", -10.5f, PodiumHeight, 28.5f, 6f, Vector3.one);
        Add(o, "mur_amplis", 10.5f, PodiumHeight, 28.5f, -6f, Vector3.one);
        Add(o, "crane", 0f, PodiumHeight, 28f, 0f, Vector3.one * 1.45f);
        Add(o, "portique", 0f, 0f, 21f, 0f, Vector3.one * 1.7f);
        Add(o, "guitare", -21f, 0f, 27f, 14f, Vector3.one, NeonStyle.Cyan);
        Add(o, "guitare", 21f, 0f, 27f, -14f, Vector3.one, NeonStyle.Cyan);

        // Le matériel
        Add(o, "cymbale", -5.6f, PodiumHeight, 24.5f, 0f, Vector3.one * 0.8f);
        Add(o, "cymbale", 5.6f, PodiumHeight, 24.5f, 0f, Vector3.one * 0.8f);
        Add(o, "lance_flammes", -14.5f, PodiumHeight, 20.5f, 0f, Vector3.one);
        Add(o, "lance_flammes", 14.5f, PodiumHeight, 20.5f, 0f, Vector3.one);
        Add(o, "projecteur", -18.5f, 0f, 17f, 20f, Vector3.one * 1.2f, NeonStyle.Violet);
        Add(o, "projecteur", 18.5f, 0f, 17f, -20f, Vector3.one * 1.2f, NeonStyle.Violet);
        Add(o, "eclair", 27f, 0f, 24f, -18f, Vector3.one * 1.2f, NeonStyle.Gold);
        Add(o, "flight_case", 23f, 0f, 12f, -30f, Vector3.one);
        Add(o, "tube_neon", 29f, 0f, 12f, 0f, Vector3.one, NeonStyle.Cyan);
        Add(o, "tube_neon", -29f, 0f, 12f, 0f, Vector3.one, NeonStyle.Cyan);

        MapBuilder.Build(map, transform);
        AddFruits();
    }

    static void Add(List<MapObject> objects, string type, float x, float y, float z, float yaw, Vector3 scale, Color? color = null)
    {
        objects.Add(new MapObject
        {
            type = type, position = new Vector3(x, y, z), rotation = new Vector3(0f, yaw, 0f), scale = scale, color = color
        });
    }

    void AddFruits()
    {
        // Le groupe sur scène, puis le premier rang.
        AddFruit("banane", -8.4f, PodiumHeight, 21.5f, 1f);
        AddFruit("piment", 0f, PodiumHeight, 20.6f, 1f);
        AddFruit("aubergine", 8.4f, PodiumHeight, 21.5f, 1f);
        AddFruit("citron", 12.5f, 0f, 10.5f, 0.9f);
        AddFruit("melon", 5.4f, 0f, 12.6f, 0.9f);
        AddFruit("carotte", 18f, 0f, 13f, 0.9f);
        AddFruit("avocat", -12.5f, 0f, 12.5f, 0.9f);
        AddFruit("cactus", -20f, 0f, 14f, 0.9f);
    }

    void AddFruit(string id, float x, float y, float z, float scale)
    {
        GameAssets assets = GameAssets.Instance;
        if (assets == null)
            return;

        // Ils regardent le spectateur, chacun à sa façon.
        Vector3 toCamera = CameraPlace - new Vector3(x, y, z);
        float yaw = Mathf.Atan2(toCamera.x, toCamera.z) * Mathf.Rad2Deg + Random.Range(-22f, 22f);
        MenuFruit fruit = MenuFruit.Create(assets.FindFruit(id), transform, new Vector3(x, y, z), yaw, scale);
        if (fruit != null)
            fruits.Add(fruit);
    }

    // ---------- Sur le beat ----------

    void OnBeat()
    {
        beats++;
        foreach (MenuFruit fruit in fruits)
            fruit.OnBeat();

        // Un arc électrique saute d'une guitare à l'autre, de temps en temps.
        if (beats % 8 != 0)
            return;

        Color color = beats % 16 == 0 ? NeonStyle.Cyan : NeonStyle.Pink;
        Vector3 left = new Vector3(-20f, 12.5f, 28f), right = new Vector3(20f, 12.5f, 28f);
        Vector3 middle = new Vector3(Random.Range(-4f, 4f), Random.Range(14f, 18f), 28f);
        Fx.Lightning(left, middle, color, 0.3f, 0.3f);
        Fx.Lightning(middle, right, color, 0.3f, 0.3f);
    }

    void LateUpdate()
    {
        if (camera == null)
            return;

        float t = Time.unscaledTime;
        Vector3 drift = new Vector3(Mathf.Sin(t * 0.11f) * 2.2f, Mathf.Sin(t * 0.17f + 1f) * 0.6f, Mathf.Sin(t * 0.07f + 2f) * 1.6f);
        Vector3 aim = CameraTarget + new Vector3(Mathf.Sin(t * 0.09f + 4f) * 1.2f, Mathf.Sin(t * 0.13f) * 0.4f, 0f);
        Vector3 position = CameraPlace + drift;
        camera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(aim - position));

        // La caméra respire avec la musique, à peine. Celui qui coupe les tremblements ne veut pas de ça non plus.
        float pulse = MenuAudio.Instance != null ? MenuAudio.Instance.Pulse : 0f;
        camera.fieldOfView = FieldOfView - 0.7f * pulse * Mathf.Clamp01(GameSettings.Current.cameraShake);
    }
}
