using System;
using UnityEditor;
using UnityEngine;

namespace Unity.Netcode.Editor
{
    [CanEditMultipleObjects]
    public class NetcodeEditorBase<TT> : UnityEditor.Editor where TT : MonoBehaviour
    {
        public NetcodeEditorBase() { }

        public virtual void OnEnable()
        {
        }

        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();
        }

        protected void DrawFoldOutGroup<T>(Type type, Action displayProperties, bool expanded, Action<bool> setExpandedProperty)
        {
            bool next = EditorGUILayout.BeginFoldoutHeaderGroup(expanded, type != null ? type.Name : typeof(T).Name);
            if (next != expanded)
            {
                setExpandedProperty?.Invoke(next);
            }
            if (next)
            {
                displayProperties?.Invoke();
            }
            EditorGUILayout.EndFoldoutHeaderGroup();
        }
    }
}
