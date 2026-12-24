namespace UnityEditor.VFX.Operator
{
    internal partial class SampleMesh : global::UnityEditor.VFX.VFXOperator
    {
        public enum PlacementMode { Default = 0 }
        public enum SkinnedRootTransform { Default = 0 }
        public enum SourceType { Default = 0 }
        public enum SurfaceCoordinates { Default = 0 }
        public enum VertexAttributeFlag { Default = 0 }
        [global::UnityEngine.SerializeField] private global::UnityEditor.VFX.Operator.SampleMesh.VertexAttributeFlag output = (global::UnityEditor.VFX.Operator.SampleMesh.VertexAttributeFlag)97;
        [global::UnityEngine.SerializeField] private global::UnityEditor.VFX.VFXOperatorUtility.SequentialAddressingMode mode = (global::UnityEditor.VFX.VFXOperatorUtility.SequentialAddressingMode)1;
        [global::UnityEngine.SerializeField] private global::UnityEditor.VFX.Operator.SampleMesh.PlacementMode placementMode = (global::UnityEditor.VFX.Operator.SampleMesh.PlacementMode)0;
        [global::UnityEngine.SerializeField] private global::UnityEditor.VFX.Operator.SampleMesh.SurfaceCoordinates surfaceCoordinates = (global::UnityEditor.VFX.Operator.SampleMesh.SurfaceCoordinates)1;
        [global::UnityEngine.SerializeField] private global::UnityEditor.VFX.Operator.SampleMesh.SourceType source = (global::UnityEditor.VFX.Operator.SampleMesh.SourceType)0;
        [global::UnityEngine.SerializeField] public global::UnityEditor.VFX.Operator.SampleMesh.SkinnedRootTransform skinnedTransform = (global::UnityEditor.VFX.Operator.SampleMesh.SkinnedRootTransform)1;
    }
}
