// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering
{
    public abstract partial class ExpandedStateBase<TState> where TState : struct, global::System.IConvertible
    {
        public bool this[TState mask] { get => default; set { } }
        public abstract void CollapseAll();
        public abstract void ExpandAll();
        public abstract bool GetExpandedAreas(TState mask);
        public abstract void SetExpandedAreas(TState mask, bool value);
    }
}
