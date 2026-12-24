using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace UnityEditor.U2D.Common
{
    internal struct FindTightRectJob : IJobParallelFor
    {
        [ReadOnly] public NativeArray<Color32> m_Buffers;
        [ReadOnly] public NativeArray<int> m_BufferOffsets;
        [ReadOnly] public NativeArray<int> m_Width;
        [ReadOnly] public NativeArray<int> m_Height;
        public NativeArray<RectInt> m_Output;

        public void Execute(int index)
        {
            int w = m_Width[index];
            int h = m_Height[index];
            int offset = m_BufferOffsets[index];

            if (!m_Buffers.IsCreated || w <= 0 || h <= 0 || offset < 0 ||
                (long)offset + (long)w * h > m_Buffers.Length)
            {
                m_Output[index] = new RectInt(0, 0, 0, 0);
                return;
            }

            int minX = w;
            int minY = h;
            int maxX = -1;
            int maxY = -1;

            for (int y = 0; y < h; y++)
            {
                long row = (long)offset + (long)y * w;
                for (int x = 0; x < w; x++)
                {
                    if (m_Buffers[(int)(row + x)].a != 0)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
            }

            if (maxX < minX || maxY < minY)
                m_Output[index] = new RectInt(0, 0, 0, 0);
            else
                m_Output[index] = new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
        }

        internal static RectInt FindTightRect(NativeArray<Color32> buffer, int width, int height)
        {
            if (!buffer.IsCreated || width <= 0 || height <= 0 || (long)width * height > buffer.Length)
                return new RectInt(0, 0, 0, 0);

            int minX = width;
            int minY = height;
            int maxX = -1;
            int maxY = -1;

            for (int y = 0; y < height; y++)
            {
                long row = (long)y * width;
                for (int x = 0; x < width; x++)
                {
                    if (buffer[(int)(row + x)].a != 0)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
            }

            if (maxX < minX || maxY < minY)
                return new RectInt(0, 0, 0, 0);
            return new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
        }
    }
}
