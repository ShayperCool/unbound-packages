namespace UnityEditor.Rendering.Universal
{
    public abstract class RenderPipelineConverterContainer
    {
        public abstract string name { get; }
        public virtual string info => string.Empty;
        public virtual int priority => 0;
    }
}
