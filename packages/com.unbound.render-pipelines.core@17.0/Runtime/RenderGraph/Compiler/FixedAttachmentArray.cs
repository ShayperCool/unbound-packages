// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering.RenderGraphModule.NativeRenderPassCompiler
{
    [global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Sequential)]
    public partial struct FixedAttachmentArray<DataType> where DataType : unmanaged
    {
        public const int MaxAttachments = 8;
        public static global::UnityEngine.Rendering.RenderGraphModule.NativeRenderPassCompiler.FixedAttachmentArray<DataType> Empty;
        public FixedAttachmentArray(DataType[] attachments) : this() {  }
        public FixedAttachmentArray(int numAttachments) : this() {  }
        public FixedAttachmentArray(global::Unity.Collections.NativeArray<DataType> attachments) : this() {  }
        public int size { get => default; }
        public DataType this[int index] { get => default; }
        public int Add(in DataType data) { return default; }
        public void Clear() {  }
    }
}
