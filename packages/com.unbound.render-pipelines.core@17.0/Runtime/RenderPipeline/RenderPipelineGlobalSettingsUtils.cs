// Clean-room RenderPipelineGlobalSettingsUtils implementing asset lookup, creation, and settings population.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625
using System;
using UnityEngine;

namespace UnityEngine.Rendering
{
    public partial class RenderPipelineGlobalSettingsUtils
    {
        public RenderPipelineGlobalSettingsUtils() { }

        public static global::UnityEngine.Rendering.RenderPipelineGlobalSettings Create(
            global::System.Type renderPipelineGlobalSettingsType,
            string path,
            global::UnityEngine.Rendering.RenderPipelineGlobalSettings dataSource = default)
        {
            if (renderPipelineGlobalSettingsType == null)
                return null;

            var created = ScriptableObject.CreateInstance(renderPipelineGlobalSettingsType) as RenderPipelineGlobalSettings;
            if (created == null)
                return null;

            if (dataSource != null)
            {
                string json = JsonUtility.ToJson(dataSource);
                if (!string.IsNullOrEmpty(json))
                    JsonUtility.FromJsonOverwrite(json, created);
            }

#if UNITY_EDITOR
            if (!string.IsNullOrEmpty(path))
            {
                UnityEditor.AssetDatabase.CreateAsset(created, path);
            }
            UnityEditor.Rendering.EditorGraphicsSettings.PopulateRenderPipelineGraphicsSettings(created);
#endif
            return created;
        }

        public static TGlobalSetting Create<TGlobalSetting>(string path, TGlobalSetting dataSource = default)
            where TGlobalSetting : global::UnityEngine.Rendering.RenderPipelineGlobalSettings
        {
            return Create(typeof(TGlobalSetting), path, dataSource) as TGlobalSetting;
        }

        public static bool TryEnsure<TGlobalSetting, TRenderPipeline>(
            ref TGlobalSetting instance,
            string defaultPath = "",
            bool canCreateNewAsset = true)
            where TGlobalSetting : global::UnityEngine.Rendering.RenderPipelineGlobalSettings<TGlobalSetting, TRenderPipeline>
            where TRenderPipeline : global::UnityEngine.Rendering.RenderPipeline
        {
            return TryEnsure<TGlobalSetting, TRenderPipeline>(ref instance, defaultPath, canCreateNewAsset, out _);
        }

        public static bool TryEnsure<TGlobalSetting, TRenderPipeline>(
            ref TGlobalSetting instance,
            string defaultPath,
            bool canCreateNewAsset,
            out global::System.Exception error)
            where TGlobalSetting : global::UnityEngine.Rendering.RenderPipelineGlobalSettings<TGlobalSetting, TRenderPipeline>
            where TRenderPipeline : global::UnityEngine.Rendering.RenderPipeline
        {
            error = null;
            try
            {
                if (instance == null)
                    instance = GraphicsSettings.GetSettingsForRenderPipeline<TRenderPipeline>() as TGlobalSetting;

                if (instance == null && canCreateNewAsset)
                {
                    instance = Create<TGlobalSetting>(defaultPath, null);
                    if (instance != null)
                    {
#if UNITY_EDITOR
                        UnityEditor.Rendering.EditorGraphicsSettings.SetRenderPipelineGlobalSettingsAsset<TRenderPipeline>(instance);
#endif
                    }
                }

                if (instance != null)
                {
#if UNITY_EDITOR
                    UnityEditor.Rendering.EditorGraphicsSettings.PopulateRenderPipelineGraphicsSettings(instance);
#endif
                    return true;
                }

                return false;
            }
            catch (Exception ex)
            {
                error = ex;
                return false;
            }
        }
    }
}
