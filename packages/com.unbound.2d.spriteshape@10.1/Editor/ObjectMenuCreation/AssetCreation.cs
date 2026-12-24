using System.IO;
using UnityEditor;
using UnityEditor.ProjectWindowCallback;
using UnityEngine;

namespace UnityEditor.U2D.SpriteShape
{
    internal static class AssetCreation
    {
        internal class CreateAssetEndNameEditAction : EndNameEditAction
        {
            public override void Action(int instanceId, string pathName, string resourceFile)
            {
                var obj = EditorUtility.InstanceIDToObject(instanceId);
                if (obj != null && !string.IsNullOrEmpty(pathName))
                {
                    AssetDatabase.CreateAsset(obj, AssetDatabase.GenerateUniqueAssetPath(pathName));
                    ProjectWindowUtil.ShowCreatedAsset(obj);
                }
            }
        }

        [MenuItem("Assets/Create/2D/Sprite Shape Profile", priority = 1)]
        private static void CreateSpriteShapeProfile()
        {
            var profile = ScriptableObject.CreateInstance<UnityEngine.U2D.SpriteShape>();
            var action = ScriptableObject.CreateInstance<CreateAssetEndNameEditAction>();
            ProjectWindowUtil.StartNameEditingIfProjectWindowExists(
                profile.GetInstanceID(),
                action,
                "New Sprite Shape Profile.asset",
                null,
                null);
        }
    }
}
