using Unity.Mathematics;

namespace UnityEngine.Splines
{
    public interface IInterpolator<T>
    {
        T Interpolate(T from, T to, float t);
    }

    namespace Interpolators
    {
        public struct LerpFloat : IInterpolator<float>
        {
            public float Interpolate(float a, float b, float t) => math.lerp(a, b, t);
        }

        public struct LerpFloat2 : IInterpolator<float2>
        {
            public float2 Interpolate(float2 a, float2 b, float t) => math.lerp(a, b, t);
        }

        public struct LerpFloat3 : IInterpolator<float3>
        {
            public float3 Interpolate(float3 a, float3 b, float t) => math.lerp(a, b, t);
        }

        public struct LerpFloat4 : IInterpolator<float4>
        {
            public float4 Interpolate(float4 a, float4 b, float t) => math.lerp(a, b, t);
        }

        public struct LerpQuaternion : IInterpolator<quaternion>
        {
            public quaternion Interpolate(quaternion a, quaternion b, float t) => math.nlerp(a, b, t);
        }

        public struct LerpColor : IInterpolator<Color>
        {
            public Color Interpolate(Color a, Color b, float t) => Color.Lerp(a, b, t);
        }

        public struct SlerpFloat2 : IInterpolator<float2>
        {
            public float2 Interpolate(float2 a, float2 b, float t)
            {
                Vector3 res = Vector3.Slerp(new Vector3(a.x, a.y, 0f), new Vector3(b.x, b.y, 0f), t);
                return new float2(res.x, res.y);
            }
        }

        public struct SlerpFloat3 : IInterpolator<float3>
        {
            public float3 Interpolate(float3 a, float3 b, float t)
            {
                return (float3)Vector3.Slerp(a, b, t);
            }
        }

        public struct SlerpQuaternion : IInterpolator<quaternion>
        {
            public quaternion Interpolate(quaternion a, quaternion b, float t) => math.slerp(a, b, t);
        }

        public struct SmoothStepFloat : IInterpolator<float>
        {
            public float Interpolate(float a, float b, float t) => math.lerp(a, b, math.smoothstep(0f, 1f, t));
        }

        public struct SmoothStepFloat2 : IInterpolator<float2>
        {
            public float2 Interpolate(float2 a, float2 b, float t) => math.lerp(a, b, math.smoothstep(0f, 1f, t));
        }

        public struct SmoothStepFloat3 : IInterpolator<float3>
        {
            public float3 Interpolate(float3 a, float3 b, float t) => math.lerp(a, b, math.smoothstep(0f, 1f, t));
        }

        public struct SmoothStepFloat4 : IInterpolator<float4>
        {
            public float4 Interpolate(float4 a, float4 b, float t) => math.lerp(a, b, math.smoothstep(0f, 1f, t));
        }
    }
}
