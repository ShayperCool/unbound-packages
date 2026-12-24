// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    public sealed partial class TaaHistory : global::UnityEngine.Rendering.CameraHistoryItem
    {
        public TaaHistory() {  }
        public global::UnityEngine.Rendering.RTHandle GetAccumulationTexture(int eyeIndex = 0) { return default; }
        public int GetAccumulationVersion(int eyeIndex = 0) { return default; }
        public override void OnCreate(global::UnityEngine.Rendering.BufferedRTHandleSystem owner, uint typeId) {  }
        public override void Reset() {  }
    }

}
