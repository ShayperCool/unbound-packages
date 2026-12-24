// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    public abstract partial class DebugDisplayStats<TProfileId> where TProfileId : global::System.Enum
    {
        protected bool averageProfilerTimingsOverASecond;
        protected bool hideEmptyScopes;
        protected global::UnityEngine.Rendering.DebugUI.Widget BuildDetailedStatsList(string title, global::System.Collections.Generic.List<TProfileId> samplers) { return default; }
        public abstract void DisableProfilingRecorders();
        public abstract void EnableProfilingRecorders();
        protected global::System.Collections.Generic.List<TProfileId> GetProfilerIdsToDisplay() { return default; }
        public abstract void RegisterDebugUI(global::System.Collections.Generic.List<global::UnityEngine.Rendering.DebugUI.Widget> list);
        protected void UpdateDetailedStats(global::System.Collections.Generic.List<TProfileId> samplers) {  }
        public abstract void Update();
    }
}
