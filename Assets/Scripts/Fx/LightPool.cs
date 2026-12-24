using UnityEngine;

/// <summary>
/// Six lumières pour tous les éclats du jeu. Si elles sont toutes prises, la plus faible laisse sa place :
/// le nombre de lumières ne monte jamais, même au milieu d'une réaction en chaîne.
/// </summary>
public class LightPool
{
    const int Count = 6;

    class Slot
    {
        public Light light;
        public float age;
        public float duration;
        public float intensity;
    }

    readonly Slot[] slots = new Slot[Count];

    public LightPool(Transform parent)
    {
        for (int i = 0; i < Count; i++)
        {
            Light light = new GameObject("Éclat").AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.type = LightType.Point;
            light.shadows = LightShadows.None;
            light.enabled = false;
            slots[i] = new Slot { light = light };
        }
    }

    /// <param name="intensity">Force de la lumière, indépendante de la portée : 6 se voit bien, 12 éblouit.</param>
    public void Flash(Vector3 position, Color color, float range, float intensity, float duration)
    {
        float strength = StrengthFor(intensity, range);

        Slot chosen = slots[0];
        for (int i = 0; i < Count; i++)
        {
            if (!slots[i].light.enabled)
            {
                chosen = slots[i];
                break;
            }
            if (slots[i].light.intensity < chosen.light.intensity)
                chosen = slots[i];
        }

        if (chosen.light.enabled && chosen.light.intensity > strength)
            return;

        chosen.light.transform.position = position;
        chosen.light.color = color;
        chosen.light.range = range;
        chosen.light.intensity = strength;
        chosen.light.enabled = true;
        chosen.intensity = strength;
        chosen.duration = Mathf.Max(0.02f, duration);
        chosen.age = 0f;
    }

    /// <summary>La lumière d'URP faiblit avec le carré de la distance : on compense pour éclairer pareil à toutes les portées.</summary>
    public static float StrengthFor(float intensity, float range)
    {
        return intensity * range * range * 0.05f;
    }

    public void Tick(float dt)
    {
        for (int i = 0; i < Count; i++)
        {
            Slot slot = slots[i];
            if (slot.light == null || !slot.light.enabled)
                continue;

            float left = 1f - slot.age / slot.duration;
            slot.light.intensity = slot.intensity * left * left;
            slot.age += dt;
            if (left <= 0f)
                slot.light.enabled = false;
        }
    }
}
