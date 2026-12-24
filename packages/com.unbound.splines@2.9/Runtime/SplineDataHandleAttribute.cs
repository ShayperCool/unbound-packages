using System;

namespace UnityEngine.Splines
{
    [AttributeUsage(AttributeTargets.Field)]
    [Obsolete("Use SplineDataHandles.DataPointHandles instead and EditorTools to interact with SplineData.", false)]
    public abstract class SplineDataHandleAttribute : Attribute
    {
    }
}
