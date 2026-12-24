namespace UnityEngine.Rendering.RadeonRays
{
    /// <summary>
    /// Clean-room treelet restructuring dispatcher ensuring indirect arguments live in a dedicated buffer
    /// that is never bound as RWStructuredBuffer inside the indirectly-dispatched Restructure kernel.
    /// </summary>
    internal sealed class RestructureBvh
    {
        private readonly ComputeShader m_Shader;
        private readonly int m_InitPrimCountsKernel;
        private readonly int m_FindTreeletRootsKernel;
        private readonly int m_PrepareDispatchKernel;
        private readonly int m_RestructureKernel;

        public RestructureBvh(ComputeShader restructureShader)
        {
            m_Shader = restructureShader;
            if (m_Shader != null)
            {
                m_InitPrimCountsKernel = m_Shader.FindKernel("InitPrimitiveCounts");
                m_FindTreeletRootsKernel = m_Shader.FindKernel("FindTreeletRoots");
                m_PrepareDispatchKernel = m_Shader.FindKernel("PrepareTreeletsDispatchSize");
                m_RestructureKernel = m_Shader.FindKernel("Restructure");
            }
        }

        public void Execute(
            CommandBuffer cmd,
            GraphicsBuffer bvhNodes,
            GraphicsBuffer primCounts,
            GraphicsBuffer treeletRoots,
            GraphicsBuffer treeletCount,
            GraphicsBuffer indirectArgsBuffer,
            int nodeCount,
            bool topLevel)
        {
            if (cmd == null || m_Shader == null || nodeCount <= 0)
                return;

            var topKw = new LocalKeyword(m_Shader, "TOP_LEVEL");
            if (topLevel) cmd.EnableKeyword(m_Shader, topKw);
            else cmd.DisableKeyword(m_Shader, topKw);

            int groups = (nodeCount + 63) / 64;

            cmd.SetComputeIntParam(m_Shader, SID.g_num_keys, nodeCount);
            cmd.SetComputeBufferParam(m_Shader, m_InitPrimCountsKernel, SID.g_bvh_nodes, bvhNodes);
            cmd.SetComputeBufferParam(m_Shader, m_InitPrimCountsKernel, SID.g_prim_counts, primCounts);
            cmd.DispatchCompute(m_Shader, m_InitPrimCountsKernel, groups, 1, 1);

            cmd.SetComputeBufferParam(m_Shader, m_FindTreeletRootsKernel, SID.g_bvh_nodes, bvhNodes);
            cmd.SetComputeBufferParam(m_Shader, m_FindTreeletRootsKernel, SID.g_prim_counts, primCounts);
            cmd.SetComputeBufferParam(m_Shader, m_FindTreeletRootsKernel, SID.g_treelet_roots, treeletRoots);
            cmd.SetComputeBufferParam(m_Shader, m_FindTreeletRootsKernel, SID.g_treelet_count, treeletCount);
            cmd.DispatchCompute(m_Shader, m_FindTreeletRootsKernel, groups, 1, 1);

            cmd.SetComputeBufferParam(m_Shader, m_PrepareDispatchKernel, SID.g_treelet_count, treeletCount);
            cmd.SetComputeBufferParam(m_Shader, m_PrepareDispatchKernel, SID.g_indirect_args, indirectArgsBuffer);
            cmd.DispatchCompute(m_Shader, m_PrepareDispatchKernel, 1, 1, 1);

            // Restructure reads treelet_roots & treelet_count without binding indirectArgsBuffer as RWStructuredBuffer.
            cmd.SetComputeBufferParam(m_Shader, m_RestructureKernel, SID.g_bvh_nodes, bvhNodes);
            cmd.SetComputeBufferParam(m_Shader, m_RestructureKernel, SID.g_treelet_roots, treeletRoots);
            cmd.SetComputeBufferParam(m_Shader, m_RestructureKernel, SID.g_treelet_count, treeletCount);
            cmd.DispatchCompute(m_Shader, m_RestructureKernel, indirectArgsBuffer, 0u);
        }
    }
}
