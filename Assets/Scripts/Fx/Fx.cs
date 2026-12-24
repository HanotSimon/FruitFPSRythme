using UnityEngine;

/// <summary>
/// Tous les effets visuels « néon metal » du jeu, appelables d'une ligne depuis n'importe où.
/// Rien à brancher : les effets se créent tout seuls et se recyclent.
/// </summary>
public static class Fx
{
    // ---------- Dans le monde ----------

    /// <summary>Éclair brisé entre deux points.</summary>
    public static void Lightning(Vector3 from, Vector3 to, Color color, float width = 0.25f, float duration = 0.25f)
    {
        FxRunner runner = FxRunner.Get();
        if (runner != null)
            runner.StartBolt(from, to, color, width, duration);
    }

    /// <summary>Grosse explosion : flash, boule, onde au sol, étincelles.</summary>
    public static void Explosion(Vector3 center, float radius, Color color)
    {
        FxRunner runner = FxRunner.Get();
        if (runner != null)
            runner.StartExplosion(center, radius, color);
    }

    /// <summary>Anneau de lumière qui s'élargit, à plat sur le plan perpendiculaire à « normal ».</summary>
    public static void Ring(Vector3 center, Vector3 normal, Color color, float startRadius, float endRadius, float duration)
    {
        FxRunner runner = FxRunner.Get();
        if (runner != null)
            runner.StartRing(center, normal, color, startRadius, endRadius, duration);
    }

    /// <summary>Gerbe d'étincelles. Une direction nulle (Vector3.zero) les envoie dans tous les sens.</summary>
    public static void Sparks(Vector3 point, Vector3 direction, Color color, int count = 12, float speed = 8f)
    {
        FxRunner runner = FxRunner.Get();
        if (runner != null)
            runner.Sparks.Burst(point, direction, color, count, speed);
    }

    /// <summary>Trait de lumière bref (tir).</summary>
    public static void Tracer(Vector3 from, Vector3 to, Color color, float width = 0.06f, float duration = 0.1f)
    {
        FxRunner runner = FxRunner.Get();
        if (runner != null)
            runner.StartTracer(from, to, color, width, duration);
    }

    /// <summary>Flamme au bout du canon.</summary>
    public static void MuzzleFlash(Vector3 position, Vector3 direction, Color color, float size = 1f)
    {
        FxRunner runner = FxRunner.Get();
        if (runner != null)
            runner.StartMuzzle(position, direction, color, size);
    }

    /// <summary>Lumière brève qui éclaire le décor.</summary>
    public static void Flash(Vector3 position, Color color, float range = 10f, float intensity = 6f, float duration = 0.15f)
    {
        FxRunner runner = FxRunner.Get();
        if (runner != null)
            runner.Lights.Flash(position, color, range, intensity, duration);
    }

    /// <summary>Texte qui s'envole d'un point du monde (« CHAÎNE x4 »...).</summary>
    public static void WorldText(Vector3 position, string text, Color color, float size = 1f)
    {
        FxRunner runner = FxRunner.Get();
        if (runner != null)
            runner.Texts.Show(position, text, color, size);
    }

    /// <summary>
    /// Matériau lumineux partagé, dans la forme voulue : par exemple GlowShape.Shell pour envelopper un modèle.
    /// Pour changer sa couleur, utilise un MaterialPropertyBlock (_BaseColor, avec NeonStyle.Glow) ou une copie.
    /// Null si les assets du jeu ne sont pas prêts.
    /// </summary>
    public static Material GlowMaterial(GlowShape shape)
    {
        return GlowMaterials.Get(shape);
    }

    // ---------- Caméra et écran ----------

    /// <summary>Secousse de caméra (0 à 1), dosée par l'option « tremblements ».</summary>
    public static void Shake(float strength, float duration = 0.2f)
    {
        if (CameraRig.Instance != null)
            CameraRig.Instance.Shake(strength, duration);
    }

    /// <summary>Coup de zoom : écart de champ de vision en degrés, qui revient tout seul.</summary>
    public static void Punch(float degrees, float duration = 0.25f)
    {
        if (CameraRig.Instance != null)
            CameraRig.Instance.Punch(degrees, duration);
    }

    /// <summary>Incline la caméra (degrés, positif = vers la droite), puis la laisse revenir toute seule.</summary>
    public static void Tilt(float degrees, float duration = 0.3f)
    {
        if (CameraRig.Instance != null)
            CameraRig.Instance.Tilt(degrees, duration);
    }

    /// <summary>Voile de couleur sur tout l'écran, qui s'efface.</summary>
    public static void ScreenFlash(Color color, float alpha = 0.25f, float duration = 0.2f)
    {
        FxRunner runner = FxRunner.Get();
        if (runner != null)
            runner.Screen.Flash(color, alpha, duration);
    }

    /// <summary>Lignes de vitesse sur les bords de l'écran (0 à 1). À rappeler à chaque image tant que ça dure.</summary>
    public static void SpeedLines(float strength)
    {
        if (strength <= 0f)
            return;

        FxRunner runner = FxRunner.Get();
        if (runner != null)
            runner.Screen.Lines(strength);
    }

    /// <summary>Fige l'action une fraction de seconde pour donner du poids à un coup. La musique continue.</summary>
    public static void HitStop(float seconds = 0.06f, float timeScale = 0.05f)
    {
        FxRunner runner = FxRunner.Get();
        if (runner != null)
            runner.HitStop.Begin(seconds, timeScale);
    }
}
