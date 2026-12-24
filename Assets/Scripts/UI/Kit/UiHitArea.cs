using UnityEngine;
using UnityEngine.UI;

/// <summary>Zone invisible qui reçoit la souris. Elle ne bouge pas quand le dessin s'anime : pas de tremblement au survol.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public class UiHitArea : Graphic
{
    public static UiHitArea Add(GameObject target)
    {
        UiHitArea area = target.AddComponent<UiHitArea>();
        area.raycastTarget = true;
        return area;
    }

    public override void SetMaterialDirty() { }
    public override void SetVerticesDirty() { }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
    }
}
