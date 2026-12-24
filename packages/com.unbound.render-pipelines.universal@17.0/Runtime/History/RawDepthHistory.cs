// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    public sealed partial class RawDepthHistory : global::UnityEngine.Rendering.CameraHistoryItem
    {
        public RawDepthHistory() {  }
        public global::UnityEngine.Rendering.RTHandle GetCurrentTexture(int eyeIndex = 0) { return default; }
        public global::UnityEngine.Rendering.RTHandle GetPreviousTexture(int eyeIndex = 0) { return default; }
        public override void OnCreate(global::UnityEngine.Rendering.BufferedRTHandleSystem owner, uint typeId) {  }
        public override void Reset() {  }
    }

}
