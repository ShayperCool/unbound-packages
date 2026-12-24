using UnityEngine.U2D;

namespace UnityEditor.U2D
{
    [CustomEditor(typeof(CinemachinePixelPerfect))]
    [CanEditMultipleObjects]
    internal class CinemachinePixelPerfectEditor : Editor
    {
        private const string DeprecationMessage =
            "CinemachinePixelPerfect is now deprecated and doesn't function properly. " +
            "Instead, use the one from Cinemachine v2.4.0 or newer.";

        public override void OnInspectorGUI()
        {
            EditorGUILayout.HelpBox(DeprecationMessage, MessageType.Error);
        }
    }
}
