namespace UnityEngine.Rendering.RadeonRays
{
    internal sealed class Scan
    {
        private readonly ComputeShader m_BlockReducePart;
        private readonly ComputeShader m_BlockScan;
        private readonly int m_ReduceKernel;
        private readonly int m_ScanKernel;

        public Scan(ComputeShader blockReducePart, ComputeShader blockScan)
        {
            m_BlockReducePart = blockReducePart;
            m_BlockScan = blockScan;
            m_ReduceKernel = m_BlockReducePart != null ? m_BlockReducePart.FindKernel("BlockReducePart") : -1;
            m_ScanKernel = m_BlockScan != null ? m_BlockScan.FindKernel("BlockScanAdd") : -1;
        }

        public void Execute(CommandBuffer cmd, GraphicsBuffer data, GraphicsBuffer partSums, int count)
        {
            if (cmd == null || m_BlockReducePart == null || m_BlockScan == null || count <= 0)
                return;

            int groups = (count + 255) / 256;
            cmd.SetComputeIntParam(m_BlockReducePart, SID.g_num_keys, count);
            cmd.SetComputeBufferParam(m_BlockReducePart, m_ReduceKernel, SID.g_keys, data);
            cmd.SetComputeBufferParam(m_BlockReducePart, m_ReduceKernel, SID.g_part_sums, partSums);
            cmd.DispatchCompute(m_BlockReducePart, m_ReduceKernel, groups, 1, 1);

            cmd.DisableKeyword(m_BlockScan, new LocalKeyword(m_BlockScan, "ADD_PART_SUM"));
            cmd.SetComputeIntParam(m_BlockScan, SID.g_num_keys, groups);
            cmd.SetComputeBufferParam(m_BlockScan, m_ScanKernel, SID.g_keys, partSums);
            // Bind `data` (read-only unused under !ADD_PART_SUM) instead of `partSums` to avoid wgpu RW+RO aliasing.
            cmd.SetComputeBufferParam(m_BlockScan, m_ScanKernel, SID.g_part_sums, data);
            cmd.DispatchCompute(m_BlockScan, m_ScanKernel, 1, 1, 1);

            cmd.EnableKeyword(m_BlockScan, new LocalKeyword(m_BlockScan, "ADD_PART_SUM"));
            cmd.SetComputeIntParam(m_BlockScan, SID.g_num_keys, count);
            cmd.SetComputeBufferParam(m_BlockScan, m_ScanKernel, SID.g_keys, data);
            cmd.SetComputeBufferParam(m_BlockScan, m_ScanKernel, SID.g_part_sums, partSums);
            cmd.DispatchCompute(m_BlockScan, m_ScanKernel, groups, 1, 1);
        }
    }
}
