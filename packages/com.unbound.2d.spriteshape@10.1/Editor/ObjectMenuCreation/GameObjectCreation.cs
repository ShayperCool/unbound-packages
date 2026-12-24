using UnityEditor;
using UnityEngine;
using UnityEngine.U2D;

namespace UnityEditor.U2D.SpriteShape
{
    internal static class GameObjectCreation
    {
        [MenuItem("GameObject/2D Object/Sprite Shape/Closed Shape", priority = 10)]
        private static void CreateClosedSpriteShape(MenuCommand menuCommand)
        {
            var go = new GameObject("Closed Sprite Shape");
            var ctrl = go.AddComponent<SpriteShapeController>();
            ctrl.spline.isOpenEnded = false;
            GameObjectUtility.SetParentAndAlign(go, menuCommand.context as GameObject);
            Undo.RegisterCreatedObjectUndo(go, "Create Closed Sprite Shape");
            Selection.activeObject = go;
        }

        [MenuItem("GameObject/2D Object/Sprite Shape/Open Shape", priority = 11)]
        private static void CreateOpenSpriteShape(MenuCommand menuCommand)
        {
            var go = new GameObject("Open Sprite Shape");
            var ctrl = go.AddComponent<SpriteShapeController>();
            ctrl.spline.isOpenEnded = true;
            GameObjectUtility.SetParentAndAlign(go, menuCommand.context as GameObject);
            Undo.RegisterCreatedObjectUndo(go, "Create Open Sprite Shape");
            Selection.activeObject = go;
        }
    }
}
