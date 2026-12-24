// Clean-room Unbound Shader Graph contract type.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace UnityEditor.Graphing
{
    public partial class GraphObject : global::UnityEngine.ScriptableObject, global::UnityEngine.ISerializationCallbackReceiver
    {
        [global::UnityEngine.SerializeField]
        private global::UnityEditor.Graphing.SerializationHelper.JSONSerializedElement m_SerializedGraph;
        [global::UnityEngine.SerializeField]
        private int m_SerializedVersion;
        [global::UnityEngine.SerializeField]
        private bool m_IsDirty;
        [global::UnityEngine.SerializeField]
        private bool m_IsSubGraph;
        [global::UnityEngine.SerializeField]
        private string m_AssetGuid;
        public virtual void OnBeforeSerialize() { }
        public virtual void OnAfterDeserialize() { }
    }
}
