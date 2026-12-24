namespace UnityEditor.VFX.Block
{
    internal partial class TriggerEvent : global::UnityEditor.VFX.VFXBlock
    {
        public enum Mode { Always = 0, Rate = 1, OnDie = 2 }
        [global::UnityEngine.SerializeField] private global::UnityEditor.VFX.Block.TriggerEvent.Mode mode;
        [global::UnityEngine.SerializeField] private bool clampToOne = true;
    }
}
