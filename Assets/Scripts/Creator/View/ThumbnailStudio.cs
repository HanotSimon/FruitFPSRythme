using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Le studio photo des vignettes : loin sous la scène, avec sa caméra et ses lumières.
/// Une photo à la fois, étalées sur plusieurs images pour ne jamais bloquer le jeu.
///
/// Chaque objet est pris deux fois, sur fond noir puis sur fond blanc : la différence donne sa transparence,
/// lueurs comprises, quels que soient les shaders et les réglages du rendu.
/// </summary>
public class ThumbnailStudio : MonoBehaviour
{
    const int StudioLayer = 31;     // un layer sans nom, que rien d'autre n'utilise
    const int Shot = Thumbnails.Size * 2;
    static readonly Vector3 Place = new Vector3(0f, -4000f, 0f);

    class Order
    {
        public Texture2D image;
        public Action<Transform> pose;
    }

    static ThumbnailStudio instance;
    static float[] toLight;

    readonly Queue<Order> orders = new Queue<Order>();
    readonly List<Light> suns = new List<Light>();
    Camera view;
    GameObject lights;
    RenderTexture target;
    Texture2D reader;
    bool working, warm;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        instance = null;
    }

    public static void Request(Texture2D image, Action<Transform> pose)
    {
        if (instance == null)
        {
            instance = new GameObject("Studio des vignettes").AddComponent<ThumbnailStudio>();
            DontDestroyOnLoad(instance.gameObject);
            instance.Setup();
        }

        instance.orders.Enqueue(new Order { image = image, pose = pose });
        if (!instance.working)
            instance.StartCoroutine(instance.Work());
    }

    void Setup()
    {
        transform.position = Place;

        view = new GameObject("Caméra").AddComponent<Camera>();
        view.transform.SetParent(transform, false);
        view.enabled = false;           // elle ne filme que sur demande
        view.cullingMask = 1 << StudioLayer;
        view.clearFlags = CameraClearFlags.SolidColor;
        view.fieldOfView = 24f;
        view.allowHDR = false;
        UniversalAdditionalCameraData data = view.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = false;
        data.renderShadows = false;

        lights = new GameObject("Lumières");
        lights.transform.SetParent(transform, false);
        AddLight(new Vector3(42f, 28f, 0f), new Color(1f, 0.97f, 0.92f), 1.7f);
        AddLight(new Vector3(18f, -120f, 0f), new Color(0.75f, 0.6f, 1f), 0.9f);
        AddLight(new Vector3(-25f, 170f, 0f), new Color(0.45f, 0.85f, 1f), 0.7f);
        lights.SetActive(false);
    }

    void AddLight(Vector3 euler, Color color, float intensity)
    {
        Light light = new GameObject("Lumière").AddComponent<Light>();
        light.transform.SetParent(lights.transform, false);
        light.transform.localRotation = Quaternion.Euler(euler);
        light.type = LightType.Directional;
        light.color = color;
        light.intensity = intensity;
        light.shadows = LightShadows.None;
    }

    void OnDestroy()
    {
        if (target != null)
            target.Release();
        Destroy(target);
        Destroy(reader);
    }

    // ---------- Poser les modèles ----------

    /// <summary>Installe un objet du catalogue devant l'appareil.</summary>
    public static void Pose(CatalogEntry entry, Transform holder)
    {
        GameObject copy = MapBuilder.CreatePreview(entry, holder);
        if (copy == null)
            return;

        MapBuilder.Place(copy.transform, entry, Vector3.zero, entry.defaultRotation, entry.defaultScale);
        // L'avant des modèles regarde vers l'appareil, sauf ce qui avance (joueur) ou pousse (panneau) dans l'autre sens.
        if (entry.id == ObjectCatalog.PlayerStart || Mathf.Abs(entry.defaultRotation.x) > 45f)
            holder.localRotation = Quaternion.Euler(0f, 180f, 0f);
    }

    /// <summary>Installe un fruit, dans une pose de son animation.</summary>
    public static void Pose(FruitEntry fruit, Transform holder)
    {
        GameObject off = new GameObject("Préparation");
        off.SetActive(false);
        GameObject copy = Instantiate(fruit.prefab, off.transform, false);

        // On ne garde que l'apparence.
        foreach (MonoBehaviour script in copy.GetComponentsInChildren<MonoBehaviour>(true))
            DestroyImmediate(script);
        foreach (Joint joint in copy.GetComponentsInChildren<Joint>(true))
            DestroyImmediate(joint);
        foreach (Rigidbody body in copy.GetComponentsInChildren<Rigidbody>(true))
            DestroyImmediate(body);
        foreach (Collider c in copy.GetComponentsInChildren<Collider>(true))
            DestroyImmediate(c);

        copy.transform.SetParent(holder, false);
        copy.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        Destroy(off);
        holder.localRotation = Quaternion.Euler(0f, 180f, 0f);

        foreach (Animator animator in copy.GetComponentsInChildren<Animator>(true))
        {
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            if (animator.runtimeAnimatorController != null)
                animator.Update(0.3f);
        }
    }

    // ---------- Photos ----------

    IEnumerator Work()
    {
        working = true;
        while (orders.Count > 0)
        {
            Order order = orders.Dequeue();
            if (order.image == null)
                continue;

            Transform holder = new GameObject("Modèle").transform;
            holder.SetParent(transform, false);
            try
            {
                order.pose(holder);
                foreach (Transform t in holder.GetComponentsInChildren<Transform>(true))
                    t.gameObject.layer = StudioLayer;
            }
            catch (Exception e)
            {
                // Une vignette ratée ne doit pas priver les autres de photo.
                Debug.LogWarning("Vignette impossible : " + order.image.name + " (" + e.Message + ")");
            }

            yield return null;      // les animations prennent leur pose

            if (order.image != null && holder.childCount > 0)
            {
                TakePicture(holder, order.image);
                if (!warm)
                {
                    // La toute première photo réveille les shaders et sort noire : on la refait un peu après.
                    warm = true;
                    for (int i = 0; i < 12; i++)
                        yield return null;
                    if (order.image != null)
                        TakePicture(holder, order.image);
                }
            }

            Destroy(holder.gameObject);
            yield return null;
        }

        working = false;
    }

    void TakePicture(Transform holder, Texture2D image)
    {
        if (target == null)
        {
            target = new RenderTexture(Shot, Shot, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "Vignette" };
            reader = new Texture2D(Shot, Shot, TextureFormat.RGBA32, false);
        }

        if (!FrameModel(holder))
            return;

        // L'éclairage de la map en cours s'efface le temps de la photo.
        bool fog = RenderSettings.fog;
        suns.Clear();
        foreach (Light light in FindObjectsByType<Light>())
        {
            if (light.type == LightType.Directional && light.enabled && light.transform.parent != lights.transform)
            {
                suns.Add(light);
                light.enabled = false;
            }
        }

        RenderSettings.fog = false;
        lights.SetActive(true);
        view.targetTexture = target;

        Color32[] onBlack = Shoot(Color.black);
        Color32[] onWhite = Shoot(Color.white);

        view.targetTexture = null;
        lights.SetActive(false);
        RenderSettings.fog = fog;
        foreach (Light sun in suns)
            sun.enabled = true;

        image.SetPixels32(Combine(onBlack, onWhite));
        image.Apply(true);
    }

    Color32[] Shoot(Color background)
    {
        view.backgroundColor = background;
        view.Render();

        RenderTexture before = RenderTexture.active;
        RenderTexture.active = target;
        reader.ReadPixels(new Rect(0f, 0f, Shot, Shot), 0, 0, false);
        RenderTexture.active = before;
        return reader.GetPixels32();
    }

    // Place l'appareil pour que l'objet remplisse l'image.
    bool FrameModel(Transform holder)
    {
        Bounds box = new Bounds();
        bool found = false;
        for (int pass = 0; pass < 2 && !found; pass++)
        {
            foreach (Renderer r in holder.GetComponentsInChildren<Renderer>())
            {
                bool glow = r.sharedMaterial != null && r.sharedMaterial.renderQueue >= 3000;
                if (!r.enabled || (glow && pass == 0))
                    continue;
                if (found)
                    box.Encapsulate(r.bounds);
                else
                    box = r.bounds;
                found = true;
            }
        }

        if (!found)
            return false;

        // Un fruit est pris en portrait : ses longues jambes le rendraient tout petit.
        if (holder.GetComponentInChildren<Animator>() != null)
        {
            Vector3 low = box.min;
            low.y += box.size.y * 0.3f;
            box.SetMinMax(low, box.max);
        }

        Quaternion look = Quaternion.Euler(20f, 32f, 0f);
        Quaternion toView = Quaternion.Inverse(look);
        float slope = Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad) * 0.9f;

        // Deux passages : le premier centre l'objet dans l'image, le second serre le cadre.
        Vector3 aim = box.center;
        float distance = 1f;
        for (int pass = 0; pass < 2; pass++)
        {
            distance = 0.1f;
            for (int i = 0; i < 8; i++)
            {
                Vector3 p = toView * (Corner(box, i) - aim);
                distance = Mathf.Max(distance, Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)) / slope - p.z);
            }

            if (pass > 0)
                break;

            Vector2 min = Vector2.one * float.MaxValue, max = -min;
            for (int i = 0; i < 8; i++)
            {
                Vector3 p = toView * (Corner(box, i) - aim);
                Vector2 seen = new Vector2(p.x, p.y) / (p.z + distance);
                min = Vector2.Min(min, seen);
                max = Vector2.Max(max, seen);
            }

            aim += look * ((min + max) * 0.5f * distance);
        }

        float radius = box.extents.magnitude + Vector3.Distance(aim, box.center);
        view.transform.SetPositionAndRotation(aim - look * Vector3.forward * distance, look);
        view.nearClipPlane = Mathf.Max(0.03f, distance - radius * 1.3f);
        view.farClipPlane = distance + radius * 1.5f + 1f;
        return true;
    }

    static Vector3 Corner(Bounds box, int i)
    {
        return box.center + Vector3.Scale(box.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) * 0.5f - 1));
    }

    // ---------- Transparence ----------

    // Sur fond noir on voit C, sur fond blanc C + (1 - opacité). On moyenne aussi 2 × 2 pixels, pour des bords doux.
    static Color32[] Combine(Color32[] black, Color32[] white)
    {
        if (toLight == null)
        {
            toLight = new float[256];
            for (int i = 0; i < 256; i++)
                toLight[i] = Mathf.GammaToLinearSpace(i / 255f);
        }

        const int size = Thumbnails.Size;
        Color32[] result = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float r = 0f, g = 0f, b = 0f, clear = 0f;
                for (int k = 0; k < 4; k++)
                {
                    int i = (y * 2 + (k >> 1)) * Shot + x * 2 + (k & 1);
                    float br = toLight[black[i].r], bg = toLight[black[i].g], bb = toLight[black[i].b];
                    r += br;
                    g += bg;
                    b += bb;
                    // La couleur la moins saturée donne la mesure la plus juste.
                    clear += Mathf.Max(toLight[white[i].r] - br, Mathf.Max(toLight[white[i].g] - bg, toLight[white[i].b] - bb));
                }

                float alpha = Mathf.Clamp01(1f - clear * 0.25f);
                if (alpha < 0.004f)
                    continue;

                float share = 0.25f / alpha;
                result[y * size + x] = new Color(
                    Mathf.LinearToGammaSpace(Mathf.Min(1f, r * share)),
                    Mathf.LinearToGammaSpace(Mathf.Min(1f, g * share)),
                    Mathf.LinearToGammaSpace(Mathf.Min(1f, b * share)), alpha);
            }
        }

        return result;
    }
}
