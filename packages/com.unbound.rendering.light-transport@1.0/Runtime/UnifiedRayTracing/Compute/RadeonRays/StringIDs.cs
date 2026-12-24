namespace UnityEngine.Rendering.RadeonRays
{
    internal static class SID
    {
        public static readonly int g_URT_TlasNodes = Shader.PropertyToID("g_URT_TlasNodes");
        public static readonly int g_URT_Instances = Shader.PropertyToID("g_URT_Instances");
        public static readonly int g_URT_BlasNodes = Shader.PropertyToID("g_URT_BlasNodes");
        public static readonly int g_URT_BlasVertices = Shader.PropertyToID("g_URT_BlasVertices");
        public static readonly int g_URT_BlasTriangles = Shader.PropertyToID("g_URT_BlasTriangles");
        public static readonly int g_URT_InstanceCount = Shader.PropertyToID("g_URT_InstanceCount");

        public static readonly int g_keys = Shader.PropertyToID("g_keys");
        public static readonly int g_values = Shader.PropertyToID("g_values");
        public static readonly int g_keys_out = Shader.PropertyToID("g_keys_out");
        public static readonly int g_values_out = Shader.PropertyToID("g_values_out");
        public static readonly int g_histograms = Shader.PropertyToID("g_histograms");
        public static readonly int g_part_sums = Shader.PropertyToID("g_part_sums");
        public static readonly int g_num_keys = Shader.PropertyToID("g_num_keys");
        public static readonly int g_bit_shift = Shader.PropertyToID("g_bit_shift");
        public static readonly int g_bvh_nodes = Shader.PropertyToID("g_bvh_nodes");
        public static readonly int g_scene_aabb = Shader.PropertyToID("g_scene_aabb");
        public static readonly int g_prim_counts = Shader.PropertyToID("g_prim_counts");
        public static readonly int g_treelet_roots = Shader.PropertyToID("g_treelet_roots");
        public static readonly int g_treelet_count = Shader.PropertyToID("g_treelet_count");
        public static readonly int g_indirect_args = Shader.PropertyToID("g_indirect_args");
    }
}
