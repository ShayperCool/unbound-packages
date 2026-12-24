using System;

namespace UnityEngine.Splines
{
    [Flags]
    public enum EmbeddedSplineDataField
    {
        Container = 1,
        SplineIndex = 2,
        Key = 4,
        Type = 8,
        All = 255
    }

    public class EmbeddedSplineDataFieldsAttribute : PropertyAttribute
    {
        public readonly EmbeddedSplineDataField Fields;

        public EmbeddedSplineDataFieldsAttribute(EmbeddedSplineDataField fields)
        {
            Fields = fields;
        }
    }

    public class SplineIndexAttribute : PropertyAttribute
    {
        public readonly string SplineContainerProperty;

        public SplineIndexAttribute(string splineContainerProperty)
        {
            SplineContainerProperty = splineContainerProperty;
        }
    }
}
