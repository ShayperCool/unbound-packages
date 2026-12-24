// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Unity.AI.Navigation.Updater
{
    internal static class NavMeshUpdaterUtility
    {
        internal static bool ConvertScene(string scenePath, out string message)
        {
            if (string.IsNullOrEmpty(scenePath))
            {
                message = "Scene path is empty.";
                return false;
            }

            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
            if (!scene.IsValid())
            {
                message = "Could not open scene: " + scenePath;
                return false;
            }

            try
            {
                var roots = scene.GetRootGameObjects();
                bool hasSurface = false;
                for (int i = 0; i < roots.Length; i++)
                {
                    if (roots[i].GetComponentInChildren<NavMeshSurface>(true) != null)
                    {
                        hasSurface = true;
                        break;
                    }
                }

                if (!hasSurface)
                {
                    var go = new GameObject("NavMesh Surface");
                    EditorSceneManager.MoveGameObjectToScene(go, scene);
                    go.AddComponent<NavMeshSurface>();
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                    message = "Added NavMeshSurface to scene.";
                }
                else
                {
                    message = "Scene already contains a NavMeshSurface.";
                }
                return true;
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
