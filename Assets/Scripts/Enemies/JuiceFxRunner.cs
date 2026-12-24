using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Fait vivre les effets créés par <see cref="JuiceFx"/> : gouttes balistiques, morceaux de fruit,
/// flashs et taches (avec recyclage des objets). Créé automatiquement à la demande.
/// </summary>
public class JuiceFxRunner : MonoBehaviour
{
    const int MaxSplats = 120;
    const float AirDrag = 0.35f;
    // Au-delà, les nouvelles explosions de fruit sont moins fournies : beaucoup de morts d'un coup ne ralentissent pas le jeu.
    const int BusyCount = 300;

    enum Kind { Blob, Chunk, Puff, Splat }

    class Fx
    {
        public Transform t;
        public MeshRenderer r;
        public JuiceFx.Shape shape;
        public Kind kind;
        public Vector3 vel;
        public Vector3 spin;
        public float age;
        public float life;
        public float size;
        public bool landed;
        public Color color;
        public Vector3 startScale;
        public Vector3 endScale;
    }

    readonly Stack<Fx> freeSpheres = new Stack<Fx>();
    readonly Stack<Fx> freeCubes = new Stack<Fx>();
    readonly List<Fx> active = new List<Fx>();
    readonly List<Fx> splats = new List<Fx>();
    int splatLayer;

    // ---------- Création ----------

    public void Burst(Vector3 center, Vector3 direction, Color juice, Color flesh, float size)
    {
        Vector3 bias = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector3.up;

        // Flash de l'éclatement
        Puff(center, Color.Lerp(juice, Color.white, 0.55f), 0.3f * size, 1.9f * size, 0.14f, false);

        // Gouttes de jus : elles retombent et laissent des taches là où elles atterrissent
        int blobCount = Budget(Mathf.Clamp(Mathf.RoundToInt(24f * size), 10, 42));
        for (int i = 0; i < blobCount; i++)
        {
            Fx fx = Get(JuiceFx.Shape.Sphere);
            fx.kind = Kind.Blob;
            fx.size = Random.Range(0.08f, 0.22f) * size;
            fx.life = 2.5f;
            fx.color = JuiceFx.Vary(juice);

            Vector3 dir = Random.onUnitSphere;
            dir.y = Mathf.Abs(dir.y) * 0.9f + 0.2f;
            dir = (dir + bias * 0.5f).normalized;
            fx.vel = dir * Random.Range(3.5f, 10f) * Mathf.Sqrt(size);

            Place(fx, center + Random.insideUnitSphere * 0.2f * size, Quaternion.identity, Vector3.one * fx.size);
        }

        // Morceaux de chair
        int chunkCount = Budget(Mathf.Clamp(Mathf.RoundToInt(6f * size), 4, 10));
        for (int i = 0; i < chunkCount; i++)
        {
            Fx fx = Get(JuiceFx.Shape.Cube);
            fx.kind = Kind.Chunk;
            fx.size = Random.Range(0.12f, 0.26f) * size;
            fx.life = 3.2f;
            fx.color = JuiceFx.Vary(flesh, 0.12f);

            Vector3 dir = Random.onUnitSphere;
            dir.y = Mathf.Abs(dir.y) + 0.35f;
            dir = (dir + bias * 0.35f).normalized;
            fx.vel = dir * Random.Range(2.5f, 7f) * Mathf.Sqrt(size);
            fx.spin = Random.onUnitSphere * Random.Range(250f, 700f);

            Place(fx, center, Random.rotation, Vector3.one * fx.size);
        }

        // Grosse flaque sous l'ennemi
        JuiceFx.GroundSplat(center + Vector3.up * 0.3f, JuiceFx.Vary(juice, 0.1f), 1.7f * size);
    }

    public void Spray(Vector3 origin, Vector3 direction, Color color, int count, float speed, float spread)
    {
        Vector3 axis = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector3.up;
        count = Budget(count);

        for (int i = 0; i < count; i++)
        {
            Fx fx = Get(JuiceFx.Shape.Sphere);
            fx.kind = Kind.Blob;
            fx.size = Random.Range(0.14f, 0.36f);
            fx.life = 2.5f;
            fx.color = JuiceFx.Vary(color);
            // Les gouttes du bout partent plus vite : la gerbe s'étire au lieu de rester en paquet.
            fx.vel = (axis + Random.insideUnitSphere * spread).normalized * (speed * Mathf.Lerp(0.45f, 1.1f, (i + 1f) / count));

            Place(fx, origin + Random.insideUnitSphere * 0.3f, Quaternion.identity, Vector3.one * fx.size);
        }
    }

    // Moins de gouttes quand l'écran en est déjà plein.
    int Budget(int wanted)
    {
        float free = 1f - (float)active.Count / BusyCount;
        return Mathf.Max(3, Mathf.RoundToInt(wanted * Mathf.Clamp(free * 1.5f, 0.15f, 1f)));
    }

