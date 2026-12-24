namespace UnityEditor.Rendering.Universal
{
    public sealed class BuiltInToURPConverterContainer : RenderPipelineConverterContainer
    {
        public override string name => "Built-in to URP";
        public override string info => "Convert assets from Built-in Render Pipeline to Universal Render Pipeline.";
        public override int priority => -10000;
    }
}
