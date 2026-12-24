using Unity.Mathematics;

namespace UnityEngine.Splines
{
    public abstract class SplineComponent : MonoBehaviour
    {
        public enum AlignAxis
        {
            XAxis = 0,
            YAxis = 1,
            ZAxis = 2,
            NegativeXAxis = 3,
            NegativeYAxis = 4,
            NegativeZAxis = 5
        }

        private static readonly float3[] s_AlignAxisToVector =
        {
            new float3(1f, 0f, 0f),
            new float3(0f, 1f, 0f),
            new float3(0f, 0f, 1f),
            new float3(-1f, 0f, 0f),
            new float3(0f, -1f, 0f),
            new float3(0f, 0f, -1f)
        };

        protected float3 GetAxis(AlignAxis axis)
        {
            int idx = (int)axis;
            if (idx < 0 || idx >= s_AlignAxisToVector.Length)
                return new float3(0f, 0f, 1f);
            return s_AlignAxisToVector[idx];
        }
    }
}
