using System;

namespace UnityEngine.Rendering.PostProcessing
{
    [Serializable]
    public sealed class HistogramMonitor : Monitor
    {
        public enum Channel
        {
            Red = 0,
            Green = 1,
            Blue = 2,
            Master = 3
        }

        public int width = 512;
        public int height = 256;
        public Channel channel = Channel.Master;

        ComputeBuffer m_Data;
        const int k_NumBins = 256;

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
                && context.resources.computeShaders.gammaHistogram != null
                && context.resources.shaders != null
                && context.resources.shaders.gammaHistogram != null;
        }

        internal override void Render(PostProcessRenderContext context)
        {
            CheckOutput(width, height);
            if (m_Data == null)
                m_Data = new ComputeBuffer(k_NumBins, sizeof(uint));

            var compute = context.resources.computeShaders.gammaHistogram;
            var cmd = context.command;
            cmd.BeginSample("GammaHistogram");

            int kernel = compute.FindKernel("KHistogramClear");
            cmd.SetComputeBufferParam(compute, kernel, "_HistogramBuffer", m_Data);
            cmd.DispatchCompute(compute, kernel, Mathf.CeilToInt(k_NumBins / 16f), 1, 1);

            kernel = compute.FindKernel("KHistogramGather");
            var parameters = new Vector4(context.width / 2, context.height / 2, RuntimeUtilities.isLinearColorSpace ? 1 : 0, (int)channel);
            cmd.SetComputeVectorParam(compute, "_Params", parameters);
            cmd.SetComputeTextureParam(compute, kernel, "_Source", ShaderIDs.HalfResFinalCopy);
            cmd.SetComputeBufferParam(compute, kernel, "_HistogramBuffer", m_Data);
            cmd.DispatchCompute(compute, kernel, Mathf.CeilToInt(parameters.x / 16f), Mathf.CeilToInt(parameters.y / 16f), 1);

            var sheet = context.propertySheets.Get(context.resources.shaders.gammaHistogram);
            sheet.properties.SetVector(ShaderIDs.Params, new Vector4(width, height, 0f, 0f));
            sheet.properties.SetBuffer(ShaderIDs.HistogramBuffer, m_Data);
            cmd.BlitFullscreenTriangle(BuiltinRenderTextureType.None, output, sheet, 0);
            cmd.EndSample("GammaHistogram");
        }
    }
}
