using Unity.Mathematics;
using UnityEngine.Splines.Interpolators;

namespace UnityEngine.Splines
{
    public static class InterpolatorUtility
    {
        private static readonly IInterpolator<float> s_LerpFloat = new LerpFloat();
        private static readonly IInterpolator<float2> s_LerpFloat2 = new LerpFloat2();
        private static readonly IInterpolator<float3> s_LerpFloat3 = new LerpFloat3();
        private static readonly IInterpolator<float4> s_LerpFloat4 = new LerpFloat4();
        private static readonly IInterpolator<quaternion> s_LerpQuaternion = new LerpQuaternion();
        private static readonly IInterpolator<Color> s_LerpColor = new LerpColor();
        private static readonly IInterpolator<float2> s_SlerpFloat2 = new SlerpFloat2();
        private static readonly IInterpolator<float3> s_SlerpFloat3 = new SlerpFloat3();
        private static readonly IInterpolator<quaternion> s_SlerpQuaternion = new SlerpQuaternion();
        private static readonly IInterpolator<float> s_SmoothStepFloat = new SmoothStepFloat();
        private static readonly IInterpolator<float2> s_SmoothStepFloat2 = new SmoothStepFloat2();
        private static readonly IInterpolator<float3> s_SmoothStepFloat3 = new SmoothStepFloat3();
        private static readonly IInterpolator<float4> s_SmoothStepFloat4 = new SmoothStepFloat4();

        public static IInterpolator<float> LerpFloat => s_LerpFloat;
        public static IInterpolator<float2> LerpFloat2 => s_LerpFloat2;
        public static IInterpolator<float3> LerpFloat3 => s_LerpFloat3;
        public static IInterpolator<float4> LerpFloat4 => s_LerpFloat4;
        public static IInterpolator<quaternion> LerpQuaternion => s_LerpQuaternion;
        public static IInterpolator<Color> LerpColor => s_LerpColor;
        public static IInterpolator<float2> SlerpFloat2 => s_SlerpFloat2;
        public static IInterpolator<float3> SlerpFloat3 => s_SlerpFloat3;
        public static IInterpolator<quaternion> SlerpQuaternion => s_SlerpQuaternion;
        public static IInterpolator<float> SmoothStepFloat => s_SmoothStepFloat;
        public static IInterpolator<float2> SmoothStepFloat2 => s_SmoothStepFloat2;
        public static IInterpolator<float3> SmoothStepFloat3 => s_SmoothStepFloat3;
        public static IInterpolator<float4> SmoothStepFloat4 => s_SmoothStepFloat4;
    }
}
