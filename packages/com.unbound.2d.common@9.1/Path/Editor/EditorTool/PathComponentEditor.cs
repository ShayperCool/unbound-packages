using UnityEditor.EditorTools;
using UnityEngine;

namespace UnityEditor.U2D.Common.Path
{
    internal abstract class PathComponentEditor<T> : Editor where T : ScriptablePath
    {
        protected bool DoEditButton<U>(GUIContent icon, string label) where U : PathEditorTool<T>
        {
            bool isActive = ToolManager.activeToolType == typeof(U);
            EditorGUI.BeginChangeCheck();
            bool toggled = GUILayout.Toggle(isActive, icon ?? new GUIContent(label), GUI.skin.button);
            if (EditorGUI.EndChangeCheck())
            {
                if (toggled)
                    ToolManager.SetActiveTool<U>();
                else
                    ToolManager.RestorePreviousTool();
            }
            return toggled;
        }

        protected void DoOpenEndedInspector<U>(SerializedProperty isOpenEndedProperty) where U : PathEditorTool<T>
        {
            if (isOpenEndedProperty != null)
            {
                EditorGUILayout.PropertyField(isOpenEndedProperty);
            }
        }

        protected void DoPathInspector<U>() where U : PathEditorTool<T>
        {
            if (ToolManager.activeToolType != typeof(U))
                return;
            EditorGUILayout.HelpBox("Editing 2D Path", MessageType.None);
        }
    }
}
