namespace UnityEditor.VFX.Block
{
    internal partial class Orient : global::UnityEditor.VFX.VFXBlock
    {
        public enum AxesPair { XY = 0, XZ = 1, YX = 2, YZ = 3, ZX = 4, ZY = 5 }
        public enum Mode { FaceCameraPlane = 0, FaceCameraPosition = 1, LookAtPosition = 2, AlongVelocity = 3, FixedAxis = 4, Advanced = 5, FaceCameraAlongProjPos = 6 }
        public global::UnityEditor.VFX.Block.Orient.Mode mode;
        public global::UnityEditor.VFX.Block.Orient.AxesPair axes = (global::UnityEditor.VFX.Block.Orient.AxesPair)4;
        public bool faceRay = true;
    }
}
