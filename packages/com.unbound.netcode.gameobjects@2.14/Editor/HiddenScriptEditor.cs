using System;
using UnityEditor;
using UnityEngine;

namespace Unity.Netcode.Editor
{
    public class HiddenScriptEditor : UnityEditor.Editor
    {
        public HiddenScriptEditor() { }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DrawPropertiesExcluding(serializedObject, "m_Script");
            serializedObject.ApplyModifiedProperties();
        }
    }

    [CustomEditor(typeof(Components.NetworkAnimator), true)]
    public class NetworkAnimatorEditor : HiddenScriptEditor
    {
        public NetworkAnimatorEditor() { }
    }

#if COM_UNITY_MODULES_PHYSICS
    [CustomEditor(typeof(Components.NetworkRigidbody), true)]
    public class NetworkRigidbodyEditor : HiddenScriptEditor
    {
        public NetworkRigidbodyEditor() { }
    }
#endif

#if COM_UNITY_MODULES_PHYSICS2D
    [CustomEditor(typeof(Components.NetworkRigidbody2D), true)]
    public class NetworkRigidbody2DEditor : HiddenScriptEditor
    {
        public NetworkRigidbody2DEditor() { }
    }
#endif

    [CustomEditor(typeof(Transports.UTP.UnityTransport), true)]
    public class UnityTransportEditor : HiddenScriptEditor
    {
        public UnityTransportEditor() { }

        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();
        }
    }
}
