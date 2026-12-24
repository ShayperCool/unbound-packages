// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering
{
    public static partial class CoreEditorUtils
    {
        public static global::UnityEngine.Rendering.GraphicsDeviceType[] buildTargets
        {
            get => global::UnityEditor.PlayerSettings.GetGraphicsAPIs(global::UnityEditor.EditorUserBuildSettings.activeBuildTarget);
        }
        public static void AddAdditionalData<T, AdditionalT>(global::UnityEngine.GameObject go, global::System.Action<AdditionalT> initDefault = default) where T : global::UnityEngine.Component where AdditionalT : global::UnityEngine.Component {  }
        public static void CheckOutFile(bool VCSEnabled, global::UnityEngine.Object mat) {  }
        public static void ColorFieldLinear(global::UnityEditor.SerializedProperty property, global::UnityEngine.GUIContent label) {  }
        public static global::UnityEngine.Texture2D CreateColoredTexture2D(global::UnityEngine.Color color, string textureName)
        {
            var tex = new global::UnityEngine.Texture2D(1, 1, global::UnityEngine.TextureFormat.RGBA32, false)
            {
                name = textureName ?? string.Empty
            };
            tex.SetPixel(0, 0, color);
            tex.Apply();
            return tex;
        }
        public static global::UnityEngine.GameObject CreateGameObject(string name, global::UnityEngine.Object context)
        {
            var go = new global::UnityEngine.GameObject(name ?? "GameObject");
            if (context is global::UnityEngine.GameObject parentGo)
                go.transform.SetParent(parentGo.transform, false);
            return go;
        }
        public static global::UnityEngine.GameObject CreateGameObject(global::UnityEngine.GameObject parent, string name, params global::System.Type[] types)
        {
            var go = types != null && types.Length > 0
                ? new global::UnityEngine.GameObject(name ?? "GameObject", types)
                : new global::UnityEngine.GameObject(name ?? "GameObject");
            if (parent != null)
                go.transform.SetParent(parent.transform, false);
            return go;
        }
        public static void DrawEnumPopup(global::UnityEditor.SerializedProperty property, global::System.Type type, global::UnityEngine.GUIContent label = default) {  }
        public static void DrawEnumPopup<TEnum>(global::UnityEngine.Rect rect, global::UnityEngine.GUIContent label, global::UnityEditor.SerializedProperty serializedProperty) where TEnum : global::System.Enum {  }
        public static void DrawFixMeBox(string message, global::System.Action action) {  }
        public static void DrawFixMeBox(string message, global::UnityEditor.MessageType messageType, global::System.Action action) {  }
        public static void DrawFixMeBox(string message, global::UnityEditor.MessageType messageType, string buttonLabel, global::System.Action action) {  }
        public static void DrawFixMeBox(global::UnityEngine.GUIContent message, global::System.Action action) {  }
        public static void DrawFixMeBox(global::UnityEngine.GUIContent message, string buttonLabel, global::System.Action action) {  }
        public static void DrawFoldoutEndSplitter(bool isBoxed = false) {  }
        public static bool DrawHeaderFoldout(string title, bool state, bool isBoxed = false, global::System.Func<bool> hasMoreOptions = default, global::System.Action toggleMoreOption = default, bool isTitleHeader = false, string documentationURL = "", global::System.Action<global::UnityEngine.Vector2> contextAction = default, global::System.Action<global::UnityEditor.GenericMenu> customMenuContextAction = default) { return default; }
        public static bool DrawHeaderFoldout(global::UnityEngine.GUIContent title, bool state, bool isBoxed = false, global::System.Func<bool> hasMoreOptions = default, global::System.Action toggleMoreOptions = default, bool isTitleHeader = false, string documentationURL = "", global::System.Action<global::UnityEngine.Vector2> contextAction = default, global::System.Action<global::UnityEditor.GenericMenu> customMenuContextAction = default) { return default; }
        public static bool DrawHeaderFoldout(global::UnityEngine.Rect backgroundRect, global::UnityEngine.GUIContent title, bool state, bool isBoxed = false, global::System.Func<bool> hasMoreOptions = default, global::System.Action toggleMoreOptions = default, bool isTitleHeader = false, string documentationURL = "", global::System.Action<global::UnityEngine.Vector2> contextAction = default, global::System.Action<global::UnityEditor.GenericMenu> customMenuContextAction = default) { return default; }
        public static bool DrawHeaderToggleFoldout(global::UnityEngine.GUIContent title, bool foldoutExpanded, global::UnityEditor.SerializedProperty toggleProperty, global::System.Action<global::UnityEngine.Vector2> contextAction, global::System.Func<bool> hasMoreOptions, global::System.Action toggleMoreOptions, string documentationURL) { return default; }
        public static bool DrawHeaderToggle(string title, global::UnityEditor.SerializedProperty group, global::UnityEditor.SerializedProperty activeField, global::System.Action<global::UnityEngine.Vector2> contextAction = default, global::System.Func<bool> hasMoreOptions = default, global::System.Action toggleMoreOptions = default, string documentationURL = default, global::System.Action<global::UnityEditor.GenericMenu> customMenuContextAction = default, bool isBoxed = false, bool isTitleHeader = false, bool shouldUpdate = true) { return default; }
        public static bool DrawHeaderToggle(global::UnityEngine.GUIContent title, global::UnityEditor.SerializedProperty group, global::UnityEditor.SerializedProperty activeField, global::System.Action<global::UnityEngine.Vector2> contextAction = default, global::System.Func<bool> hasMoreOptions = default, global::System.Action toggleMoreOptions = default, string documentationURL = default, global::System.Action<global::UnityEditor.GenericMenu> customMenuContextAction = default, bool isBoxed = false, bool isTitleHeader = false, bool shouldUpdate = true) { return default; }
        public static void DrawHeader(string title) {  }
        public static void DrawHeader(global::UnityEngine.GUIContent title) {  }
        public static void DrawMultipleFields(string label, global::UnityEditor.SerializedProperty[] ppts, global::UnityEngine.GUIContent[] labels) {  }
        public static void DrawMultipleFields(global::UnityEngine.GUIContent label, global::UnityEditor.SerializedProperty[] ppts, global::UnityEngine.GUIContent[] labels) {  }
        public static void DrawMultipleFields<T>(global::UnityEngine.GUIContent label, global::UnityEngine.GUIContent[] labels, T[] values) where T : struct {  }
        public static void DrawPopup(global::UnityEngine.GUIContent label, global::UnityEditor.SerializedProperty property, string[] options) {  }
        public static void DrawSectionHeader(global::UnityEngine.GUIContent title, string documentationURL = default, global::System.Action<global::UnityEngine.Vector2> contextAction = default, global::System.Func<bool> hasMoreOptions = default, global::System.Action toggleMoreOptions = default) {  }
        public static void DrawSplitter(bool isBoxed = false) {  }
        public static void DrawSplitter(global::UnityEngine.Rect rect, bool isBoxed = false) {  }
        public static bool DrawSubHeaderFoldout(string title, bool state, bool isBoxed = false) { return default; }
        public static bool DrawSubHeaderFoldout(string title, bool state, bool isBoxed = false, global::System.Func<bool> hasMoreOptions = default, global::System.Action toggleMoreOptions = default) { return default; }
        public static bool DrawSubHeaderFoldout(global::UnityEngine.GUIContent title, bool state, bool isBoxed = false) { return default; }
        public static bool DrawSubHeaderFoldout(global::UnityEngine.GUIContent title, bool state, bool isBoxed = false, global::System.Func<bool> hasMoreOptions = default, global::System.Action toggleMoreOptions = default) { return default; }
        public static void DrawVector6(global::UnityEngine.GUIContent label, global::UnityEditor.SerializedProperty positive, global::UnityEditor.SerializedProperty negative, global::UnityEngine.Vector3 min, global::UnityEngine.Vector3 max, global::UnityEngine.Color[] colors = default, global::UnityEditor.SerializedProperty multiplicator = default, bool allowIntersection = true) {  }
        public static string FindProperty<T, TValue>(global::System.Linq.Expressions.Expression<global::System.Func<T, TValue>> expr)
        {
            if (expr == null) return string.Empty;
            var parts = new global::System.Collections.Generic.List<string>();
            global::System.Linq.Expressions.Expression cur = expr.Body;
            while (cur != null)
            {
                if (cur is global::System.Linq.Expressions.UnaryExpression unary && unary.NodeType == global::System.Linq.Expressions.ExpressionType.Convert)
                {
                    cur = unary.Operand;
                    continue;
                }
                if (cur is global::System.Linq.Expressions.MemberExpression member)
                {
                    parts.Add(member.Member.Name);
                    cur = member.Expression;
                    continue;
                }
                break;
            }
            parts.Reverse();
            return string.Join(".", parts);
        }
        public static T[] GetAdditionalData<T>(global::UnityEngine.Object[] targets, global::System.Action<T> initDefault = default) where T : global::UnityEngine.Component { return default; }
        public static string GetCurrentProjectVersion() { return global::UnityEngine.Application.unityVersion; }
        public static void Highlight(string windowTitle, string text, global::UnityEditor.HighlightSearchMode mode = (global::UnityEditor.HighlightSearchMode)(1)) {  }
        public static global::UnityEngine.Texture2D LoadIcon(string path, string name, string extention = ".png") { return default; }
        public static void RemoveMaterialKeywords(global::UnityEngine.Material material)
        {
            if (material != null)
                material.shaderKeywords = global::System.Array.Empty<string>();
        }
    }
}
