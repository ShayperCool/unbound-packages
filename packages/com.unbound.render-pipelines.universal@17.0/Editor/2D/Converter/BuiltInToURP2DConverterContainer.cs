namespace UnityEditor.Rendering.Universal
{
    public sealed class BuiltInToURP2DConverterContainer : RenderPipelineConverterContainer
    {
        public override string name => "Built-in to 2D (URP)";
        public override string info => "Convert 2D assets from Built-in Render Pipeline to Universal Render Pipeline 2D.";
        public override int priority => -9000;
    }
}
