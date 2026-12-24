using UnityEngine;

/// <summary>Un effet durable, attaché à un objet (jet de flammes, tronçonneuse), qui se dessine avec le pinceau commun.</summary>
public abstract class FxPainter : MonoBehaviour
{
    FxRunner runner;

    protected virtual void OnEnable()
    {
        Connect();
    }

    protected virtual void OnDisable()
    {
        if (runner != null)
            runner.Painting -= Paint;
        runner = null;
    }

    /// <summary>S'inscrit auprès de l'objet « Effets » de la scène (recréé s'il a disparu).</summary>
    protected void Connect()
    {
        if (runner != null)
            return;

        runner = FxRunner.Get();
        if (runner != null)
            runner.Painting += Paint;
    }

    /// <summary>Appelé à chaque image, une fois la caméra à sa place définitive.</summary>
    protected abstract void Paint(GlowBrush brush);
}
