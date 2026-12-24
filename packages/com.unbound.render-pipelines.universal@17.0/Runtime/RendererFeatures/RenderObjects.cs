using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace UnityEngine.Rendering.Universal
{
    public partial class RenderObjects : ScriptableRendererFeature
    {
        public RenderObjectsSettings settings = new RenderObjectsSettings();

        public RenderObjects() { }

        public override void Create()
        {
            if (settings == null)
                settings = new RenderObjectsSettings();
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData) { }

        [Serializable]
        public partial class CustomCameraSettings
        {
            public bool overrideCamera = false;
            public bool restoreCamera = true;
            public Vector4 offset;
            public float cameraFieldOfView = 60.0f;
            public CustomCameraSettings() { }
        }

        [Serializable]
        public partial class FilterSettings
        {
            public RenderQueueType RenderQueueType = RenderQueueType.Opaque;
            public LayerMask LayerMask = -1;
            public string[] PassNames = Array.Empty<string>();
            public FilterSettings() { }
        }

        [Serializable]
        public partial class RenderObjectsSettings
        {
            public string passTag = "RenderObjectsFeature";
            public RenderPassEvent Event = RenderPassEvent.AfterRenderingOpaques;
            public FilterSettings filterSettings = new FilterSettings();
            public Material overrideMaterial = null;
            public int overrideMaterialPassIndex = 0;
            public Shader overrideShader = null;
            public int overrideShaderPassIndex = 0;
            public OverrideMaterialMode overrideMode = OverrideMaterialMode.Material;
            public bool overrideDepthState = false;
            public CompareFunction depthCompareFunction = CompareFunction.LessEqual;
            public bool enableWrite = true;
            public StencilStateData stencilSettings = new StencilStateData();
            public CustomCameraSettings cameraSettings = new CustomCameraSettings();

            public RenderObjectsSettings() { }

            public enum OverrideMaterialMode
            {
                None = 0,
                Material = 1,
                Shader = 2,
            }
        }
    }
}
