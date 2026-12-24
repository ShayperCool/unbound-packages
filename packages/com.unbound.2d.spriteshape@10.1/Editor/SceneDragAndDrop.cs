using UnityEditor;
using UnityEngine;
using UnityEngine.U2D;

namespace UnityEditor.U2D
{
    internal static class SceneDragAndDrop
    {
        internal static GameObject CreateSpriteShapeGameObject(UnityEngine.U2D.SpriteShape profile, Vector3 position)
        {
            var go = new GameObject(profile != null ? profile.name : "Sprite Shape");
            go.transform.position = position;
            var ctrl = go.AddComponent<SpriteShapeController>();
            ctrl.spriteShape = profile;
            return go;
        }
    }
}
