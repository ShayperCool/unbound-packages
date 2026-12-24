// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Polybrush;

namespace UnityEditor.Polybrush
{
    internal static class PolyEditorUtility
    {
        internal const string k_ColorLerpComputeGuid = "fa471cf1c03a2b546b1389f9050b49e8";
        internal const string k_MeshRaycastComputeGuid = "71e58ea2837640146857cacde4d6d5df";

        private static ComputeShader s_ColorLerpCompute;
        private static ComputeShader s_MeshRaycastCompute;

        internal static ComputeShader colorLerpCompute
        {
            get
            {
                if (s_ColorLerpCompute == null)
                {
                    string path = AssetDatabase.GUIDToAssetPath(k_ColorLerpComputeGuid);
                    if (!string.IsNullOrEmpty(path))
                        s_ColorLerpCompute = AssetDatabase.LoadAssetAtPath<ComputeShader>(path);
                }
                return s_ColorLerpCompute;
            }
        }

        internal static ComputeShader meshRaycastCompute
        {
            get
            {
                if (s_MeshRaycastCompute == null)
                {
                    string path = AssetDatabase.GUIDToAssetPath(k_MeshRaycastComputeGuid);
                    if (!string.IsNullOrEmpty(path))
                        s_MeshRaycastCompute = AssetDatabase.LoadAssetAtPath<ComputeShader>(path);
                }
                return s_MeshRaycastCompute;
            }
        }

        internal static ModelSource GetMeshGUID(Mesh mesh, ref string guid)
        {
            guid = string.Empty;
            if (mesh == null)
                return ModelSource.Error;

            string path = AssetDatabase.GetAssetPath(mesh);
            if (string.IsNullOrEmpty(path))
                return ModelSource.Scene;

            guid = AssetDatabase.AssetPathToGUID(path);
            AssetImporter importer = AssetImporter.GetAtPath(path);
            if (importer is ModelImporter)
                return ModelSource.Imported;

            return ModelSource.Asset;
        }

        internal static Mesh SaveMeshAsset(Mesh mesh, string defaultName = "PolybrushMesh")
        {
            if (mesh == null)
                return null;

            string path = EditorUtility.SaveFilePanelInProject(
                "Save Mesh Asset",
                string.IsNullOrEmpty(mesh.name) ? defaultName : mesh.name,
                "asset",
                "Choose a location to save the mesh asset.");

            if (string.IsNullOrEmpty(path))
                return null;

            Mesh copy = PolyMeshUtility.DeepCopy(mesh);
            copy.name = Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(copy, path);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return copy;
        }

        internal static List<T> FindAssetsOfType<T>() where T : Object
        {
            var results = new List<T>();
            string[] guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}");
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                T asset = AssetDatabase.LoadAssetAtPath<T>(path);
                if (asset != null)
                    results.Add(asset);
            }
            return results;
        }

        internal static T CreatePolyAsset<T>(string defaultName, string folder = "Assets") where T : PolyAsset
        {
            if (!AssetDatabase.IsValidFolder(folder))
                folder = "Assets";

            string path = AssetDatabase.GenerateUniqueAssetPath(Path.Combine(folder, defaultName + ".asset"));
            T asset = ScriptableObject.CreateInstance<T>();
            if (asset is IHasDefault hasDefault)
                hasDefault.SetDefaultValues();

            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            return asset;
        }

        internal static void SetSelectionRenderState(Renderer renderer, SelectionRenderState state)
        {
            if (renderer == null)
                return;

            EditorSelectedRenderState unityState = EditorSelectedRenderState.Hidden;
            if ((state & SelectionRenderState.Wireframe) != 0)
                unityState |= EditorSelectedRenderState.Wireframe;
            if ((state & SelectionRenderState.Outline) != 0)
                unityState |= EditorSelectedRenderState.Highlight;

            EditorUtility.SetSelectedRenderState(renderer, unityState);
        }
    }
}
