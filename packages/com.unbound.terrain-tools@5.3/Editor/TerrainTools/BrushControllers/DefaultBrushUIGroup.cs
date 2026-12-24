using System;

namespace UnityEditor.TerrainTools
{
    internal class DefaultBrushUIGroup : BaseBrushUIGroup
    {
        public DefaultBrushUIGroup(string name, Func<TerrainToolsAnalytics.IBrushParameter[]> analyticsCall = null)
            : base(name, analyticsCall)
        {
            AddSizeController(new BrushSizeVariator(name, this, this));
            AddStrengthController(new BrushStrengthVariator(name, this, this));
            AddRotationController(new BrushRotationVariator(name, this, this));
            AddSpacingController(new BrushSpacingVariator(name, this, this));
            AddScatterController(new BrushScatterVariator(name, this, this));
            AddSmoothingController(new DefaultBrushSmoother());
            AddModifierKeyController(new DefaultBrushModifierKeys());
        }
    }
}
