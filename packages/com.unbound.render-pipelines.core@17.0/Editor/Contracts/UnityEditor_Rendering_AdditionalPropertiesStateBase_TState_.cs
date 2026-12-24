// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering
{
    public abstract partial class AdditionalPropertiesStateBase<TState> where TState : struct, global::System.IConvertible
    {
        public bool this[TState mask] { get => default; set { } }
        public abstract bool GetAdditionalPropertiesState(TState mask);
        public abstract void HideAll();
        public void RegisterEditor(global::UnityEditor.Editor editor) {  }
        protected internal void ResetAnimation(TState mask) {  }
        protected abstract void SetAdditionalPropertiesStateValue(TState mask, bool value);
        public void SetAdditionalPropertiesState(TState mask, bool value) {  }
        public abstract void ShowAll();
        public void UnregisterEditor(global::UnityEditor.Editor editor) {  }
    }
}
