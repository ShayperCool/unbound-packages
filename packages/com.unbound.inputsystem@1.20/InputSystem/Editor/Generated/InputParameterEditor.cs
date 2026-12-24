// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.Editor
{
#if UNITY_EDITOR
    public abstract unsafe partial class InputParameterEditor<TObject> : global::UnityEngine.InputSystem.Editor.InputParameterEditor where TObject : class
    {
        public TObject target { get => default; }
#if UNITY_INPUT_SYSTEM_ENABLE_UI
        public override void OnDrawVisualElements(global::UnityEngine.UIElements.VisualElement root, global::System.Action onChangedCallback) {  }
#endif
        protected virtual void OnEnable() {  }
    }
#endif
}
