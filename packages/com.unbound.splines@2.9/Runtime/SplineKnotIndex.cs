using System;

namespace UnityEngine.Splines
{
    [Serializable]
    public struct SplineKnotIndex : IEquatable<SplineKnotIndex>
    {
        public static SplineKnotIndex Invalid = new SplineKnotIndex(-1, -1);

        public int Spline;
        public int Knot;

        public SplineKnotIndex(int spline, int knot)
        {
            Spline = spline;
            Knot = knot;
        }

        public bool IsValid()
        {
            return Spline >= 0 && Knot >= 0;
        }

        public bool Equals(SplineKnotIndex otherIndex)
        {
            return Spline == otherIndex.Spline && Knot == otherIndex.Knot;
        }

        public override bool Equals(object obj)
        {
            return obj is SplineKnotIndex other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (Spline * 397) ^ Knot;
            }
        }

        public override string ToString()
        {
            return $"({Spline}, {Knot})";
        }

        public static bool operator ==(SplineKnotIndex indexA, SplineKnotIndex indexB) => indexA.Equals(indexB);
        public static bool operator !=(SplineKnotIndex indexA, SplineKnotIndex indexB) => !indexA.Equals(indexB);
    }
}
