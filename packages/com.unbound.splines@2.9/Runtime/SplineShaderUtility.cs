using System;
using System.Runtime.InteropServices;
using Unity.Mathematics;

namespace UnityEngine.Splines
{
    public struct SplineComputeBufferScope<T> : IDisposable where T : ISpline
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct GpuBezierKnot
        {
            public float3 Position;
            public float3 TangentIn;
            public float3 TangentOut;
            public float3x3 Rotation;
        }

        private T m_Spline;
        private int m_KnotCount;
        private ComputeBuffer m_CurveBuffer;
        private ComputeBuffer m_LengthBuffer;
        private ComputeShader m_Shader;
        private string m_InfoParam;
        private string m_CurveParam;
        private string m_LengthParam;
        private int m_Kernel;

        public ComputeBuffer Curves => m_CurveBuffer;
        public ComputeBuffer CurveLengths => m_LengthBuffer;

        public Vector4 Info => new Vector4(
            m_Spline != null ? m_Spline.Count : 0,
            m_Spline != null && m_Spline.Closed ? 1f : 0f,
            m_Spline != null ? m_Spline.GetLength() : 0f,
            0f);

        public SplineComputeBufferScope(T spline)
        {
            m_Spline = spline;
            m_KnotCount = spline != null ? spline.Count : 0;
            m_CurveBuffer = null;
            m_LengthBuffer = null;
            m_Shader = null;
            m_InfoParam = null;
            m_CurveParam = null;
            m_LengthParam = null;
            m_Kernel = 0;

            Upload();
        }

        public void Bind(ComputeShader shader, int kernel, string info, string curves, string lengths)
        {
            if (shader == null)
                throw new ArgumentNullException(nameof(shader));
            if (string.IsNullOrEmpty(info))
                throw new ArgumentNullException(nameof(info));
            if (string.IsNullOrEmpty(curves))
                throw new ArgumentNullException(nameof(curves));
            if (string.IsNullOrEmpty(lengths))
                throw new ArgumentNullException(nameof(lengths));

            m_Shader = shader;
            m_Kernel = kernel;
            m_InfoParam = info;
            m_CurveParam = curves;
            m_LengthParam = lengths;

            m_Shader.SetVector(m_InfoParam, Info);
            if (m_CurveBuffer != null)
                m_Shader.SetBuffer(m_Kernel, m_CurveParam, m_CurveBuffer);
            if (m_LengthBuffer != null)
                m_Shader.SetBuffer(m_Kernel, m_LengthParam, m_LengthBuffer);
        }

        public void Upload()
        {
            int count = m_Spline != null ? m_Spline.Count : 0;
            if (count != m_KnotCount || m_CurveBuffer == null || m_LengthBuffer == null)
            {
                m_CurveBuffer?.Dispose();
                m_LengthBuffer?.Dispose();

                m_KnotCount = count;
                int bufCount = math.max(1, count);
                m_CurveBuffer = new ComputeBuffer(bufCount, Marshal.SizeOf<GpuBezierKnot>());
                m_LengthBuffer = new ComputeBuffer(bufCount, sizeof(float));
            }

            if (count > 0)
            {
                var gpuKnots = new GpuBezierKnot[count];
                var lengths = new float[count];
                for (int i = 0; i < count; i++)
                {
                    BezierKnot k = m_Spline[i];
                    gpuKnots[i] = new GpuBezierKnot
                    {
                        Position = k.Position,
                        TangentIn = k.TangentIn,
                        TangentOut = k.TangentOut,
                        Rotation = new float3x3(k.Rotation)
                    };
                    lengths[i] = m_Spline.GetCurveLength(i);
                }
                m_CurveBuffer.SetData(gpuKnots);
                m_LengthBuffer.SetData(lengths);
            }

            if (m_Shader != null)
            {
                m_Shader.SetVector(m_InfoParam, Info);
                m_Shader.SetBuffer(m_Kernel, m_CurveParam, m_CurveBuffer);
                m_Shader.SetBuffer(m_Kernel, m_LengthParam, m_LengthBuffer);
            }
        }

        public void Dispose()
        {
            m_CurveBuffer?.Dispose();
            m_CurveBuffer = null;
            m_LengthBuffer?.Dispose();
            m_LengthBuffer = null;
        }
    }
}
