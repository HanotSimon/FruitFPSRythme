using UnityEngine;

/// <summary>
/// La mort d'un fruit à l'écran : toujours du jus partout, avec une signature différente selon ce qui l'a tué.
/// Les fruits explosifs passent par <see cref="ChainReaction"/>.
/// </summary>
public static class FruitDeath
{
    static readonly Color Charred = new Color(0.07f, 0.055f, 0.05f);
    static readonly Color Ember = new Color(1f, 0.42f, 0.06f);

    /// <summary>Joue la mort et fait disparaître le fruit.</summary>
    /// <param name="direction">Sens du coup : le jus part de ce côté.</param>
    public static void Play(FruitEnemy fruit, Vector3 direction, KillCause cause)
    {
        Vector3 center = fruit.Center;
        Vector3 forward = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector3.up;
        float size = Mathf.Clamp(fruit.Size.height / 1.4f, 0.7f, 1.8f);

        switch (cause)
        {
            // Tombé hors de l'arène : personne ne le voit.
            case KillCause.Fall:
                break;

            // Tranché net : le haut s'envole, les jambes font encore un pas.
            case KillCause.Dash:
                bool sliced = FruitRemains.Slice(fruit, forward);
                JuiceFx.Burst(center, forward, fruit.Juice, fruit.Flesh, sliced ? size * 0.65f : size);
                Vector3 across = Vector3.Cross(Vector3.up, forward);
                Fx.Tracer(center - across * 3.5f + Vector3.up * 0.4f, center + across * 3.5f - Vector3.up * 0.4f, NeonStyle.Cyan, 0.22f, 0.16f);
                break;

            // Grillé : le corps noircit et s'effondre en braises.
            case KillCause.Flames:
                JuiceFx.Burst(center, forward, Color.Lerp(fruit.Juice, Charred, 0.55f), Color.Lerp(fruit.Flesh, Charred, 0.4f), size * 0.5f);
                Fx.Sparks(center, Vector3.up, Ember, 22, 6f);
                if (FruitRemains.Burn(fruit, Charred, Ember))
                    return;     // il se détruira une fois consumé
                break;

            // Tronçonneuse : deux grandes gerbes, dont une vers le joueur.
            case KillCause.Chainsaw:
                JuiceFx.Burst(center, forward, fruit.Juice, fruit.Flesh, size);
                Vector3 side = Vector3.Cross(Vector3.up, forward) * (Random.value < 0.5f ? -1f : 1f);
                JuiceFx.Spray(center, side + Vector3.up * 0.9f, fruit.Juice, 20, 13f, 0.25f);
                JuiceFx.Spray(center, -forward * 0.8f + Vector3.up * 0.7f, fruit.Flesh, 10, 9f, 0.35f);
                break;

            // Foudroyé : la décharge file dans le sol tout autour.
            case KillCause.Finisher:
                JuiceFx.Burst(center, forward, fruit.Juice, fruit.Flesh, size);
                for (int i = 0; i < 4; i++)
                {
                    Vector3 around = Quaternion.Euler(0f, i * 90f + Random.Range(-30f, 30f), 0f) * Vector3.forward;
                    Vector3 end = center + around * Random.Range(3f, 5.5f) + Vector3.down * fruit.Size.height * 0.45f;
                    Fx.Lightning(center, end, NeonStyle.Gold, 0.16f, Random.Range(0.18f, 0.34f));
                }
                break;

            // Soufflé par une explosion : le jus part dans le sens du souffle.
            case KillCause.FruitExplosion:
            case KillCause.KnifeExplosion:
                JuiceFx.Burst(center, forward, fruit.Juice, fruit.Flesh, size * 0.85f);
                JuiceFx.Spray(center, forward + Vector3.up * 0.3f, fruit.Juice, 10, 14f, 0.3f);
                break;

            // Écrasé : le jus repart en étoile depuis le point de choc.
            case KillCause.Bounce:
                JuiceFx.Burst(center, forward, fruit.Juice, fruit.Flesh, size);
                Fx.Ring(center, forward, fruit.GlowTint, 0.6f, 5f, 0.3f);
                Sfx.PlayAt(SoundId.KillGood, center, 0.8f, 0.85f);
                break;

            default:
                JuiceFx.Burst(center, forward, fruit.Juice, fruit.Flesh, size);
                break;
        }

        Object.Destroy(fruit.gameObject);
    }
}
