using System;
using UnityEngine.Rendering.UnifiedRayTracing;

namespace UnityEngine.Rendering.RadeonRays
{
    /// <summary>
    /// Clean-room iterative binned-SAH BVH2 builder for bottom-level triangle meshes.
    /// </summary>
    internal sealed class HlbvhBuilder
    {
        private struct BuildTask
        {
            public int nodeIndex;
            public int start;
            public int count;
            public int depth;
        }

        private const int BinCount = 8;
        private const int MaxBvhDepth = 48;

        private readonly ComputeShader m_BuildShader;
        private BuildTask[] m_TaskStack = new BuildTask[128];
        private RRAabb[] m_BinBounds = new RRAabb[BinCount];
        private int[] m_BinCounts = new int[BinCount];
        private RRAabb[] m_RightBounds = new RRAabb[BinCount];
        private int[] m_RightCounts = new int[BinCount];

        // Pooled scratch buffers to eliminate per-build GC allocations.
        private RRAabb[] m_TriBoundsScratch = Array.Empty<RRAabb>();
        private Vector3[] m_TriCentroidsScratch = Array.Empty<Vector3>();

        public HlbvhBuilder(ComputeShader buildShader)
        {
            m_BuildShader = buildShader;
        }

        public int BuildTriangleBvh(
            Vector3[] vertices,
            RRTriangleIndices[] triangles,
            int triangleCount,
            ref RRBvhNode[] nodes,
            out RRAabb rootBounds)
        {
            // Filter out triangles with out-of-range or non-finite (NaN/Infinity) vertices so
            // invalid geometry can never poison AABBs or produce false NaN hits.
            int validCount = 0;
            if (triangleCount > 0 && vertices != null && triangles != null)
            {
                if (m_TriBoundsScratch.Length < triangleCount)
                {
                    int newCap = Utils.NextPowerOfTwo(triangleCount);
                    m_TriBoundsScratch = new RRAabb[newCap];
                    m_TriCentroidsScratch = new Vector3[newCap];
                }

                uint vertLen = (uint)vertices.Length;
                for (int i = 0; i < triangleCount; i++)
                {
                    RRTriangleIndices t = triangles[i];
                    if (t.i0 >= vertLen || t.i1 >= vertLen || t.i2 >= vertLen)
                        continue;

                    Vector3 v0 = vertices[t.i0];
                    Vector3 v1 = vertices[t.i1];
                    Vector3 v2 = vertices[t.i2];
                    if (!Utils.IsFinite(v0) || !Utils.IsFinite(v1) || !Utils.IsFinite(v2))
                        continue;

                    RRAabb b = RRAabb.Empty;
                    b.Encapsulate(v0);
                    b.Encapsulate(v1);
                    b.Encapsulate(v2);

                    if (validCount != i)
                        triangles[validCount] = t;
                    m_TriBoundsScratch[validCount] = b;
                    m_TriCentroidsScratch[validCount] = b.Centroid;
                    validCount++;
                }
            }

            if (validCount <= 0)
            {
                rootBounds = RRAabb.Empty;
                if (nodes == null || nodes.Length < 1)
                    nodes = new RRBvhNode[1];
                nodes[0] = new RRBvhNode
                {
                    aabbMin = Vector3.zero,
                    leftOrFirstPrim = 0u,
                    aabbMax = Vector3.zero,
                    rightOrPrimCount = Common.LeafFlag
                };
                return 1;
            }

            int maxNodes = Math.Max(1, validCount * 2);
            if (nodes == null || nodes.Length < maxNodes)
                nodes = new RRBvhNode[Utils.NextPowerOfTwo(maxNodes)];

            int nodeCount = 1;
            int stackTop = 0;
            m_TaskStack[stackTop++] = new BuildTask { nodeIndex = 0, start = 0, count = validCount, depth = 0 };

            while (stackTop > 0)
            {
                BuildTask task = m_TaskStack[--stackTop];
                RRAabb nodeAabb = RRAabb.Empty;
                RRAabb centroidAabb = RRAabb.Empty;
                int end = task.start + task.count;

                for (int i = task.start; i < end; i++)
                {
                    nodeAabb.Encapsulate(in m_TriBoundsScratch[i]);
                    centroidAabb.Encapsulate(m_TriCentroidsScratch[i]);
                }

                if (task.count <= Common.MaxLeafPrimitives || task.depth >= MaxBvhDepth)
                {
                    nodes[task.nodeIndex] = new RRBvhNode
                    {
                        aabbMin = nodeAabb.min,
                        leftOrFirstPrim = (uint)task.start,
                        aabbMax = nodeAabb.max,
                        rightOrPrimCount = ((uint)task.count) | Common.LeafFlag
                    };
                    continue;
                }

                Vector3 cExtent = centroidAabb.max - centroidAabb.min;
                int bestAxis = -1;
                float bestSplitPos = 0f;
                float bestCost = float.PositiveInfinity;

                for (int axis = 0; axis < 3; axis++)
                {
                    float extent = axis == 0 ? cExtent.x : (axis == 1 ? cExtent.y : cExtent.z);
                    if (extent < 1e-6f)
                        continue;

                    float cMin = axis == 0 ? centroidAabb.min.x : (axis == 1 ? centroidAabb.min.y : centroidAabb.min.z);
                    float scale = BinCount / extent;

                    for (int b = 0; b < BinCount; b++)
                    {
                        m_BinBounds[b] = RRAabb.Empty;
                        m_BinCounts[b] = 0;
                    }

                    for (int i = task.start; i < end; i++)
                    {
                        Vector3 c = m_TriCentroidsScratch[i];
                        float v = axis == 0 ? c.x : (axis == 1 ? c.y : c.z);
                        int binIdx = (int)((v - cMin) * scale);
                        if (binIdx < 0) binIdx = 0;
                        else if (binIdx >= BinCount) binIdx = BinCount - 1;
                        m_BinCounts[binIdx]++;
                        m_BinBounds[binIdx].Encapsulate(in m_TriBoundsScratch[i]);
                    }

                    RRAabb rightAcc = RRAabb.Empty;
                    int rightCount = 0;
                    for (int b = BinCount - 1; b > 0; b--)
                    {
                        rightAcc.Encapsulate(in m_BinBounds[b]);
                        rightCount += m_BinCounts[b];
                        m_RightBounds[b - 1] = rightAcc;
                        m_RightCounts[b - 1] = rightCount;
                    }

                    RRAabb leftAcc = RRAabb.Empty;
                    int leftCount = 0;
                    for (int b = 0; b < BinCount - 1; b++)
                    {
                        leftAcc.Encapsulate(in m_BinBounds[b]);
                        leftCount += m_BinCounts[b];
                        int rc = m_RightCounts[b];
                        if (leftCount == 0 || rc == 0)
                            continue;

                        float cost = leftCount * leftAcc.SurfaceArea + rc * m_RightBounds[b].SurfaceArea;
                        if (cost < bestCost)
                        {
                            bestCost = cost;
                            bestAxis = axis;
                            bestSplitPos = cMin + (b + 1) * (extent / BinCount);
                        }
                    }
                }

                int mid;
                if (bestAxis < 0)
                {
                    mid = task.start + (task.count >> 1);
                }
                else
                {
                    int left = task.start;
                    int right = end - 1;
                    while (left <= right)
                    {
                        Vector3 c = m_TriCentroidsScratch[left];
                        float v = bestAxis == 0 ? c.x : (bestAxis == 1 ? c.y : c.z);
                        if (v < bestSplitPos)
                        {
                            left++;
                        }
                        else
                        {
                            (triangles[left], triangles[right]) = (triangles[right], triangles[left]);
                            (m_TriBoundsScratch[left], m_TriBoundsScratch[right]) = (m_TriBoundsScratch[right], m_TriBoundsScratch[left]);
                            (m_TriCentroidsScratch[left], m_TriCentroidsScratch[right]) = (m_TriCentroidsScratch[right], m_TriCentroidsScratch[left]);
                            right--;
                        }
                    }

                    mid = left;
                    if (mid == task.start || mid == end)
                        mid = task.start + (task.count >> 1);
                }

                int leftChild = nodeCount++;
                int rightChild = nodeCount++;
                nodes[task.nodeIndex] = new RRBvhNode
                {
                    aabbMin = nodeAabb.min,
                    leftOrFirstPrim = (uint)leftChild,
                    aabbMax = nodeAabb.max,
                    rightOrPrimCount = (uint)rightChild
                };

                if (stackTop + 2 > m_TaskStack.Length)
                    Array.Resize(ref m_TaskStack, m_TaskStack.Length * 2);

                int nextDepth = task.depth + 1;
                m_TaskStack[stackTop++] = new BuildTask { nodeIndex = rightChild, start = mid, count = end - mid, depth = nextDepth };
                m_TaskStack[stackTop++] = new BuildTask { nodeIndex = leftChild, start = task.start, count = mid - task.start, depth = nextDepth };
            }

            rootBounds = new RRAabb { min = nodes[0].aabbMin, max = nodes[0].aabbMax };
            return nodeCount;
        }
    }
}
