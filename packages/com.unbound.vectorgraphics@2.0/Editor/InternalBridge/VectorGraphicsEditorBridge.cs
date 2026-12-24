// Clean-room Unbound VectorGraphics Internal Editor Bridge (MIT License)
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Unity.VectorGraphics.Editor
{
    internal static class InternalEditorBridge
    {
        internal static T LoadAssetAtPath<T>(string path) where T : Object
        {
            return AssetDatabase.LoadAssetAtPath<T>(path);
        }
    }
}
#endif
