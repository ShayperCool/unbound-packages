namespace UnityEditor.VFX
{
    internal abstract partial class VFXSRPSubOutput : VFXModel
    {
        protected VFXAbstractRenderedOutput owner => m_Parent as VFXAbstractRenderedOutput;

        public virtual bool supportsMotionVector => false;

        public virtual string GetBlendModeStr() => string.Empty;

        public virtual string GetRenderQueueStr() => "Geometry";
    }
}
