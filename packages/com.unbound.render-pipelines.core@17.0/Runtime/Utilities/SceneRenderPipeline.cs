// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    [global::UnityEngine.ExecuteAlways]
    [global::System.Serializable]
    public partial class SceneRenderPipeline : global::UnityEngine.MonoBehaviour
    {
        public global::UnityEngine.Rendering.RenderPipelineAsset renderPipelineAsset;
        [global::UnityEngine.SerializeField]
        private bool firstTimeCreated;
        public SceneRenderPipeline() {  }
        internal partial class SceneRenderPipelineAnalytic
        {
            [global::System.Serializable]
            internal partial class Data
            {
                public string scene_guid;
            }
        }
    }
}
