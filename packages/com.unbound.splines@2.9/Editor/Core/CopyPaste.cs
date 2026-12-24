using System;
using Unity.Mathematics;
using UnityEngine.Splines;

namespace UnityEditor.Splines
{
    internal static class CopyPaste
    {
        [Serializable]
        internal class SerializedKnot
        {
            public BezierKnot Knot;
            public TangentMode Mode;
            public float Tension;
        }

        [Serializable]
        internal class SerializedLink
        {
            public SplineKnotIndex[] Indices;
        }

        [Serializable]
        internal class SerializedSpline
        {
            [NonSerialized]
            public float4x4 Transform;

            public bool Closed;
            public SerializedKnot[] Knots;
        }

        [Serializable]
        internal class CopyPasteBuffer
        {
            public SerializedSpline[] Splines;
            public SerializedLink[] Links;
        }
    }
}
