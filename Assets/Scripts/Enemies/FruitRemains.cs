using UnityEngine;

/// <summary>
/// Ce qui reste d'un fruit un court instant après sa mort : ses deux moitiés tranchées par un dash,
/// ou son corps qui se consume. Purement visuel : ne touche rien et disparaît tout seul.
///
/// La découpe n'a besoin d'aucun modèle en plus : chaque moitié est le fruit entier, dont les os de l'autre
/// moitié sont écrasés sur la tranche. Un disque de chair ferme la coupe.
/// </summary>
public class FruitRemains : MonoBehaviour
{
    enum Kind { TopHalf, BottomHalf, Burning }

    const int MaxHalves = 8;
    const float Gravity = 19f;
    static int halves;
    static MaterialPropertyBlock block;

    Kind kind;
    float age;
    float life;
    Vector3 velocity;
    Vector3 spinAxis;
    float spin;
    float halfHeight;
    int landings;
    Color juice;
    Color flesh;

    // Corps brûlé
    SkinnedMeshRenderer skin;
    Vector3 startScale;
    float bodyHeight;
    float bodyRadius;
    float nextEmber;
    Color charred;
    Color ember;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        halves = 0;
        block = null;
    }

    // ---------- Tranché ----------

    /// <summary>Crée les deux moitiés d'un fruit. Faux si c'est impossible ou s'il y en a déjà beaucoup.</summary>
    public static bool Slice(FruitEnemy fruit, Vector3 direction)
    {
        FruitAnatomy anatomy = FruitAnatomy.Of(fruit.name);
        Transform cut = FruitAnatomy.FindBone(fruit.transform, anatomy.cutBone);
        if (cut == null || fruit.Skin == null || halves + 2 > MaxHalves)
            return false;

        Vector3 flat = Vector3.ProjectOnPlane(direction, Vector3.up);
        flat = flat.sqrMagnitude > 0.01f ? flat.normalized : fruit.transform.forward;

        FruitRemains top = CreateHalf(fruit, anatomy, cut, true);
        top.velocity = flat * Random.Range(6f, 8f) + Vector3.up * Random.Range(6.5f, 8f);
        top.spinAxis = Vector3.Cross(Vector3.up, flat);
        top.spin = Random.Range(260f, 380f);
        top.life = 1.7f;
        top.halfHeight = 0.9f;

        FruitRemains bottom = CreateHalf(fruit, anatomy, cut, false);
        bottom.velocity = flat * 2.2f + Vector3.up * 1.5f;
        bottom.spinAxis = top.spinAxis;
        bottom.spin = 95f;
        bottom.life = 0.95f;
        bottom.halfHeight = 1.3f;
        return true;
    }

    static FruitRemains CreateHalf(FruitEnemy fruit, FruitAnatomy anatomy, Transform cut, bool top)
    {
        Vector3 up = cut.up;
        Vector3 closing = cut.position + up * (top ? 0.2f : -0.45f);     // où se referme la peau
        Vector3 pivot = cut.position + up * (top ? 1.1f : -1.7f);        // milieu de la moitié

        GameObject go = new GameObject(top ? "Moitié haute" : "Moitié basse");
        go.transform.SetPositionAndRotation(pivot, fruit.transform.rotation);

        Transform flat = new GameObject("Tranche").transform;
        flat.SetParent(go.transform, false);
        flat.position = closing;
        flat.localScale = Vector3.one * 0.0001f;

        Transform[] source = fruit.Skin.bones;
        Transform[] bones = new Transform[source.Length];
        for (int i = 0; i < source.Length; i++)
        {
            bool above = source[i] != null && (source[i] == cut || source[i].IsChildOf(cut));
            if (source[i] == null || above != top)
            {
                bones[i] = flat;
                continue;
            }

            Transform bone = new GameObject(source[i].name).transform;
            bone.SetParent(go.transform, false);
            bone.SetPositionAndRotation(source[i].position, source[i].rotation);
            bone.localScale = source[i].lossyScale;
            bones[i] = bone;
        }

        SkinnedMeshRenderer half = go.AddComponent<SkinnedMeshRenderer>();
        half.sharedMesh = fruit.Skin.sharedMesh;
        half.sharedMaterial = fruit.Skin.sharedMaterial;
        half.bones = bones;
        half.rootBone = go.transform;
        half.localBounds = new Bounds(Vector3.zero, Vector3.one * 7f);

        Color cutColor = anatomy.cutColor ?? fruit.Flesh;
        GameObject disc = JuiceFx.CreateVisual(JuiceFx.Shape.Disc, cutColor, new Vector3(anatomy.cutRadius * 2f, 0.05f, anatomy.cutRadius * 2f), go.transform);
        disc.transform.SetPositionAndRotation(closing, Quaternion.FromToRotation(Vector3.up, up));

        FruitRemains remains = go.AddComponent<FruitRemains>();
        remains.kind = top ? Kind.TopHalf : Kind.BottomHalf;
        remains.juice = fruit.Juice;
        remains.flesh = cutColor;
        halves++;
        return remains;
    }

    // ---------- Grillé ----------

    /// <summary>Le corps noircit, s'affaisse et finit en cendres. Il se détruit tout seul.</summary>
    public static bool Burn(FruitEnemy fruit, Color charred, Color ember)
    {
        if (fruit.Skin == null)
            return false;

        if (fruit.Animator != null)
            fruit.Animator.speed = 0f;

        FruitRemains remains = fruit.gameObject.AddComponent<FruitRemains>();
        remains.kind = Kind.Burning;
        remains.life = Random.Range(0.5f, 0.65f);
        remains.skin = fruit.Skin;
        remains.startScale = fruit.transform.localScale;
        remains.bodyHeight = fruit.Size.height;
        remains.bodyRadius = fruit.Radius;
        remains.charred = charred;
        remains.ember = ember;
        remains.juice = Color.Lerp(fruit.Juice, charred, 0.8f);
        remains.flesh = charred;
        return true;
    }

    // ---------- Vie ----------

    void OnDestroy()
    {
        if (kind != Kind.Burning)
            halves = Mathf.Max(0, halves - 1);
    }

    void Update()
    {
        age += Time.deltaTime;

        if (kind == Kind.Burning)
            UpdateBurning();
        else
            UpdateHalf(Time.deltaTime);
    }

    void UpdateHalf(float dt)
    {
        velocity += Vector3.down * (Gravity * dt);
        Vector3 step = velocity * dt;

        // Un mur l'arrête net.
        Vector3 flat = new Vector3(step.x, 0f, step.z);
        if (flat.sqrMagnitude > 0.000001f && Hits(flat.normalized, flat.magnitude + 0.6f, out _))
        {
            velocity.x = velocity.z = 0f;
            step.x = step.z = 0f;
        }

        if (velocity.y < 0f && Hits(Vector3.down, halfHeight - step.y, out RaycastHit ground))
        {
            step.y = Mathf.Max(step.y, halfHeight - ground.distance);
            Land(ground);
        }

        transform.position += step;
        transform.Rotate(spinAxis, spin * dt, Space.World);

        if (age < life)
            return;

        JuiceFx.Burst(transform.position, Vector3.up, juice, flesh, kind == Kind.TopHalf ? 0.9f : 0.7f);
        Destroy(gameObject);
    }

    bool Hits(Vector3 direction, float distance, out RaycastHit hit)
    {
        return Physics.Raycast(transform.position, direction, out hit, distance, JuiceFx.EnvironmentMask, QueryTriggerInteraction.Ignore)
               && !(hit.collider is CharacterController);
    }

    // Un rebond mou, puis il reste au sol.
    void Land(RaycastHit ground)
    {
        landings++;
        if (landings == 1)
        {
            JuiceFx.Splat(ground.point, ground.normal, juice, 1.8f);
            velocity = new Vector3(velocity.x * 0.5f, -velocity.y * 0.3f, velocity.z * 0.5f);
            spin *= 0.45f;
        }
        else
        {
            velocity = new Vector3(velocity.x * 0.2f, 0f, velocity.z * 0.2f);
            spin *= 0.2f;
        }
    }

    void UpdateBurning()
    {
        float k = Mathf.Clamp01(age / life);

        if (block == null)
            block = new MaterialPropertyBlock();
        block.Clear();
        block.SetColor(GlowMaterials.BaseColor, Color.Lerp(Color.white, charred, Mathf.Clamp01(k * 3.5f)));
        skin.SetPropertyBlock(block, 0);

        // Il tremble, se tasse, puis s'écroule d'un coup.
        float collapse = Mathf.Pow(Mathf.InverseLerp(0.25f, 1f, k), 2.2f);
        float shiver = Mathf.Sin(age * 90f) * 0.03f * (1f - k);
        transform.localScale = Vector3.Scale(startScale, new Vector3(1f - collapse * 0.25f + shiver, 1f - collapse * 0.85f, 1f - collapse * 0.25f - shiver));

        float height = bodyHeight * (1f - collapse * 0.85f);
        if (age >= nextEmber)
        {
            nextEmber = age + 0.045f;
            Vector2 around = Random.insideUnitCircle * bodyRadius;
            Fx.Sparks(transform.position + new Vector3(around.x, Random.value * height, around.y), Vector3.up, ember, 3, 4.5f);
        }

        if (age < life)
            return;

        Vector3 place = transform.position + Vector3.up * 0.8f;
        JuiceFx.Burst(place, Vector3.up, charred, Color.Lerp(charred, ember, 0.35f), 0.8f);
        Fx.Sparks(place, Vector3.up, ember, 16, 7f);
        Destroy(gameObject);
    }
}
