using System;
using UnityEngine.Rendering.UnifiedRayTracing;

namespace UnityEngine.Rendering.RadeonRays
{
    /// <summary>
    /// Clean-room iterative BVH2 builder for top-level instance arrays.
    /// </summary>
    internal sealed class HlbvhTopLevelBuilder
    {
        private struct BuildTask
        {
            public int nodeIndex;
            public int start;
            public int count;
            public int depth;
        }

        private const int MaxBvhDepth = 48;

        private readonly ComputeShader m_BuildShader;
        private BuildTask[] m_TaskStack = new BuildTask[64];

        public HlbvhTopLevelBuilder(ComputeShader buildShader)
        {
            m_BuildShader = buildShader;
        }

        public int BuildTopLevelBvh(
            RRInstance[] instances,
            RRAabb[] instanceBounds,
            int instanceCount,
            ref RRBvhNode[] nodes)
        {
            if (instanceCount <= 0)
            {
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

            int maxNodes = Math.Max(1, instanceCount * 2);
            if (nodes == null || nodes.Length < maxNodes)
                nodes = new RRBvhNode[Utils.NextPowerOfTwo(maxNodes)];

            int nodeCount = 1;
            int stackTop = 0;
            m_TaskStack[stackTop++] = new BuildTask { nodeIndex = 0, start = 0, count = instanceCount, depth = 0 };

            while (stackTop > 0)
            {
                BuildTask task = m_TaskStack[--stackTop];
                RRAabb nodeAabb = RRAabb.Empty;
                RRAabb centroidAabb = RRAabb.Empty;
                int end = task.start + task.count;

                for (int i = task.start; i < end; i++)
                {
                    nodeAabb.Encapsulate(in instanceBounds[i]);
                    centroidAabb.Encapsulate(instanceBounds[i].Centroid);
                }

                if (task.count <= 2 || task.depth >= MaxBvhDepth)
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

                Vector3 extent = centroidAabb.max - centroidAabb.min;
                int axis = 0;
                if (extent.y > extent.x) axis = 1;
                if (extent.z > (axis == 0 ? extent.x : extent.y)) axis = 2;

                float splitPos = axis == 0
                    ? (centroidAabb.min.x + centroidAabb.max.x) * 0.5f
                    : (axis == 1 ? (centroidAabb.min.y + centroidAabb.max.y) * 0.5f : (centroidAabb.min.z + centroidAabb.max.z) * 0.5f);

                int left = task.start;
                int right = end - 1;
                while (left <= right)
                {
                    Vector3 c = instanceBounds[left].Centroid;
                    float v = axis == 0 ? c.x : (axis == 1 ? c.y : c.z);
                    if (v < splitPos)
                    {
                        left++;
                    }
                    else
                    {
                        (instances[left], instances[right]) = (instances[right], instances[left]);
                        (instanceBounds[left], instanceBounds[right]) = (instanceBounds[right], instanceBounds[left]);
                        right--;
                    }
                }

                int mid = left;
                if (mid == task.start || mid == end)
                    mid = task.start + (task.count >> 1);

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

            return nodeCount;
        }
    }
}
