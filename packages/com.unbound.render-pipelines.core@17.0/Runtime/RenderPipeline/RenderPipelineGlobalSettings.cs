// Clean-room RenderPipelineGlobalSettings<T, RP> base class with singleton instance lookup.
using System;
using UnityEngine;

namespace UnityEngine.Rendering
{
    [global::System.Serializable]
    public abstract partial class RenderPipelineGlobalSettings<TGlobalRenderPipelineSettings, TRenderPipeline>
        : global::UnityEngine.Rendering.RenderPipelineGlobalSettings, global::UnityEngine.ISerializationCallbackReceiver
        where TGlobalRenderPipelineSettings : global::UnityEngine.Rendering.RenderPipelineGlobalSettings
        where TRenderPipeline : global::UnityEngine.Rendering.RenderPipeline
    {
        private static TGlobalRenderPipelineSettings s_Instance;

        public static TGlobalRenderPipelineSettings instance
        {
            get
            {
                if (s_Instance == null)
                    s_Instance = GraphicsSettings.GetSettingsForRenderPipeline<TRenderPipeline>() as TGlobalRenderPipelineSettings;
                return s_Instance;
            }
        }

        public virtual void Reset() { }

        void UnityEngine.ISerializationCallbackReceiver.OnBeforeSerialize() => base.OnBeforeSerialize();
        void UnityEngine.ISerializationCallbackReceiver.OnAfterDeserialize() => base.OnAfterDeserialize();
    }
}
