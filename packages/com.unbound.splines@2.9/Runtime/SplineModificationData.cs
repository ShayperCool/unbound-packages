namespace UnityEngine.Splines
{
    public enum SplineModification
    {
        Default = 0,
        ClosedModified = 1,
        KnotModified = 2,
        KnotInserted = 3,
        KnotRemoved = 4,
        KnotReordered = 5
    }

    internal readonly struct SplineModificationData
    {
        public readonly Spline Spline;
        public readonly SplineModification Modification;
        public readonly int KnotIndex;
        public readonly float PrevCurveLength;
        public readonly float NextCurveLength;

        public SplineModificationData(
            Spline spline,
            SplineModification modification,
            int knotIndex,
            float prevCurveLength,
            float nextCurveLength)
        {
            Spline = spline;
            Modification = modification;
            KnotIndex = knotIndex;
            PrevCurveLength = prevCurveLength;
            NextCurveLength = nextCurveLength;
        }
    }

    internal interface ISplineModificationHandler
    {
        void OnSplineModified(SplineModificationData data);
    }
}
