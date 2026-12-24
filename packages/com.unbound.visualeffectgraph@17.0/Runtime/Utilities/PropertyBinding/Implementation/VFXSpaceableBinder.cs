namespace UnityEngine.VFX.Utility
{
    internal abstract class VFXSpaceableBinder : VFXBinderBase
    {
        public enum BinderSpace
        {
            Local = 0,
            World = 1
        }

        public BinderSpace Space = BinderSpace.Local;

        protected void ApplySpace(VisualEffect component, out Matrix4x4 mat)
        {
            mat = Space == BinderSpace.Local && component != null
                ? component.transform.worldToLocalMatrix
                : Matrix4x4.identity;
        }
    }
}
