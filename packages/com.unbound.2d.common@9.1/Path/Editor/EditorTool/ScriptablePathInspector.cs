using UnityEngine;

namespace UnityEditor.U2D.Common.Path
{
    internal class ScriptablePathInspector : Editor
    {
        public override void OnInspectorGUI()
        {
            if (target is ScriptablePath path)
            {
                EditorGUILayout.LabelField("Points", path.pointCount.ToString());
            }
        }
    }
}
