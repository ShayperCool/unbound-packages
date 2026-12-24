// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering
{
    public sealed partial class InspectorCurveEditor
    {
        public readonly global::UnityEditor.Rendering.InspectorCurveEditor.Settings settings;
        public InspectorCurveEditor() {  }
        public InspectorCurveEditor(global::UnityEditor.Rendering.InspectorCurveEditor.Settings settings) {  }
        public void Add(global::UnityEditor.SerializedProperty curve) {  }
        public void Add(global::UnityEditor.SerializedProperty curve, global::UnityEditor.Rendering.InspectorCurveEditor.CurveState state) {  }
        public void Add(params global::UnityEditor.SerializedProperty[] curves) {  }
        public global::UnityEditor.Rendering.InspectorCurveEditor.CurveState GetCurveState(global::UnityEditor.SerializedProperty curve) { return default; }
        public global::UnityEditor.Rendering.InspectorCurveEditor.Selection GetSelection() { return default; }
        public bool OnGUI(global::UnityEngine.Rect rect) { return default; }
        public void RemoveAll() {  }
        public void Remove(global::UnityEditor.SerializedProperty curve) {  }
        public void SetCurveState(global::UnityEditor.SerializedProperty curve, global::UnityEditor.Rendering.InspectorCurveEditor.CurveState state) {  }
        public void SetKeyframe(global::UnityEditor.SerializedProperty curve, int keyframeIndex, global::UnityEngine.Keyframe keyframe) {  }
        public partial struct CurveState
        {
            public global::UnityEngine.Color color;
            public bool editable;
            public float handleWidth;
            public bool loopInBounds;
            public uint minPointCount;
            public bool onlyShowHandlesOnSelection;
            public bool showNonEditableHandles;
            public bool visible;
            public float width;
            public float zeroKeyConstantValue;
            public static global::UnityEditor.Rendering.InspectorCurveEditor.CurveState defaultState { get => default; }
        }
        public partial struct Selection
        {
            public global::UnityEditor.SerializedProperty curve;
            public global::System.Nullable<global::UnityEngine.Keyframe> keyframe;
            public int keyframeIndex;
            public Selection(global::UnityEditor.SerializedProperty curve, int keyframeIndex, global::System.Nullable<global::UnityEngine.Keyframe> keyframe) : this() {  }
        }
        public partial struct Settings
        {
            public global::UnityEngine.Rect bounds;
            public float curvePickingDistance;
            public float keyTimeClampingDistance;
            public global::UnityEngine.RectOffset padding;
            public global::UnityEngine.Color selectionColor;
            public static global::UnityEditor.Rendering.InspectorCurveEditor.Settings defaultSettings { get => default; }
        }
    }
}
