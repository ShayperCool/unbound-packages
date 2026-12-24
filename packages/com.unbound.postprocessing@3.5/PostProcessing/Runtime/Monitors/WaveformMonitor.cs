using System;

namespace UnityEngine.Rendering.PostProcessing
{
    [Serializable]
    public sealed class WaveformMonitor : Monitor
    {
        public float exposure = 0.12f;
        public int height = 256;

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
                && context.resources.computeShaders.waveform != null
                && context.resources.shaders != null
                && context.resources.shaders.waveform != null;
        }

        internal override void Render(PostProcessRenderContext context)
        {
            float ratio = (context.width / 2f) / Mathf.Max(1f, context.height / 2f);
            int width = Mathf.Max(1, Mathf.FloorToInt(height * ratio));
            CheckOutput(width, height);

            int count = width * height;
            if (m_Data == null || m_Data.count != count)
            {
                if (m_Data != null)
                    m_Data.Release();
                m_Data = new ComputeBuffer(count, sizeof(uint) * 4);
            }

            var compute = context.resources.computeShaders.waveform;
            var cmd = context.command;
            cmd.BeginSample("Waveform");

            var parameters = new Vector4(width, height, RuntimeUtilities.isLinearColorSpace ? 1 : 0, 0f);
            int kernel = compute.FindKernel("KWaveformClear");
            cmd.SetComputeBufferParam(compute, kernel, "_WaveformBuffer", m_Data);
            cmd.SetComputeVectorParam(compute, "_Params", parameters);
            cmd.DispatchCompute(compute, kernel, Mathf.CeilToInt(width / 16f), Mathf.CeilToInt(height / 16f), 1);

            cmd.GetTemporaryRT(ShaderIDs.WaveformSource, width, height, 0, FilterMode.Bilinear, context.sourceFormat);
            cmd.BlitFullscreenTriangle(ShaderIDs.HalfResFinalCopy, ShaderIDs.WaveformSource);

            kernel = compute.FindKernel("KWaveformGather");
            cmd.SetComputeBufferParam(compute, kernel, "_WaveformBuffer", m_Data);
            cmd.SetComputeTextureParam(compute, kernel, "_Source", ShaderIDs.WaveformSource);
            cmd.SetComputeVectorParam(compute, "_Params", parameters);
            cmd.DispatchCompute(compute, kernel, width, Mathf.CeilToInt(height / 256f), 1);

            cmd.ReleaseTemporaryRT(ShaderIDs.WaveformSource);

            var sheet = context.propertySheets.Get(context.resources.shaders.waveform);
            sheet.properties.SetVector(ShaderIDs.Params, new Vector4(width, height, exposure, 0f));
            sheet.properties.SetBuffer(ShaderIDs.WaveformBuffer, m_Data);
            cmd.BlitFullscreenTriangle(BuiltinRenderTextureType.None, output, sheet, 0);
            cmd.EndSample("Waveform");
        }
    }
}
