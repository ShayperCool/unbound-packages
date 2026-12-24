// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering
{
    public static partial class CameraUI
    {
        public static void Drawer_Projection(global::UnityEditor.Rendering.ISerializedCamera p, global::UnityEditor.Editor owner) {  }
        public static partial class Environment
        {
            public static void Drawer_Environment_VolumeLayerMask(global::UnityEditor.Rendering.ISerializedCamera p, global::UnityEditor.Editor owner) {  }
            public static partial class Styles
            {
                public static readonly global::UnityEngine.GUIContent header;
                public static readonly global::UnityEngine.GUIContent volumeLayerMask;
            }
        }
        public static partial class Output
        {
            public static void Drawer_Output_AllowDynamicResolution(global::UnityEditor.Rendering.ISerializedCamera p, global::UnityEditor.Editor owner, global::UnityEngine.GUIContent customLabel = default) {  }
            public static void Drawer_Output_Depth(global::UnityEditor.Rendering.ISerializedCamera p, global::UnityEditor.Editor owner) {  }
            public static void Drawer_Output_NormalizedViewPort(global::UnityEditor.Rendering.ISerializedCamera p, global::UnityEditor.Editor owner) {  }
            public static void Drawer_Output_RenderTarget(global::UnityEditor.Rendering.ISerializedCamera p, global::UnityEditor.Editor owner) {  }
            public static partial class Styles
            {
                public static readonly global::UnityEngine.GUIContent allowDynamicResolution;
                public static readonly global::UnityEngine.GUIContent depth;
                public static readonly global::UnityEngine.GUIContent header;
                public static readonly global::UnityEngine.GUIContent viewport;
            }
        }
        public static partial class PhysicalCamera
        {
            public static void Drawer_PhysicalCamera_ApertureShape(global::UnityEditor.Rendering.ISerializedCamera p, global::UnityEditor.Editor owner) {  }
            public static void Drawer_PhysicalCamera_CameraBody_GateFit(global::UnityEditor.Rendering.ISerializedCamera p, global::UnityEditor.Editor owner) {  }
            public static void Drawer_PhysicalCamera_CameraBody_ISO(global::UnityEditor.Rendering.ISerializedCamera p, global::UnityEditor.Editor owner) {  }
            public static void Drawer_PhysicalCamera_CameraBody_Sensor(global::UnityEditor.Rendering.ISerializedCamera p, global::UnityEditor.Editor owner) {  }
            public static void Drawer_PhysicalCamera_CameraBody_ShutterSpeed(global::UnityEditor.Rendering.ISerializedCamera p, global::UnityEditor.Editor owner) {  }
            public static void Drawer_PhysicalCamera_FocusDistance(global::UnityEditor.Rendering.ISerializedCamera p, global::UnityEditor.Editor owner) {  }
            public static void Drawer_PhysicalCamera_Lens_Aperture(global::UnityEditor.Rendering.ISerializedCamera p, global::UnityEditor.Editor owner) {  }
            public static void Drawer_PhysicalCamera_Lens_FocalLength(global::UnityEditor.Rendering.ISerializedCamera p, global::UnityEditor.Editor owner) {  }
            public static void Drawer_PhysicalCamera_Lens_Shift(global::UnityEditor.Rendering.ISerializedCamera p, global::UnityEditor.Editor owner) {  }
            public static partial class Styles
            {
                public static readonly global::UnityEngine.GUIContent ISO;
                public static readonly global::UnityEngine.GUIContent anamorphism;
                public static readonly global::UnityEngine.GUIContent aperture;
                public static readonly string[] apertureFormatNames;
                public static readonly global::UnityEngine.Vector2[] apertureFormatValues;
                public static readonly global::UnityEngine.GUIContent apertureShape;
                public static readonly global::UnityEngine.GUIContent barrelClipping;
                public static readonly global::UnityEngine.GUIContent bladeCount;
                public static readonly global::UnityEngine.GUIContent cameraBody;
                public static readonly global::UnityEngine.GUIContent curvature;
                public static readonly int customPresetIndex;
                public static readonly global::UnityEngine.GUIContent focalLength;
                public static readonly global::UnityEngine.GUIContent focusDistance;
                public static readonly global::UnityEngine.GUIContent gateFit;
                public static readonly global::UnityEngine.GUIContent lens;
                public static readonly global::UnityEngine.GUIContent sensorSize;
                public static readonly global::UnityEngine.GUIContent sensorType;
                public static readonly global::UnityEngine.GUIContent shift;
                public static readonly global::UnityEngine.GUIContent shutterSpeed;
            }
        }
        public enum ProjectionMatrixMode
        {
            Explicit = 0,
            Implicit = 1,
            PhysicalPropertiesBased = 2,
        }
        public enum ProjectionType
        {
            Perspective = 0,
            Orthographic = 1,
        }
        public static partial class Rendering
        {
            public static void Drawer_Rendering_CullingMask(global::UnityEditor.Rendering.ISerializedCamera p, global::UnityEditor.Editor owner) {  }
            public static void Drawer_Rendering_Dithering(global::UnityEditor.Rendering.ISerializedCamera p, global::UnityEditor.Editor owner) {  }
            public static void Drawer_Rendering_OcclusionCulling(global::UnityEditor.Rendering.ISerializedCamera p, global::UnityEditor.Editor owner) {  }
            public static void Drawer_Rendering_StopNaNs(global::UnityEditor.Rendering.ISerializedCamera p, global::UnityEditor.Editor owner) {  }
            public static partial class Styles
            {
                public static readonly global::UnityEngine.GUIContent antialiasing;
                public static readonly global::UnityEngine.GUIContent cullingMask;
                public static readonly global::UnityEngine.GUIContent dithering;
                public static readonly global::UnityEngine.GUIContent exposureTarget;
                public static readonly global::UnityEngine.GUIContent header;
                public static readonly global::UnityEngine.GUIContent occlusionCulling;
                public static readonly global::UnityEngine.GUIContent renderingPath;
                public static readonly global::UnityEngine.GUIContent stopNaNs;
            }
        }
        public static partial class Styles
        {
            public static readonly global::UnityEngine.GUIContent FOVAxisModeContent;
            public static global::UnityEngine.GUIContent clippingPlaneMultiFieldTitle;
            public static readonly global::UnityEngine.GUIContent farPlaneContent;
            public static readonly global::UnityEngine.GUIContent fieldOfViewContent;
            public static readonly global::UnityEngine.GUIContent nearPlaneContent;
            public static readonly global::UnityEngine.GUIContent physicalCameraContent;
            public static readonly global::UnityEngine.GUIContent projectionContent;
            public static readonly global::UnityEngine.GUIContent sizeContent;
            public static readonly string unsupportedPresetPropertiesMessage;
            public static global::UnityEngine.GUIContent projectionSettingsHeaderContent { get => default; }
        }
    }
}
