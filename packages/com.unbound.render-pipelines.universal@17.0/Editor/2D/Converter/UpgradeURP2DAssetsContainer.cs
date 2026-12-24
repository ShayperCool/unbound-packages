namespace UnityEditor.Rendering.Universal
{
    public sealed class UpgradeURP2DAssetsContainer : RenderPipelineConverterContainer
    {
        public override string name => "Upgrade 2D (URP) Assets";
        public override string info => "Upgrade existing 2D (URP) assets to the current Universal Render Pipeline format.";
        public override int priority => -8500;
    }
}
