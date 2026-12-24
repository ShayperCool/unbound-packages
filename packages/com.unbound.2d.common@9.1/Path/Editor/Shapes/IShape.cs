namespace UnityEditor.U2D.Common.Path
{
    internal enum ShapeType
    {
        Polygon = 0,
        Spline = 1,
    }

    internal interface IShape
    {
        ShapeType type { get; }
        bool isOpenEnded { get; }
        ControlPoint[] ToControlPoints();
    }
}
