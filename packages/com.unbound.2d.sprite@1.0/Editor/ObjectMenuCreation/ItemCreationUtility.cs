#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor.ProjectWindowCallback;
using UnityEngine;

namespace UnityEditor.U2D
{
    internal static class ItemCreationUtility
    {
        internal class CreateAssetEndNameEditAction : EndNameEditAction
        {
            public Action<string> onCreate;

            public override void Action(int instanceId, string pathName, string resourceFile)
            {
                if (onCreate != null)
                {
                    onCreate(pathName);
                }
                else if (!string.IsNullOrEmpty(resourceFile))
                {
                    bool copied = AssetDatabase.CopyAsset(resourceFile, pathName);
                    if (!copied && resourceFile.StartsWith("Packages/com.unity.2d.sprite/", StringComparison.Ordinal))
                    {
                        string unboundPath = "Packages/com.unbound.2d.sprite/" + resourceFile.Substring("Packages/com.unity.2d.sprite/".Length);
                        copied = AssetDatabase.CopyAsset(unboundPath, pathName);
                    }
                    if (!copied && File.Exists(resourceFile))
                    {
                        File.Copy(resourceFile, pathName, true);
                        AssetDatabase.ImportAsset(pathName);
                    }
                }

                UnityEngine.Object asset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(pathName);
                if (asset != null)
                    ProjectWindowUtil.ShowCreatedAsset(asset);
            }
        }

        public static GameObject CreateGameObject(string name, MenuCommand menuCommand, params Type[] components)
        {
            var go = new GameObject(name, components);
            GameObject parent = menuCommand != null ? menuCommand.context as GameObject : null;
            if (parent != null)
                GameObjectUtility.SetParentAndAlign(go, parent);
            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            Selection.activeGameObject = go;
            return go;
        }

        public static void CreateAssetFromTemplate(string defaultAssetName, string templateAssetPath)
        {
            string uniquePath = AssetDatabase.GenerateUniqueAssetPath(Path.Combine(GetActiveFolderPath(), defaultAssetName));
            var action = ScriptableObject.CreateInstance<CreateAssetEndNameEditAction>();
            ProjectWindowUtil.StartNameEditingIfProjectWindowExists(0, action, uniquePath, null, templateAssetPath);
        }

        private static string GetActiveFolderPath()
        {
            string path = "Assets";
            if (Selection.activeObject != null)
            {
                string selected = AssetDatabase.GetAssetPath(Selection.activeObject);
                if (!string.IsNullOrEmpty(selected))
                    path = Directory.Exists(selected) ? selected : Path.GetDirectoryName(selected);
            }
            return string.IsNullOrEmpty(path) ? "Assets" : path;
        }
    }
}
#endif
