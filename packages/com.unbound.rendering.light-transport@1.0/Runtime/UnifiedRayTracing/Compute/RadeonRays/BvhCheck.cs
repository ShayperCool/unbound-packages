namespace UnityEngine.Rendering.RadeonRays
{
    internal static class BvhCheck
    {
        public static bool Validate(RRBvhNode[] nodes, int nodeCount)
        {
            if (nodes == null || nodeCount <= 0 || nodeCount > nodes.Length)
                return false;

            for (int i = 0; i < nodeCount; i++)
            {
                RRBvhNode n = nodes[i];
                if (!n.IsLeaf)
                {
                    if (n.leftOrFirstPrim >= (uint)nodeCount || n.rightOrPrimCount >= (uint)nodeCount)
                        return false;
                }
            }
            return true;
        }
    }
}
