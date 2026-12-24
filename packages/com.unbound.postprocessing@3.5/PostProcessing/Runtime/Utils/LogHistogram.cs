namespace UnityEngine.Rendering.PostProcessing
{
    sealed class LogHistogram
    {
        public const int rangeMin = -9;
        public const int rangeMax = 9;
        const int k_Bins = 128;

        public ComputeBuffer data { get; private set; }

        public void Generate(PostProcessRenderContext context)
        {
            if (!SystemInfo.supportsComputeShaders || context.resources == null || context.resources.computeShaders == null || context.resources.computeShaders.exposureHistogram == null)
                return;

            if (data == null)
                data = new ComputeBuffer(k_Bins, sizeof(uint));

            var scaleOffsetRes = GetHistogramScaleOffsetRes(context);
            var compute = context.resources.computeShaders.exposureHistogram;
            var cmd = context.command;
            cmd.BeginSample("LogHistogram");

            int kernel = compute.FindKernel("KEyeHistogramClear");
            cmd.SetComputeBufferParam(compute, kernel, "_HistogramBuffer", data);
            cmd.DispatchCompute(compute, kernel, Mathf.CeilToInt(k_Bins / 16f), 1, 1);

            kernel = compute.FindKernel("KEyeHistogram");
            cmd.SetComputeBufferParam(compute, kernel, "_HistogramBuffer", data);
            cmd.SetComputeTextureParam(compute, kernel, "_Source", context.source);
            cmd.SetComputeVectorParam(compute, "_ScaleOffsetRes", scaleOffsetRes);
            cmd.DispatchCompute(
                compute,
                kernel,
                Mathf.CeilToInt(scaleOffsetRes.z / 2f / 16f),
                Mathf.CeilToInt(scaleOffsetRes.w / 2f / 16f),
                1
            );

            cmd.EndSample("LogHistogram");
        }

        public Vector4 GetHistogramScaleOffsetRes(PostProcessRenderContext context)
        {
            float diff = rangeMax - rangeMin;
            float scale = 1f / diff;
            float offset = -rangeMin * scale;
            return new Vector4(scale, offset, context.width, context.height);
        }

        public void Release()
        {
            if (data != null)
                data.Release();
            data = null;
        }
    }
}
