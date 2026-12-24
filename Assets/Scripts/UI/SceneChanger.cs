using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Change de scène derrière deux volets noirs taillés en diagonale. La scène quittée reste figée et muette,
/// la suivante démarre avec un temps normal, le son rétabli et les commandes libres.
/// </summary>
public static class SceneChanger
{
    static SceneCurtain curtain;

    /// <summary>Une transition est en cours : les nouvelles demandes sont ignorées.</summary>
    public static bool Busy => curtain != null && curtain.Running;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        curtain = null;
    }

    public static void Go(string sceneName)
    {
        if (Busy)
            return;

        if (curtain == null)
            curtain = SceneCurtain.Create();
        curtain.Run(sceneName);
    }
}

/// <summary>Le rideau de <see cref="SceneChanger"/>. Créé tout seul, il survit aux changements de scène.</summary>
public class SceneCurtain : MonoBehaviour
{
    const float CloseTime = 0.24f;
    const float HoldTime = 0.1f;        // le temps de voir l'éclair, même si la scène est déjà prête
    const float OpenTime = 0.28f;

    public bool Running { get; private set; }

    CurtainGraphic graphic;
    Canvas canvas;
    bool stateRestored;

    public static SceneCurtain Create()
    {
        RectTransform root = NeonUI.CreateCanvas("Transition", NeonUI.TransitionOrder);
        DontDestroyOnLoad(root.gameObject);

        SceneCurtain curtain = root.gameObject.AddComponent<SceneCurtain>();
        curtain.canvas = root.GetComponent<Canvas>();
        UiHitArea.Add(NeonUI.NewRect("Bloque la souris", root).gameObject);
        curtain.graphic = NeonGraphic.Create<CurtainGraphic>("Volets", root).Stretch();
        curtain.canvas.enabled = false;
        return curtain;
    }

    public void Run(string sceneName)
    {
        Running = true;
        canvas.enabled = true;
        StartCoroutine(Change(sceneName));
    }

    IEnumerator Change(string sceneName)
    {
        bool wasBlocked = GameInput.Blocked;
        GameInput.Blocked = true;
        Sfx.Play(SoundId.UiOpen);

        // Seulement les sons de la scène quittée : ceux de l'interface vivent ailleurs et continuent.
        List<AudioSource> sources = SceneSounds(out List<float> volumes);
        for (float t = 0f; t < 1f; t += Step(CloseTime))
        {
            graphic.Show(t * t, 0f);
            for (int i = 0; i < sources.Count; i++)
            {
                if (sources[i] != null)
                    sources[i].volume = volumes[i] * (1f - t);
            }
            yield return null;
        }

        graphic.Show(1f, 1f);
        foreach (AudioSource source in sources)
        {
            if (source != null)
                source.volume = 0f;
        }

        AsyncOperation loading = SceneManager.LoadSceneAsync(sceneName);
        if (loading == null)
        {
            // Scène absente du build : on revient où l'on était au lieu de rester dans le noir.
            for (int i = 0; i < sources.Count; i++)
            {
                if (sources[i] != null)
                    sources[i].volume = volumes[i];
            }
            GameInput.Blocked = wasBlocked;
            Toast.Error("Impossible d'ouvrir « " + sceneName + " » : la scène manque dans le jeu.");
        }
        else
        {
            loading.allowSceneActivation = false;
            float flash = 1f;
            for (float waited = 0f; waited < HoldTime || loading.progress < 0.9f; waited += Time.unscaledDeltaTime)
            {
                flash = Mathf.MoveTowards(flash, 0.35f, Time.unscaledDeltaTime * 4f);
                graphic.Show(1f, flash);
                yield return null;
            }

            // Rétablir juste entre la fin de l'ancienne scène et le début de la nouvelle : ni un bout d'ancienne
            // partie qui repart, ni un réglage de la nouvelle scène écrasé.
            stateRestored = false;
            SceneManager.sceneUnloaded += OnOldSceneGone;
            SceneManager.sceneLoaded += OnNewSceneReady;
            loading.allowSceneActivation = true;
            while (!loading.isDone)
                yield return null;
            SceneManager.sceneUnloaded -= OnOldSceneGone;
            SceneManager.sceneLoaded -= OnNewSceneReady;

            // La première image de la nouvelle scène est longue : on la laisse passer derrière les volets.
            yield return null;
            yield return null;
        }

        for (float t = 0f; t < 1f; t += Step(OpenTime))
        {
            graphic.Show((1f - t) * (1f - t), 1f - t);
            yield return null;
        }

        graphic.Show(0f, 0f);
        canvas.enabled = false;
        Running = false;
    }

