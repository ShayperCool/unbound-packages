// Clean-room Unbound Shader Graph contract types.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace UnityEditor.Graphing
{
    [global::System.Serializable]
    public partial class GraphDrawingData : global::UnityEngine.ISerializationCallbackReceiver
    {
        [global::UnityEngine.SerializeField]
        private global::System.Collections.Generic.List<string> m_SerializableSelection;
        public virtual void OnBeforeSerialize() { }
        public virtual void OnAfterDeserialize() { }
    }

    public enum ModificationScope
    {
        Nothing = 0,
        Node = 1,
        Graph = 2,
        Topological = 3,
        Layout = 4,
    }

    public static partial class SerializationHelper
    {
        [global::System.Serializable]
        public partial class JSONSerializedElement
        {
            [global::UnityEngine.SerializeField]
            public global::UnityEditor.Graphing.SerializationHelper.TypeSerializationInfo typeInfo;
            [global::UnityEngine.SerializeField]
            public string JSONnodeData;
        }
        [global::System.Serializable]
        public partial class TypeSerializationInfo
        {
            [global::UnityEngine.SerializeField]
            public string fullName;
        }
    }

    public enum SlotType
    {
        Input = 0,
        Output = 1,
    }

}
