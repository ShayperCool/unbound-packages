// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;
using UnityEngine;

namespace UnityEditor.Polybrush
{
    internal static class ProBuilderInterface
    {
        private static bool s_Checked;
        private static Type s_ProBuilderMeshType;

        static void EnsureInitialized()
        {
            if (s_Checked)
                return;
            s_Checked = true;
            s_ProBuilderMeshType = ReflectionUtility.GetType("UnityEngine.ProBuilder.ProBuilderMesh");
        }

        internal static bool isAvailable
        {
            get
            {
                EnsureInitialized();
                return s_ProBuilderMeshType != null;
            }
        }

        internal static Component GetProBuilderMesh(GameObject go)
        {
            EnsureInitialized();
            if (go == null || s_ProBuilderMeshType == null)
                return null;
            return go.GetComponent(s_ProBuilderMeshType);
        }

        internal static bool IsProBuilderObject(GameObject go)
        {
            return GetProBuilderMesh(go) != null;
        }
    }
}
