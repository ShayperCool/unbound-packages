// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering
{
    public partial interface ISerializedCamera
    {
        global::UnityEditor.SerializedProperty allowDynamicResolution { get; }
        global::UnityEditor.SerializedProperty antialiasing { get; }
        global::UnityEditor.CameraEditor.Settings baseCameraSettings { get; }
        global::UnityEditor.SerializedProperty clearDepth { get; }
        global::UnityEditor.SerializedProperty dithering { get; }
        global::UnityEditor.SerializedProperty projectionMatrixMode { get; }
        global::UnityEditor.SerializedObject serializedAdditionalDataObject { get; }
        global::UnityEditor.SerializedObject serializedObject { get; }
        global::UnityEditor.SerializedProperty stopNaNs { get; }
        global::UnityEditor.SerializedProperty volumeLayerMask { get; }
        void Apply();
        void Refresh();
        void Update();
    }
}
