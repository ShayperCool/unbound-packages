using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

namespace UnityEditor.Rendering.PostProcessing
{
    static class VolumeFactory
    {
        [MenuItem("GameObject/3D Object/Post-process Volume", priority = 20)]
        static void CreateVolume(MenuCommand menuCommand)
        {
            var go = new GameObject("Post-process Volume");
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            go.AddComponent<PostProcessVolume>();
            GameObjectUtility.SetParentAndAlign(go, menuCommand.context as GameObject);
            Undo.RegisterCreatedObjectUndo(go, "Create " + go.name);
            Selection.activeObject = go;
        }
    }
}
