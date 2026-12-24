namespace UnityEditor.U2D.Common.Path
{
    internal static class ShapeExtensions
    {
        public static IEditablePath ToEditablePath(this IShape shape)
        {
            var path = new EditablePath();
            if (shape == null)
                return path;

            path.shapeType = shape.type;
            path.isOpenEnded = shape.isOpenEnded;
            var cps = shape.ToControlPoints();
            if (cps != null)
            {
                for (int i = 0; i < cps.Length; i++)
                    path.AddPoint(cps[i]);
            }
            return path;
        }
    }
}
