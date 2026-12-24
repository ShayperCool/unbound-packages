// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    public partial class UniversalCameraHistory : global::System.IDisposable, global::UnityEngine.Rendering.ICameraHistoryReadAccess, global::UnityEngine.Rendering.ICameraHistoryWriteAccess, global::UnityEngine.Rendering.IPerFrameHistoryAccessTracker
    {
        #pragma warning disable CS0067
        public event global::UnityEngine.Rendering.ICameraHistoryReadAccess.HistoryRequestDelegate OnGatherHistoryRequests;
        #pragma warning restore CS0067
        public void Dispose() {  }
        public Type GetHistoryForRead<Type>() where Type : global::UnityEngine.Rendering.ContextItem { return default; }
        public Type GetHistoryForWrite<Type>() where Type : global::UnityEngine.Rendering.ContextItem, new() { return default; }
        public bool IsAccessRequested<Type>() where Type : global::UnityEngine.Rendering.ContextItem { return default; }
        public bool IsWritten<Type>() where Type : global::UnityEngine.Rendering.ContextItem { return default; }
        public void RequestAccess<Type>() where Type : global::UnityEngine.Rendering.ContextItem {  }
    }

}
