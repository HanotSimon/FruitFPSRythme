using UnityEngine;

/// <summary>Un fruit du décor des menus : il danse, saute sur le beat, et ne fait de mal à personne.</summary>
public class MenuFruit : MonoBehaviour
{
    const float HopTime = 0.28f;
    const float HopHeight = 0.55f;
    const float Lean = 9f;

    Animator animator;
    int dance;
    float lean, leanTarget;
    float hopAge = 1f;
    float mood;                     // chacun a son énergie : la foule ne bouge pas d'un bloc
    Vector3 place;
    Quaternion facing;

    /// <summary>Copie un fruit du jeu pour le décor, sans collisions ni comportement. Null si le prefab manque.</summary>
    public static MenuFruit Create(FruitEntry fruit, Transform parent, Vector3 position, float yaw, float scale = 1f)
    {
        if (fruit == null || fruit.prefab == null)
            return null;

        // Préparé éteint : aucun de ses scripts ne démarre.
        GameObject holder = new GameObject("Fruit " + fruit.displayName);
        holder.SetActive(false);
        holder.transform.SetParent(parent, false);
        GameObject copy = Instantiate(fruit.prefab, holder.transform, false);
        copy.name = fruit.prefab.name;
        copy.transform.localPosition = Vector3.zero;
        copy.transform.localRotation = Quaternion.identity;

        foreach (MonoBehaviour script in copy.GetComponentsInChildren<MonoBehaviour>(true))
            DestroyImmediate(script);
        foreach (Joint joint in copy.GetComponentsInChildren<Joint>(true))
            DestroyImmediate(joint);
        foreach (Rigidbody body in copy.GetComponentsInChildren<Rigidbody>(true))
            DestroyImmediate(body);
        foreach (Collider collider in copy.GetComponentsInChildren<Collider>(true))
            DestroyImmediate(collider);

        MenuFruit view = holder.AddComponent<MenuFruit>();
        view.place = position;
        view.facing = Quaternion.Euler(0f, yaw, 0f);
        view.mood = Random.Range(0.75f, 1.15f);
        view.leanTarget = Random.value < 0.5f ? -1f : 1f;
        view.animator = copy.GetComponentInChildren<Animator>(true);
        view.transform.SetLocalPositionAndRotation(position, view.facing);
        view.transform.localScale = Vector3.one * scale;
        holder.SetActive(true);
        view.StartDancing(copy.name);
        return view;
    }

    void StartDancing(string fruitName)
    {
        if (animator == null)
            return;

        animator.enabled = true;
        animator.applyRootMotion = false;
        animator.speed = mood;
        foreach (string clip in new[] { "WinnerDance", "Idle" })
        {
            dance = Animator.StringToHash(fruitName + "Rig|" + clip);
            if (!animator.HasState(0, dance))
                continue;

            animator.Play(dance, 0, Random.value);
            return;
        }

        animator = null;
    }

    public void OnBeat()
    {
        leanTarget = -leanTarget;
        hopAge = 0f;
    }

    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        hopAge += dt;
        lean = Mathf.Lerp(lean, leanTarget * Lean * mood, 1f - Mathf.Exp(-11f * dt));

        float hop = hopAge < HopTime ? Mathf.Sin(hopAge / HopTime * Mathf.PI) * HopHeight * mood : 0f;
        transform.localPosition = place + Vector3.up * hop;
        transform.localRotation = facing * Quaternion.Euler(0f, 0f, lean);

        // Les clips importés ne bouclent pas tout seuls.
        if (animator != null && animator.GetCurrentAnimatorStateInfo(0).normalizedTime >= 1f && !animator.IsInTransition(0))
            animator.CrossFadeInFixedTime(dance, 0.1f, 0, 0f);
    }
}