    public void Splat(Vector3 point, Vector3 normal, Color color, float size)
    {
        if (normal.sqrMagnitude < 0.001f)
            normal = Vector3.up;
        normal.Normalize();

        int lobes = size > 0.9f ? 4 : (size > 0.45f ? 2 : 1);
        Quaternion basis = Quaternion.FromToRotation(Vector3.up, normal);

        for (int i = 0; i < lobes; i++)
        {
            float s = i == 0 ? size : size * Random.Range(0.25f, 0.55f);
            Vector2 off = i == 0 ? Vector2.zero : Random.insideUnitCircle.normalized * size * Random.Range(0.3f, 0.55f);

            // Petit décalage croissant pour éviter le z-fighting entre taches superposées
            splatLayer = (splatLayer + 1) % 12;
            Vector3 pos = point + basis * new Vector3(off.x, 0f, off.y) + normal * (0.018f + splatLayer * 0.0012f);

            while (splats.Count >= MaxSplats)
            {
                Release(splats[0]);
                splats.RemoveAt(0);
            }

            Fx fx = Get(JuiceFx.Shape.Sphere);
            fx.kind = Kind.Splat;
            fx.life = Random.Range(12f, 16f);
            fx.color = JuiceFx.Vary(color, 0.12f);
            fx.startScale = new Vector3(s * Random.Range(0.85f, 1.25f), 0.03f, s * Random.Range(0.85f, 1.25f));

            Place(fx, pos, basis * Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), fx.startScale, false);
            splats.Add(fx);
        }
    }

    public void Puff(Vector3 position, Color color, float startSize, float endSize, float duration, bool flat)
    {
        Fx fx = Get(JuiceFx.Shape.Sphere);
        fx.kind = Kind.Puff;
        fx.life = Mathf.Max(0.02f, duration);
        fx.color = color;
        fx.startScale = flat ? new Vector3(startSize, 0.05f, startSize) : Vector3.one * startSize;
        fx.endScale = flat ? new Vector3(endSize, 0.02f, endSize) : Vector3.one * endSize;

        Place(fx, position, Quaternion.identity, fx.startScale);
    }

    // ---------- Simulation ----------

    void Update()
    {
        float dt = Time.deltaTime;
        float gravity = Physics.gravity.y;

        for (int i = active.Count - 1; i >= 0; i--)
        {
            Fx fx = active[i];
            fx.age += dt;

            if (fx.kind == Kind.Puff)
            {
                float k = Mathf.Clamp01(fx.age / fx.life);
                float eased = 1f - (1f - k) * (1f - k);
                fx.t.localScale = Vector3.Lerp(fx.startScale, fx.endScale, eased);

                if (fx.age >= fx.life)
                    Recycle(i);
                continue;
            }

            // Blob / Chunk
            if (!fx.landed)
            {
                fx.vel.y += gravity * dt;
                fx.vel *= Mathf.Max(0f, 1f - AirDrag * dt);

                Vector3 prev = fx.t.position;
                Vector3 step = fx.vel * dt;
                float dist = step.magnitude;

                if (dist > 0.0001f && RaycastEnvironment(prev, step / dist, dist + fx.size * 0.5f, out RaycastHit hit))
                {
                    if (fx.kind == Kind.Blob)
                    {
                        Splat(hit.point, hit.normal, fx.color, fx.size * Random.Range(3.5f, 6f));
                        Recycle(i);
                        continue;
                    }

                    fx.landed = true;
                    fx.t.position = hit.point + hit.normal * fx.size * 0.35f;
                }
                else
                {
                    fx.t.position = prev + step;
                    if (fx.kind == Kind.Chunk)
                        fx.t.Rotate(fx.spin * dt, Space.Self);
                }
            }

            // Rétrécit en fin de vie puis recycle
            float remaining = fx.life - fx.age;
            if (remaining < 0.4f)
                fx.t.localScale = Vector3.one * fx.size * Mathf.Clamp01(remaining / 0.4f);

            if (fx.age >= fx.life)
                Recycle(i);
        }

        // Taches : disparaissent doucement
        for (int i = splats.Count - 1; i >= 0; i--)
        {
            Fx fx = splats[i];
            fx.age += dt;

            float remaining = fx.life - fx.age;
            if (remaining < 3f)
            {
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(remaining / 3f));
                fx.t.localScale = fx.startScale * k;
            }

            if (fx.age >= fx.life)
            {
                Release(fx);
                splats.RemoveAt(i);
            }
        }
    }

    static bool RaycastEnvironment(Vector3 origin, Vector3 dir, float dist, out RaycastHit result)
    {
        // Le joueur (CharacterController) ne doit ni bloquer ni recevoir de taches.
        if (Physics.Raycast(origin, dir, out result, dist, JuiceFx.EnvironmentMask, QueryTriggerInteraction.Ignore))
            return !(result.collider is CharacterController);

        return false;
    }

    // ---------- Pool ----------

    Fx Get(JuiceFx.Shape shape)
    {
        Stack<Fx> pool = shape == JuiceFx.Shape.Sphere ? freeSpheres : freeCubes;
        Fx fx;

        if (pool.Count > 0)
        {
            fx = pool.Pop();
        }
        else
        {
            GameObject go = JuiceFx.CreateVisual(shape, Color.white, Vector3.one, transform);
            fx = new Fx { t = go.transform, r = go.GetComponent<MeshRenderer>(), shape = shape };
        }

        fx.age = 0f;
        fx.landed = false;
        fx.vel = Vector3.zero;
        fx.spin = Vector3.zero;
        return fx;
    }

    void Place(Fx fx, Vector3 position, Quaternion rotation, Vector3 scale, bool trackActive = true)
    {
        fx.t.SetPositionAndRotation(position, rotation);
        fx.t.localScale = scale;
        JuiceFx.SetColor(fx.r, fx.color);
        fx.t.gameObject.SetActive(true);

        if (trackActive)
            active.Add(fx);
    }

    void Recycle(int activeIndex)
    {
        Release(active[activeIndex]);
        active.RemoveAt(activeIndex);
    }

    void Release(Fx fx)
    {
        fx.t.gameObject.SetActive(false);
        (fx.shape == JuiceFx.Shape.Sphere ? freeSpheres : freeCubes).Push(fx);
    }
}
