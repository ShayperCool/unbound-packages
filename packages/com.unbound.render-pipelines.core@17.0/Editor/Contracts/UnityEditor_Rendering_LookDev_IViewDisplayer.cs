// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering.LookDev
{
    public partial interface IViewDisplayer
    {
        event global::System.Action<global::UnityEngine.Object, global::UnityEditor.Rendering.LookDev.ViewCompositionIndex, global::UnityEngine.Vector2> OnChangingEnvironmentInView;
        event global::System.Action<global::UnityEngine.GameObject, global::UnityEditor.Rendering.LookDev.ViewCompositionIndex, global::UnityEngine.Vector2> OnChangingObjectInView;
        event global::System.Action OnClosed;
        event global::System.Action<global::UnityEditor.Rendering.LookDev.Layout, global::UnityEditor.Rendering.LookDev.SidePanel> OnLayoutChanged;
        event global::System.Action<global::UnityEngine.UIElements.IMouseEvent> OnMouseEventInView;
        event global::System.Action OnRenderDocAcquisitionTriggered;
        event global::System.Action OnUpdateRequested;
        global::UnityEngine.Rect GetRect(global::UnityEditor.Rendering.LookDev.ViewCompositionIndex index);
        void Repaint();
        void SetTexture(global::UnityEditor.Rendering.LookDev.ViewCompositionIndex index, global::UnityEngine.Texture texture);
    }
}
