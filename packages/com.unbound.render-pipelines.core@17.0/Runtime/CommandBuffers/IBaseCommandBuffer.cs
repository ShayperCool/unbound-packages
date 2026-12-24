// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    public partial interface IBaseCommandBuffer
    {
        void BeginSample(string name);
        void BeginSample(global::Unity.Profiling.ProfilerMarker marker);
        void BeginSample(global::UnityEngine.Profiling.CustomSampler sampler);
        void DisableKeyword(global::UnityEngine.ComputeShader computeShader, in global::UnityEngine.Rendering.LocalKeyword keyword);
        void DisableKeyword(global::UnityEngine.Material material, in global::UnityEngine.Rendering.LocalKeyword keyword);
        void DisableKeyword(in global::UnityEngine.Rendering.GlobalKeyword keyword);
        void DisableScissorRect();
        void DisableShaderKeyword(string keyword);
        void EnableKeyword(global::UnityEngine.ComputeShader computeShader, in global::UnityEngine.Rendering.LocalKeyword keyword);
        void EnableKeyword(global::UnityEngine.Material material, in global::UnityEngine.Rendering.LocalKeyword keyword);
        void EnableKeyword(in global::UnityEngine.Rendering.GlobalKeyword keyword);
        void EnableScissorRect(global::UnityEngine.Rect scissor);
        void EnableShaderKeyword(string keyword);
        void EndSample(string name);
        void EndSample(global::Unity.Profiling.ProfilerMarker marker);
        void EndSample(global::UnityEngine.Profiling.CustomSampler sampler);
        void IncrementUpdateCount(global::UnityEngine.Rendering.RenderTargetIdentifier dest);
        void InvokeOnRenderObjectCallbacks();
        void IssuePluginCustomBlit(global::System.IntPtr callback, uint command, global::UnityEngine.Rendering.RenderTargetIdentifier source, global::UnityEngine.Rendering.RenderTargetIdentifier dest, uint commandParam, uint commandFlags);
        void IssuePluginCustomTextureUpdateV2(global::System.IntPtr callback, global::UnityEngine.Texture targetTexture, uint userData);
        void IssuePluginEventAndData(global::System.IntPtr callback, int eventID, global::System.IntPtr data);
        void IssuePluginEvent(global::System.IntPtr callback, int eventID);
        void MarkLateLatchMatrixShaderPropertyID(global::UnityEngine.Rendering.CameraLateLatchMatrixType matrixPropertyType, int shaderPropertyID);
        void SetGlobalBuffer(int nameID, global::UnityEngine.ComputeBuffer value);
        void SetGlobalBuffer(int nameID, global::UnityEngine.GraphicsBuffer value);
        void SetGlobalBuffer(string name, global::UnityEngine.ComputeBuffer value);
        void SetGlobalBuffer(string name, global::UnityEngine.GraphicsBuffer value);
        void SetGlobalColor(int nameID, global::UnityEngine.Color value);
        void SetGlobalColor(string name, global::UnityEngine.Color value);
        void SetGlobalConstantBuffer(global::UnityEngine.ComputeBuffer buffer, int nameID, int offset, int size);
        void SetGlobalConstantBuffer(global::UnityEngine.ComputeBuffer buffer, string name, int offset, int size);
        void SetGlobalConstantBuffer(global::UnityEngine.GraphicsBuffer buffer, int nameID, int offset, int size);
        void SetGlobalConstantBuffer(global::UnityEngine.GraphicsBuffer buffer, string name, int offset, int size);
        void SetGlobalDepthBias(float bias, float slopeBias);
        void SetGlobalFloatArray(int nameID, global::System.Collections.Generic.List<float> values);
        void SetGlobalFloatArray(int nameID, float[] values);
        void SetGlobalFloatArray(string propertyName, global::System.Collections.Generic.List<float> values);
        void SetGlobalFloatArray(string propertyName, float[] values);
        void SetGlobalFloat(int nameID, float value);
        void SetGlobalFloat(string name, float value);
        void SetGlobalInt(int nameID, int value);
        void SetGlobalInt(string name, int value);
        void SetGlobalInteger(int nameID, int value);
        void SetGlobalInteger(string name, int value);
        void SetGlobalMatrixArray(int nameID, global::System.Collections.Generic.List<global::UnityEngine.Matrix4x4> values);
        void SetGlobalMatrixArray(int nameID, global::UnityEngine.Matrix4x4[] values);
        void SetGlobalMatrixArray(string propertyName, global::System.Collections.Generic.List<global::UnityEngine.Matrix4x4> values);
        void SetGlobalMatrixArray(string propertyName, global::UnityEngine.Matrix4x4[] values);
        void SetGlobalMatrix(int nameID, global::UnityEngine.Matrix4x4 value);
        void SetGlobalMatrix(string name, global::UnityEngine.Matrix4x4 value);
        void SetGlobalTexture(int nameID, global::UnityEngine.Rendering.RenderGraphModule.TextureHandle value);
        void SetGlobalTexture(int nameID, global::UnityEngine.Rendering.RenderGraphModule.TextureHandle value, global::UnityEngine.Rendering.RenderTextureSubElement element);
        void SetGlobalTexture(string name, global::UnityEngine.Rendering.RenderGraphModule.TextureHandle value);
        void SetGlobalTexture(string name, global::UnityEngine.Rendering.RenderGraphModule.TextureHandle value, global::UnityEngine.Rendering.RenderTextureSubElement element);
        void SetGlobalVectorArray(int nameID, global::System.Collections.Generic.List<global::UnityEngine.Vector4> values);
        void SetGlobalVectorArray(int nameID, global::UnityEngine.Vector4[] values);
        void SetGlobalVectorArray(string propertyName, global::System.Collections.Generic.List<global::UnityEngine.Vector4> values);
        void SetGlobalVectorArray(string propertyName, global::UnityEngine.Vector4[] values);
        void SetGlobalVector(int nameID, global::UnityEngine.Vector4 value);
        void SetGlobalVector(string name, global::UnityEngine.Vector4 value);
        void SetInvertCulling(bool invertCulling);
        void SetKeyword(global::UnityEngine.ComputeShader computeShader, in global::UnityEngine.Rendering.LocalKeyword keyword, bool value);
        void SetKeyword(global::UnityEngine.Material material, in global::UnityEngine.Rendering.LocalKeyword keyword, bool value);
        void SetKeyword(in global::UnityEngine.Rendering.GlobalKeyword keyword, bool value);
        void SetLateLatchProjectionMatrices(global::UnityEngine.Matrix4x4[] projectionMat);
        void SetShadowSamplingMode(global::UnityEngine.Rendering.RenderTargetIdentifier shadowmap, global::UnityEngine.Rendering.ShadowSamplingMode mode);
        void SetSinglePassStereo(global::UnityEngine.Rendering.SinglePassStereoMode mode);
        void SetViewProjectionMatrices(global::UnityEngine.Matrix4x4 view, global::UnityEngine.Matrix4x4 proj);
        void SetViewport(global::UnityEngine.Rect pixelRect);
        void SetupCameraProperties(global::UnityEngine.Camera camera);
        void UnmarkLateLatchMatrix(global::UnityEngine.Rendering.CameraLateLatchMatrixType matrixPropertyType);
    }
}