    static float Step(float duration)
    {
        return Mathf.Min(Time.unscaledDeltaTime, 0.04f) / duration;
    }

    void OnOldSceneGone(Scene scene)
    {
        Restore();
    }

    void OnNewSceneReady(Scene scene, LoadSceneMode mode)
    {
        Restore();
    }

    void Restore()
    {
        if (stateRestored)
            return;

        stateRestored = true;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        GameInput.Blocked = false;
    }

    static List<AudioSource> SceneSounds(out List<float> volumes)
    {
        List<AudioSource> sources = new List<AudioSource>();
        volumes = new List<float>();
        Scene scene = SceneManager.GetActiveScene();
        foreach (AudioSource source in FindObjectsByType<AudioSource>())
        {
            if (source.gameObject.scene != scene)
                continue;
            sources.Add(source);
            volumes.Add(source.volume);
        }

        return sources;
    }

    /// <summary>Deux volets qui se ferment sur une couture penchée, où claque un éclair.</summary>
    class CurtainGraphic : NeonGraphic
    {
        float closed, flash, seedTimer;
        int seed = 3;

        public void Show(float closedAmount, float flashAmount)
        {
            closed = closedAmount;
            flash = flashAmount;
            seedTimer += Time.unscaledDeltaTime;
            if (seedTimer > 0.045f)
            {
                seedTimer = 0f;
                seed += 11;
            }
            Redraw();
        }

        protected override void Draw(NeonPen pen)
        {
            if (closed <= 0.001f)
                return;

            Rect r = rectTransform.rect;
            float lean = r.height * 0.32f;
            float reach = r.width * 0.5f + lean * 0.5f + 60f;
            float gap = reach * (1f - closed);
            float margin = 40f;
            float middle = r.center.x - lean * 0.5f;

            // Ouverts, les volets sont hors de l'écran ; fermés, ils se touchent.
            float left = middle - gap, right = middle + gap;
            Panel(pen, r, left - reach * 1.6f, left, lean, margin);
            Panel(pen, r, right, right + reach * 1.6f, lean, margin);
            Edge(pen, r, left, lean, margin, NeonStyle.Pink, -1f);
            Edge(pen, r, right, lean, margin, NeonStyle.Cyan, 1f);

            if (flash > 0f)
            {
                Vector2 bottom = new Vector2(middle, r.yMin - margin), top = new Vector2(middle + lean, r.yMax + margin);
                pen.Alpha = Mathf.Clamp01(flash * 1.3f);
                NeonBolt.DrawBolt(pen, top, bottom, 46f, seed, 7f, NeonStyle.Cyan, flash);
                NeonBolt.DrawBolt(pen, top, bottom, 70f, seed + 5, 3f, NeonStyle.Pink, flash);
                pen.Alpha = 1f;
            }
        }

        static void Panel(NeonPen pen, Rect r, float x0, float x1, float lean, float margin)
        {
            pen.Glow(0f, 0f);
            float slope = lean / r.height * margin;
            pen.Slant(x0 - slope, r.yMin - margin, x1 - x0, r.height + margin * 2f, lean + slope * 2f);
            pen.Fill(new Color(0.012f, 0.006f, 0.022f), NeonStyle.Background);
        }

        static void Edge(NeonPen pen, Rect r, float x, float lean, float margin, Color neon, float side)
        {
            float slope = lean / r.height * margin;
            Vector2 bottom = new Vector2(x - slope, r.yMin - margin), top = new Vector2(x + lean + slope, r.yMax + margin);
            pen.Glow(34f, 0.55f);
            pen.Line(bottom, top, 4f, neon);
            // Une bande plus sombre, en retrait : le volet a une épaisseur.
            Vector2 back = new Vector2(side * 26f, 0f);
            pen.Glow(0f, 0f);
            pen.Line(bottom + back, top + back, 8f, NeonStyle.Fade(neon, 0.28f));
        }
    }
}
