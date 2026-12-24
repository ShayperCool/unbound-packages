// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Unity.AI.Navigation.Editor
{
    public class NavMeshAssetManager : ScriptableSingleton<NavMeshAssetManager>
    {
        struct AsyncBakeOperation
        {
            public NavMeshSurface surface;
            public NavMeshData bakeData;
            public AsyncOperation bakeOperation;
        }

        readonly List<AsyncBakeOperation> m_BakeOperations = new List<AsyncBakeOperation>();

        public void StartBakingSurfaces(UnityEngine.Object[] surfaces)
        {
            if (surfaces == null || surfaces.Length == 0)
                return;

            for (int i = 0; i < surfaces.Length; i++)
            {
                if (!(surfaces[i] is NavMeshSurface surface) || surface == null)
                    continue;

                if (IsSurfaceBaking(surface))
                    continue;

                // Discard any already-completed but not-yet-finalized entry for this surface
                // so a newer bake is never overwritten by an older completed operation.
                CancelBakeForSurface(surface);

                var bakeData = new NavMeshData(surface.agentTypeID)
                {
                    name = surface.gameObject.name,
                    position = surface.transform.position,
                    rotation = surface.transform.rotation,
                };

                var bakeOp = surface.UpdateNavMesh(bakeData);
                if (bakeOp == null)
                    continue;

                if (m_BakeOperations.Count == 0)
                    EditorApplication.update += UpdateAsyncBuildOperations;

                m_BakeOperations.Add(new AsyncBakeOperation
                {
                    surface = surface,
                    bakeData = bakeData,
                    bakeOperation = bakeOp,
                });
            }
        }

        public bool IsSurfaceBaking(NavMeshSurface surface)
        {
            if (surface == null)
                return false;

            for (int i = 0; i < m_BakeOperations.Count; i++)
            {
                var op = m_BakeOperations[i];
                if (op.surface == surface && op.bakeOperation != null && !op.bakeOperation.isDone)
                    return true;
            }

            return false;
        }

        public void ClearSurfaces(UnityEngine.Object[] surfaces)
        {
            if (surfaces == null || surfaces.Length == 0)
                return;

            for (int i = 0; i < surfaces.Length; i++)
            {
                // Explicit cast preserves Unity's InvalidCastException contract when a non-NavMeshSurface
                // UnityEngine.Object is passed.
                var surface = (NavMeshSurface)surfaces[i];
                if (surface == null)
                    continue;

                CancelBakeForSurface(surface);

                var oldData = surface.navMeshData;
                surface.RemoveData();
                surface.navMeshData = null;

                if (oldData != null)
                {
                    DeleteAssetIfUnreferenced(oldData, surface);
                }

                EditorUtility.SetDirty(surface);
            }
        }

        void CancelBakeForSurface(NavMeshSurface surface)
        {
            for (int i = m_BakeOperations.Count - 1; i >= 0; i--)
            {
                if (m_BakeOperations[i].surface == surface)
                {
                    var bakeData = m_BakeOperations[i].bakeData;
                    if (bakeData != null)
                    {
                        NavMeshBuilder.Cancel(bakeData);
                        if (string.IsNullOrEmpty(AssetDatabase.GetAssetPath(bakeData)))
                            UnityEngine.Object.DestroyImmediate(bakeData);
                    }
                    m_BakeOperations.RemoveAt(i);
                }
            }

            if (m_BakeOperations.Count == 0)
                EditorApplication.update -= UpdateAsyncBuildOperations;
        }

        void UpdateAsyncBuildOperations()
        {
            for (int i = m_BakeOperations.Count - 1; i >= 0; i--)
            {
                var op = m_BakeOperations[i];
                if (op.bakeOperation == null || op.bakeOperation.isDone)
                {
                    m_BakeOperations.RemoveAt(i);
                    FinalizeBakeOperation(op);
                }
            }

            if (m_BakeOperations.Count == 0)
                EditorApplication.update -= UpdateAsyncBuildOperations;
        }

        static void FinalizeBakeOperation(AsyncBakeOperation op)
        {
            var surface = op.surface;
            if (surface == null || op.bakeData == null)
                return;

            var oldData = surface.navMeshData;
            NavMeshData targetAsset = SaveOrUpdateAsset(surface, op.bakeData, oldData);

            surface.RemoveData();
            surface.navMeshData = targetAsset;
            if (surface.isActiveAndEnabled)
                surface.AddData();

            if (oldData != null && oldData != targetAsset)
                DeleteAssetIfUnreferenced(oldData, surface);

            EditorUtility.SetDirty(surface);
        }

        static NavMeshData SaveOrUpdateAsset(NavMeshSurface surface, NavMeshData newData, NavMeshData existingData)
        {
            string existingPath = existingData != null ? AssetDatabase.GetAssetPath(existingData) : string.Empty;
            if (!string.IsNullOrEmpty(existingPath) && !IsAssetReferencedByOtherSurface(existingData, surface))
            {
                EditorUtility.CopySerialized(newData, existingData);
                EditorUtility.SetDirty(existingData);
                UnityEngine.Object.DestroyImmediate(newData);
                return existingData;
            }

            var scene = surface.gameObject.scene;
            if (scene.IsValid() && !string.IsNullOrEmpty(scene.path))
            {
                string folderPath = Path.ChangeExtension(scene.path, null);
                if (!string.IsNullOrEmpty(folderPath))
                {
                    string assetPath = AssetDatabase.GenerateUniqueAssetPath(
                        folderPath + "/NavMesh-" + SanitizeFileName(surface.gameObject.name) + ".asset");
                    string parentDir = Path.GetDirectoryName(folderPath);
                    string folderName = Path.GetFileName(folderPath);
                    if (!AssetDatabase.IsValidFolder(folderPath) && !string.IsNullOrEmpty(parentDir) && !string.IsNullOrEmpty(folderName))
                        AssetDatabase.CreateFolder(parentDir, folderName);

                    if (AssetDatabase.IsValidFolder(folderPath))
                    {
                        AssetDatabase.CreateAsset(newData, assetPath);
                        return newData;
                    }
                }
            }

            return newData;
        }

        static bool IsAssetReferencedByOtherSurface(NavMeshData data, NavMeshSurface excludedSurface)
        {
            var allSurfaces = Resources.FindObjectsOfTypeAll<NavMeshSurface>();
            for (int i = 0; i < allSurfaces.Length; i++)
            {
                var other = allSurfaces[i];
                if (other != null && other != excludedSurface && other.navMeshData == data)
                    return true;
            }
            return false;
        }

        static void DeleteAssetIfUnreferenced(NavMeshData data, NavMeshSurface clearedSurface)
        {
            string path = AssetDatabase.GetAssetPath(data);
            if (string.IsNullOrEmpty(path))
                return;

            if (IsAssetReferencedByOtherSurface(data, clearedSurface))
                return;

            AssetDatabase.DeleteAsset(path);
        }

        static string SanitizeFileName(string name)
        {
            if (string.IsNullOrEmpty(name))
                return "Surface";

            char[] invalid = Path.GetInvalidFileNameChars();
            char[] chars = name.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
            {
                for (int j = 0; j < invalid.Length; j++)
                {
                    if (chars[i] == invalid[j])
                    {
                        chars[i] = '_';
                        break;
                    }
                }
            }
            return new string(chars);
        }
    }
}
