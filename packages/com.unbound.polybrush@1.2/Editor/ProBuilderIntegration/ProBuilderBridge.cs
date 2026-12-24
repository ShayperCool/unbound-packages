// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.Polybrush;

namespace UnityEditor.Polybrush
{
    internal static class ProBuilderBridge
    {
        internal static bool IsProBuilderMesh(GameObject go)
        {
            return ProBuilderInterface.IsProBuilderObject(go);
        }

        internal static bool SyncFromPolyMesh(GameObject go, PolyMesh polyMesh)
        {
            if (go == null || polyMesh == null)
                return false;

            Component pb = ProBuilderInterface.GetProBuilderMesh(go);
            if (pb == null)
                return false;

            Type pbType = pb.GetType();
            if (polyMesh.vertices != null)
            {
                PropertyInfo posProp = pbType.GetProperty("positions", ReflectionUtility.AllFlags);
                if (posProp != null && posProp.CanWrite)
                    posProp.SetValue(pb, polyMesh.vertices, null);
            }

            if (polyMesh.colors != null)
            {
                PropertyInfo colProp = pbType.GetProperty("colors", ReflectionUtility.AllFlags);
                if (colProp != null && colProp.CanWrite)
                    colProp.SetValue(pb, polyMesh.colors, null);
            }

            MethodInfo toMesh = pbType.GetMethod("ToMesh", BindingFlags.Public | BindingFlags.Instance, null, Type.EmptyTypes, null);
            toMesh?.Invoke(pb, null);

            MethodInfo refresh = pbType.GetMethod("Refresh", BindingFlags.Public | BindingFlags.Instance, null, Type.EmptyTypes, null);
            refresh?.Invoke(pb, null);

            return true;
        }
    }
}
