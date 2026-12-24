using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Splines;

namespace UnityEditor.Splines
{
    public static class EditorSplineUtility
    {
        private static readonly Dictionary<Type, Delegate> s_DataChangedCallbacks = new Dictionary<Type, Delegate>();

        public static TangentMode DefaultTangentMode => TangentMode.AutoSmooth;

        public static event Action<Spline> AfterSplineWasModified;

        [Obsolete("Use AfterSplineWasModified instead.", false)]
        public static event Action<Spline> afterSplineWasModified;

        internal static void RaiseAfterSplineWasModified(Spline spline)
        {
            AfterSplineWasModified?.Invoke(spline);
            afterSplineWasModified?.Invoke(spline);
        }

        public static void SetKnotPlacementTool()
        {
            EditorTools.ToolManager.SetActiveTool<KnotPlacementTool>();
        }

        public static void RegisterSplineDataChanged<T>(Action<SplineData<T>> action)
        {
            if (action == null)
                return;
            var key = typeof(T);
            if (s_DataChangedCallbacks.TryGetValue(key, out var existing))
                s_DataChangedCallbacks[key] = Delegate.Combine(existing, action);
            else
                s_DataChangedCallbacks[key] = action;
        }

        public static void UnregisterSplineDataChanged<T>(Action<SplineData<T>> action)
        {
            if (action == null)
                return;
            var key = typeof(T);
            if (s_DataChangedCallbacks.TryGetValue(key, out var existing))
            {
                var updated = Delegate.Remove(existing, action);
                if (updated == null)
                    s_DataChangedCallbacks.Remove(key);
                else
                    s_DataChangedCallbacks[key] = updated;
            }
        }

        public static bool CopySplineDataIfEmpty(
            ISplineContainer container,
            int source,
            int destination,
            EmbeddedSplineDataType type,
            string key)
        {
            if (container?.Splines == null || string.IsNullOrEmpty(key))
                return false;
            if (source < 0 || source >= container.Splines.Count || destination < 0 || destination >= container.Splines.Count)
                return false;

            var src = container.Splines[source];
            var dst = container.Splines[destination];
            if (src == null || dst == null)
                return false;

            switch (type)
            {
                case EmbeddedSplineDataType.Int:
                    if (!dst.TryGetIntData(key, out _) && src.TryGetIntData(key, out var srcInt))
                    {
                        var copy = new SplineData<int> { PathIndexUnit = srcInt.PathIndexUnit, DefaultValue = srcInt.DefaultValue };
                        for (int i = 0; i < srcInt.Count; i++) copy.Add(srcInt[i]);
                        dst.SetIntData(key, copy);
                        return true;
                    }
                    return false;
                case EmbeddedSplineDataType.Float:
                    if (!dst.TryGetFloatData(key, out _) && src.TryGetFloatData(key, out var srcFloat))
                    {
                        var copy = new SplineData<float> { PathIndexUnit = srcFloat.PathIndexUnit, DefaultValue = srcFloat.DefaultValue };
                        for (int i = 0; i < srcFloat.Count; i++) copy.Add(srcFloat[i]);
                        dst.SetFloatData(key, copy);
                        return true;
                    }
                    return false;
                case EmbeddedSplineDataType.Float4:
                    if (!dst.TryGetFloat4Data(key, out _) && src.TryGetFloat4Data(key, out var srcFloat4))
                    {
                        var copy = new SplineData<Unity.Mathematics.float4> { PathIndexUnit = srcFloat4.PathIndexUnit, DefaultValue = srcFloat4.DefaultValue };
                        for (int i = 0; i < srcFloat4.Count; i++) copy.Add(srcFloat4[i]);
                        dst.SetFloat4Data(key, copy);
                        return true;
                    }
                    return false;
                case EmbeddedSplineDataType.Object:
                    if (!dst.TryGetObjectData(key, out _) && src.TryGetObjectData(key, out var srcObj))
                    {
                        var copy = new SplineData<UnityEngine.Object> { PathIndexUnit = srcObj.PathIndexUnit, DefaultValue = srcObj.DefaultValue };
                        for (int i = 0; i < srcObj.Count; i++) copy.Add(srcObj[i]);
                        dst.SetObjectData(key, copy);
                        return true;
                    }
                    return false;
                default:
                    return false;
            }
        }
    }
}
