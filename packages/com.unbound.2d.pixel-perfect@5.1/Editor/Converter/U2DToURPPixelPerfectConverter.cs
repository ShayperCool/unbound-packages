#if ENABLE_URP_14_0_0_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using LegacyPixelPerfectCamera = UnityEngine.U2D.PixelPerfectCamera;
#if UNITY_6000_0_OR_NEWER
using URPPixelPerfectCamera = UnityEngine.Rendering.Universal.PixelPerfectCamera;
#else
using URPPixelPerfectCamera = UnityEngine.Experimental.Rendering.Universal.PixelPerfectCamera;
#endif

namespace UnityEditor.Rendering.Universal
{
    internal sealed class U2DToURPPixelPerfectConverter : RenderPipelineConverter
    {
        private readonly List<string> m_AssetsToConvert = new List<string>();

        public override string name => "Pixel Perfect Camera Converter";
        public override string info => "Converts Built-in Render Pipeline Pixel Perfect Camera components to Universal Render Pipeline Pixel Perfect Camera components.";
        public override int priority => -2000;
        public override Type container => typeof(UpgradeURP2DAssetsContainer);

        public override void OnInitialize(InitializeConverterContext context, Action callback)
        {
            m_AssetsToConvert.Clear();

            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab");
            for (int i = 0; i < prefabGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(prefabGuids[i]);
                if (string.IsNullOrEmpty(path) || !path.StartsWith("Assets/", StringComparison.Ordinal))
                    continue;

                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab != null && prefab.GetComponentInChildren<LegacyPixelPerfectCamera>(true) != null)
                {
                    m_AssetsToConvert.Add(path);
                    context.AddAssetToConvert(new ConverterItemDescriptor
                    {
                        name = prefab.name,
                        info = path,
                        warningMessage = string.Empty,
                        helpLink = string.Empty
                    });
                }
            }

            string[] sceneGuids = AssetDatabase.FindAssets("t:Scene");
            for (int i = 0; i < sceneGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(sceneGuids[i]);
                if (string.IsNullOrEmpty(path) || !path.StartsWith("Assets/", StringComparison.Ordinal))
                    continue;

                m_AssetsToConvert.Add(path);
                context.AddAssetToConvert(new ConverterItemDescriptor
                {
                    name = System.IO.Path.GetFileNameWithoutExtension(path),
                    info = path,
                    warningMessage = string.Empty,
                    helpLink = string.Empty
                });
            }

            callback?.Invoke();
        }

        public override void OnRun(ref RunItemContext context)
        {
            int idx = context.item.index;
            if (idx < 0 || idx >= m_AssetsToConvert.Count)
            {
                context.didFail = true;
                context.info = "Asset index out of range.";
                return;
            }

            string path = m_AssetsToConvert[idx];
            if (path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
            {
                GameObject contents = PrefabUtility.LoadPrefabContents(path);
                if (contents == null)
                {
                    context.didFail = true;
                    context.info = "Failed to load prefab: " + path;
                    return;
                }

                try
                {
                    LegacyPixelPerfectCamera[] legacyCams = contents.GetComponentsInChildren<LegacyPixelPerfectCamera>(true);
                    bool convertedAny = false;
                    for (int i = 0; i < legacyCams.Length; i++)
                    {
                        if (ConvertComponent(legacyCams[i]))
                            convertedAny = true;
                    }

                    if (convertedAny)
                        PrefabUtility.SaveAsPrefabAsset(contents, path);

                    context.hasConverted = convertedAny;
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(contents);
                }
            }
            else if (path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase))
            {
                Scene existing = SceneManager.GetSceneByPath(path);
                bool wasLoaded = existing.IsValid() && existing.isLoaded;
                Scene scene = wasLoaded ? existing : EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                if (!scene.IsValid() || !scene.isLoaded)
                {
                    context.didFail = true;
                    context.info = "Failed to open scene: " + path;
                    return;
                }

                try
                {
                    bool convertedAny = false;
                    GameObject[] roots = scene.GetRootGameObjects();
                    for (int r = 0; r < roots.Length; r++)
                    {
                        LegacyPixelPerfectCamera[] legacyCams = roots[r].GetComponentsInChildren<LegacyPixelPerfectCamera>(true);
                        for (int i = 0; i < legacyCams.Length; i++)
                        {
                            if (ConvertComponent(legacyCams[i]))
                                convertedAny = true;
                        }
                    }

                    if (convertedAny)
                        EditorSceneManager.SaveScene(scene);

                    context.hasConverted = convertedAny;
                }
                finally
                {
                    if (!wasLoaded && scene.IsValid())
                        EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        internal static void UpgradePixelPerfectCamera(UnityEngine.Object[] targets)
        {
            if (targets == null)
                return;

            for (int i = 0; i < targets.Length; i++)
            {
                if (targets[i] is LegacyPixelPerfectCamera legacy)
                    ConvertComponent(legacy);
            }
        }

        internal static bool ConvertComponent(LegacyPixelPerfectCamera legacy)
        {
            if (legacy == null)
                return false;

            GameObject go = legacy.gameObject;
            int assetsPPU = legacy.assetsPPU;
            int refResX = legacy.refResolutionX;
            int refResY = legacy.refResolutionY;
            bool upscaleRT = legacy.upscaleRT;
            bool pixelSnapping = legacy.pixelSnapping;
            bool cropX = legacy.cropFrameX;
            bool cropY = legacy.cropFrameY;
            bool stretch = legacy.stretchFill;

            URPPixelPerfectCamera urpCam = go.GetComponent<URPPixelPerfectCamera>();
            if (urpCam == null)
                urpCam = go.AddComponent<URPPixelPerfectCamera>();

            urpCam.assetsPPU = assetsPPU;
            urpCam.refResolutionX = refResX;
            urpCam.refResolutionY = refResY;

            if (upscaleRT)
                urpCam.gridSnapping = URPPixelPerfectCamera.GridSnapping.UpscaleRenderTexture;
            else if (pixelSnapping)
                urpCam.gridSnapping = URPPixelPerfectCamera.GridSnapping.PixelSnapping;
            else
                urpCam.gridSnapping = URPPixelPerfectCamera.GridSnapping.None;

            if (cropX && cropY && stretch)
                urpCam.cropFrame = URPPixelPerfectCamera.CropFrame.StretchFill;
            else if (cropX && cropY)
                urpCam.cropFrame = URPPixelPerfectCamera.CropFrame.Windowbox;
            else if (cropX)
                urpCam.cropFrame = URPPixelPerfectCamera.CropFrame.Pillarbox;
            else if (cropY)
                urpCam.cropFrame = URPPixelPerfectCamera.CropFrame.Letterbox;
            else
                urpCam.cropFrame = URPPixelPerfectCamera.CropFrame.None;

            UnityEngine.Object.DestroyImmediate(legacy, true);
            EditorUtility.SetDirty(urpCam);
            return true;
        }
    }
}
#endif
