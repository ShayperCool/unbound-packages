using UnityEngine;
using UnityEngine.U2D;

namespace UnityEditor.U2D
{
    internal static class GameObjectCreation
    {
#if !ENABLE_URP
        [MenuItem("GameObject/2D Object/Pixel Perfect Camera", priority = 10)]
        private static void CreatePixelPerfectCamera(MenuCommand menuCommand)
        {
            GameObject go = new GameObject("Pixel Perfect Camera");
            PixelPerfectCamera ppc = go.AddComponent<PixelPerfectCamera>();
            ppc.pixelSnapping = true;

            Camera cam = go.GetComponent<Camera>();
            if (cam != null)
                cam.orthographic = true;

            GameObject parent = menuCommand != null ? menuCommand.context as GameObject : null;
            if (parent != null)
            {
                GameObjectUtility.SetParentAndAlign(go, parent);
            }
            else if (SceneView.lastActiveSceneView != null)
            {
                Vector3 pivot = SceneView.lastActiveSceneView.pivot;
                go.transform.position = new Vector3(pivot.x, pivot.y, -10.0f);
            }

            Undo.RegisterCreatedObjectUndo(go, "Create " + go.name);
            Selection.activeObject = go;
        }
#endif
    }
}
