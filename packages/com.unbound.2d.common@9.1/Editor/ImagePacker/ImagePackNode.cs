using System;
using UnityEngine;

namespace UnityEditor.U2D.Common
{
    /// <summary>
    /// Lazy-split 2D binary tree rectangle packer using minimum squared leftover
    /// distance for both leaf selection and H/V split orientation.
    /// Uses a flat struct pool and iterative traversal stack for zero per-insert allocations.
    /// </summary>
    internal class ImagePackNode
    {
        private const byte k_SplitNone = 0;
        private const byte k_SplitHorizontal = 1;
        private const byte k_SplitVertical = 2;

        private struct Node
        {
            public int x;
            public int y;
            public int width;
            public int height;
            public int placedWidth;
            public int placedHeight;
            public int child0;
            public int child1;
        }

        private Node[] m_Nodes;
        private int m_NodeCount;
        private int[] m_Stack;

        public RectInt rect;

        public ImagePackNode()
            : this(default, 32)
        {
        }

        public ImagePackNode(RectInt bounds, int initialCapacity = 32)
        {
            rect = bounds;
            int cap = Math.Max(8, initialCapacity);
            m_Nodes = new Node[cap];
            m_Stack = new int[Math.Max(32, cap)];
            m_NodeCount = 0;
            if (bounds.width > 0 && bounds.height > 0)
            {
                m_Nodes[0] = new Node
                {
                    x = bounds.x,
                    y = bounds.y,
                    width = bounds.width,
                    height = bounds.height,
                    child0 = -1,
                    child1 = -1,
                };
                m_NodeCount = 1;
            }
        }

        public void Reset(RectInt bounds)
        {
            rect = bounds;
            m_NodeCount = 0;
            if (bounds.width > 0 && bounds.height > 0)
            {
                m_Nodes[0] = new Node
                {
                    x = bounds.x,
                    y = bounds.y,
                    width = bounds.width,
                    height = bounds.height,
                    child0 = -1,
                    child1 = -1,
                };
                m_NodeCount = 1;
            }
        }

        public bool Insert(int width, int height, out RectInt placed)
        {
            if (m_NodeCount == 0 || width <= 0 || height <= 0)
            {
                placed = default;
                return false;
            }

            long bestScore = long.MaxValue;
            int bestNodeIndex = -1;
            byte bestSplit = k_SplitNone;
            int bestChildIndex = 0;

            int stackTop = 0;
            m_Stack[stackTop++] = 0;

            while (stackTop > 0)
            {
                int idx = m_Stack[--stackTop];
                ref Node node = ref m_Nodes[idx];
                if (width > node.width || height > node.height)
                    continue;

                if (node.placedWidth == 0)
                {
                    long dw = (long)node.width - width;
                    long dh = (long)node.height - height;
                    long score = dw * dw + dh * dh;
                    if (score < bestScore)
                    {
                        bestScore = score;
                        bestNodeIndex = idx;
                        bestSplit = k_SplitNone;
                        bestChildIndex = 0;
                    }
                    continue;
                }

                if (node.child0 < 0)
                {
                    int remW = node.width - node.placedWidth;
                    int remH = node.height - node.placedHeight;
                    bool canRight = width <= remW && height <= node.height;
                    bool canTop = width <= node.width && height <= remH;
                    if (!canRight && !canTop)
                        continue;

                    byte split;
                    int childIdx;
                    if (canRight && canTop)
                    {
                        long rdw = (long)remW - width;
                        long rdh = (long)node.height - height;
                        long tdw = (long)node.width - width;
                        long tdh = (long)remH - height;
                        long scoreH = rdw * rdw + rdh * rdh;
                        long scoreV = tdw * tdw + tdh * tdh;
                        if (scoreH < scoreV)
                        {
                            split = k_SplitHorizontal;
                            childIdx = height <= node.placedHeight ? 0 : 1;
                        }
                        else
                        {
                            split = k_SplitVertical;
                            childIdx = width <= node.placedWidth ? 0 : 1;
                        }
                    }
                    else if (canRight)
                    {
                        // Only the right region fits: split vertically so the right child retains full height.
                        split = k_SplitVertical;
                        childIdx = 1;
                    }
                    else
                    {
                        // Only the top region fits: split horizontally so the top child retains full width.
                        split = k_SplitHorizontal;
                        childIdx = 1;
                    }

                    int cw, ch;
                    if (split == k_SplitHorizontal)
                    {
                        if (childIdx == 0)
                        {
                            cw = remW;
                            ch = node.placedHeight;
                        }
                        else
                        {
                            cw = node.width;
                            ch = remH;
                        }
                    }
                    else
                    {
                        if (childIdx == 0)
                        {
                            cw = node.placedWidth;
                            ch = remH;
                        }
                        else
                        {
                            cw = remW;
                            ch = node.height;
                        }
                    }

                    long dw = (long)cw - width;
                    long dh = (long)ch - height;
                    long score = dw * dw + dh * dh;
                    if (score < bestScore)
                    {
                        bestScore = score;
                        bestNodeIndex = idx;
                        bestSplit = split;
                        bestChildIndex = childIdx;
                    }
                    continue;
                }

                // Push child1 first so child0 is visited before child1 (deterministic order).
                if (stackTop + 2 > m_Stack.Length)
                    Array.Resize(ref m_Stack, m_Stack.Length * 2);
                m_Stack[stackTop++] = node.child1;
                m_Stack[stackTop++] = node.child0;
            }

            if (bestNodeIndex < 0)
            {
                placed = default;
                return false;
            }

            if (bestSplit == k_SplitNone)
            {
                ref Node target = ref m_Nodes[bestNodeIndex];
                target.placedWidth = width;
                target.placedHeight = height;
                placed = new RectInt(target.x, target.y, width, height);
                return true;
            }

            if (m_NodeCount + 2 > m_Nodes.Length)
                Array.Resize(ref m_Nodes, m_Nodes.Length * 2);

            int c0Idx = m_NodeCount++;
            int c1Idx = m_NodeCount++;

            ref Node parent = ref m_Nodes[bestNodeIndex];
            parent.child0 = c0Idx;
            parent.child1 = c1Idx;

            int px = parent.x;
            int py = parent.y;
            int pw = parent.width;
            int ph = parent.height;
            int rw = parent.placedWidth;
            int rh = parent.placedHeight;

            if (bestSplit == k_SplitHorizontal)
            {
                m_Nodes[c0Idx] = new Node
                {
                    x = px + rw,
                    y = py,
                    width = pw - rw,
                    height = rh,
                    child0 = -1,
                    child1 = -1,
                };
                m_Nodes[c1Idx] = new Node
                {
                    x = px,
                    y = py + rh,
                    width = pw,
                    height = ph - rh,
                    child0 = -1,
                    child1 = -1,
                };
            }
            else
            {
                m_Nodes[c0Idx] = new Node
                {
                    x = px,
                    y = py + rh,
                    width = rw,
                    height = ph - rh,
                    child0 = -1,
                    child1 = -1,
                };
                m_Nodes[c1Idx] = new Node
                {
                    x = px + rw,
                    y = py,
                    width = pw - rw,
                    height = ph,
                    child0 = -1,
                    child1 = -1,
                };
            }

            int targetIdx = bestChildIndex == 0 ? c0Idx : c1Idx;
            ref Node placedNode = ref m_Nodes[targetIdx];
            placedNode.placedWidth = width;
            placedNode.placedHeight = height;
            placed = new RectInt(placedNode.x, placedNode.y, width, height);
            return true;
        }
    }
}
