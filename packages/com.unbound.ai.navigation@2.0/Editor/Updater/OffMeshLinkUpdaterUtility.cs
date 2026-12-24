// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Unity.AI.Navigation.Updater
{
    internal static class OffMeshLinkUpdaterUtility
    {
        internal static bool ConvertOffMeshLinksInScene(string scenePath, out string message)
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
                int converted = 0;
                var roots = scene.GetRootGameObjects();
                for (int i = 0; i < roots.Length; i++)
                {
#pragma warning disable CS0618
                    var legacyLinks = roots[i].GetComponentsInChildren<OffMeshLink>(true);
                    for (int j = 0; j < legacyLinks.Length; j++)
                    {
                        var legacy = legacyLinks[j];
                        if (legacy == null)
                            continue;

                        var go = legacy.gameObject;
                        var link = go.AddComponent<NavMeshLink>();
                        link.startTransform = legacy.startTransform;
                        link.endTransform = legacy.endTransform;
                        link.activated = legacy.activated;
                        link.costModifier = legacy.costOverride;
                        link.bidirectional = legacy.biDirectional;
                        link.autoUpdate = legacy.autoUpdatePositions;
                        link.area = legacy.area;
                        Object.DestroyImmediate(legacy);
                        converted++;
                    }
#pragma warning restore CS0618
                }

                if (converted > 0)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }

                message = converted > 0
                    ? ("Converted " + converted + " OffMeshLink component(s).")
                    : "No OffMeshLink components found.";
                return true;
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
