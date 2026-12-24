namespace UnityEditor.VFX.Block
{
    internal partial class CameraFade : global::UnityEditor.VFX.VFXBlock
    {
        public enum FadeApplicationMode { Color = 1, Alpha = 2, ColorAndAlpha = 3 }
        [global::UnityEngine.SerializeField] private bool cullWhenFaded = true;
        [global::UnityEngine.SerializeField] private global::UnityEditor.VFX.Block.CameraFade.FadeApplicationMode fadeMode = (global::UnityEditor.VFX.Block.CameraFade.FadeApplicationMode)2;
        [global::UnityEngine.SerializeField] private bool affectShadows = false;
    }
}
