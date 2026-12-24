namespace UnityEditor.VFX.Block
{
    internal partial class PositionSequential : global::UnityEditor.VFX.VFXBlock
    {
        public enum IndexMode { ParticleID = 0, StripIndex = 1, Custom = 2 }
        public enum SequentialShape { Line = 0, Circle = 1, ThreeDimensional = 2, Custom = 3 }
        public global::UnityEditor.VFX.Block.AttributeCompositionMode compositionPosition = (global::UnityEditor.VFX.Block.AttributeCompositionMode)1;
        public global::UnityEditor.VFX.Block.AttributeCompositionMode compositionDirection = (global::UnityEditor.VFX.Block.AttributeCompositionMode)0;
        public global::UnityEditor.VFX.Block.AttributeCompositionMode compositionTargetPosition = (global::UnityEditor.VFX.Block.AttributeCompositionMode)1;
        [global::UnityEngine.SerializeField] protected global::UnityEditor.VFX.Block.PositionSequential.SequentialShape shape = (global::UnityEditor.VFX.Block.PositionSequential.SequentialShape)0;
        [global::UnityEngine.SerializeField] protected global::UnityEditor.VFX.Block.PositionSequential.IndexMode index = (global::UnityEditor.VFX.Block.PositionSequential.IndexMode)0;
        [global::UnityEngine.SerializeField] private bool writePosition = true;
        [global::UnityEngine.SerializeField] private bool writeTargetPosition = false;
        [global::UnityEngine.SerializeField] private global::UnityEditor.VFX.VFXOperatorUtility.SequentialAddressingMode mode = (global::UnityEditor.VFX.VFXOperatorUtility.SequentialAddressingMode)1;
    }
}
