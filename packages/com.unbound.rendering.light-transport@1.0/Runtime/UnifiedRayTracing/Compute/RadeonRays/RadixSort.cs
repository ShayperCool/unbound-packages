namespace UnityEngine.Rendering.RadeonRays
{
    internal sealed class RadixSort
    {
        private readonly ComputeShader m_BitHistogram;
        private readonly ComputeShader m_Scatter;
        private readonly Scan m_Scan;
        private readonly int m_HistogramKernel;
        private readonly int m_ScatterKernel;

        public RadixSort(ComputeShader bitHistogram, ComputeShader blockReducePart, ComputeShader blockScan, ComputeShader scatter)
        {
            m_BitHistogram = bitHistogram;
            m_Scatter = scatter;
            m_Scan = new Scan(blockReducePart, blockScan);
            m_HistogramKernel = m_BitHistogram != null ? m_BitHistogram.FindKernel("BitHistogram") : -1;
            m_ScatterKernel = m_Scatter != null ? m_Scatter.FindKernel("Scatter") : -1;
        }

        public void Sort(
            CommandBuffer cmd,
            GraphicsBuffer keysA,
            GraphicsBuffer valuesA,
            GraphicsBuffer keysB,
            GraphicsBuffer valuesB,
            GraphicsBuffer histograms,
            GraphicsBuffer partSums,
            int count)
        {
            if (cmd == null || m_BitHistogram == null || m_Scatter == null || count <= 1)
                return;

            int groups = (count + 255) / 256;
            GraphicsBuffer inKeys = keysA;
            GraphicsBuffer inVals = valuesA;
            GraphicsBuffer outKeys = keysB;
            GraphicsBuffer outVals = valuesB;

            for (int shift = 0; shift < 32; shift += 4)
            {
                cmd.SetComputeIntParam(m_BitHistogram, SID.g_num_keys, count);
                cmd.SetComputeIntParam(m_BitHistogram, SID.g_bit_shift, shift);
                cmd.SetComputeBufferParam(m_BitHistogram, m_HistogramKernel, SID.g_keys, inKeys);
                cmd.SetComputeBufferParam(m_BitHistogram, m_HistogramKernel, SID.g_histograms, histograms);
                cmd.DispatchCompute(m_BitHistogram, m_HistogramKernel, groups, 1, 1);

                m_Scan.Execute(cmd, histograms, partSums, groups * 16);

                cmd.SetComputeIntParam(m_Scatter, SID.g_num_keys, count);
                cmd.SetComputeIntParam(m_Scatter, SID.g_bit_shift, shift);
                cmd.SetComputeBufferParam(m_Scatter, m_ScatterKernel, SID.g_keys, inKeys);
                cmd.SetComputeBufferParam(m_Scatter, m_ScatterKernel, SID.g_values, inVals);
                cmd.SetComputeBufferParam(m_Scatter, m_ScatterKernel, SID.g_histograms, histograms);
                cmd.SetComputeBufferParam(m_Scatter, m_ScatterKernel, SID.g_keys_out, outKeys);
                cmd.SetComputeBufferParam(m_Scatter, m_ScatterKernel, SID.g_values_out, outVals);
                cmd.DispatchCompute(m_Scatter, m_ScatterKernel, groups, 1, 1);

                (inKeys, outKeys) = (outKeys, inKeys);
                (inVals, outVals) = (outVals, inVals);
            }
        }
    }
}
