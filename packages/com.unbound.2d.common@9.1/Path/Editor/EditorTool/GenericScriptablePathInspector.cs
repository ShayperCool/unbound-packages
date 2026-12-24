using UnityEngine;

namespace UnityEditor.U2D.Common.Path
{
    internal class GenericScriptablePathInspector<U, T> : ScriptablePathInspector
        where U : ScriptableData<T>
    {
        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();
            DoCustomDataInspector();
        }

        protected void DoCustomDataInspector()
        {
            if (target is GenericScriptablePath<T> genericPath && genericPath.selection != null && genericPath.selection.Count > 0)
            {
                EditorGUILayout.LabelField("Selected Points", genericPath.selection.Count.ToString());
            }
        }
    }
}
