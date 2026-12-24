using System;

namespace UnityEngine.Rendering.PostProcessing
{
    [Serializable]
    public sealed class VectorscopeMonitor : Monitor
    {
        public int size = 256;
        public float exposure = 0.12f;

        ComputeBuffer m_Data;

        internal override void OnDisable()
        {
            base.OnDisable();
            if (m_Data != null)
                m_Data.Release();
            m_Data = null;
        }

        internal override bool NeedsHalfRes()
        {
            return true;
        }

        internal override bool ShaderResourcesAvailable(PostProcessRenderContext context)
        {
            return context.resources != null
                && context.resources.computeShaders != null
                && context.resources.computeShaders.vectorscope != null
                && context.resources.shaders != null
                && context.resources.shaders.vectorscope != null;
        }

        internal override void Render(PostProcessRenderContext context)
        {
            CheckOutput(size, size);
            int count = size * size;
            if (m_Data == null || m_Data.count != count)
            {
                if (m_Data != null)
                    m_Data.Release();
                m_Data = new ComputeBuffer(count, sizeof(uint));
            }

            var compute = context.resources.computeShaders.vectorscope;
            var cmd = context.command;
            cmd.BeginSample("Vectorscope");

            var parameters = new Vector4(context.width / 2, context.height / 2, size, RuntimeUtilities.isLinearColorSpace ? 1 : 0);
            int kernel = compute.FindKernel("KVectorscopeClear");
            cmd.SetComputeBufferParam(compute, kernel, "_VectorscopeBuffer", m_Data);
            cmd.SetComputeVectorParam(compute, "_Params", parameters);
            cmd.DispatchCompute(compute, kernel, Mathf.CeilToInt(size / 16f), Mathf.CeilToInt(size / 16f), 1);

            kernel = compute.FindKernel("KVectorscopeGather");
            cmd.SetComputeBufferParam(compute, kernel, "_VectorscopeBuffer", m_Data);
            cmd.SetComputeTextureParam(compute, kernel, "_Source", ShaderIDs.HalfResFinalCopy);
            cmd.SetComputeVectorParam(compute, "_Params", parameters);
            cmd.DispatchCompute(compute, kernel, Mathf.CeilToInt(parameters.x / 16f), Mathf.CeilToInt(parameters.y / 16f), 1);

            var sheet = context.propertySheets.Get(context.resources.shaders.vectorscope);
            sheet.properties.SetVector(ShaderIDs.Params, new Vector4(size, size, exposure, 0f));
            sheet.properties.SetBuffer(ShaderIDs.VectorscopeBuffer, m_Data);
            cmd.BlitFullscreenTriangle(BuiltinRenderTextureType.None, output, sheet, 0);
            cmd.EndSample("Vectorscope");
        }
    }
}
