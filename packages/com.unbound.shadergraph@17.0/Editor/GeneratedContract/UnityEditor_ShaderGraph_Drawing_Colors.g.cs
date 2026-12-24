// Clean-room Unbound Shader Graph contract types.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace UnityEditor.ShaderGraph.Drawing.Colors
{
    [global::System.Serializable]
    public partial class CustomColorData : global::UnityEngine.ISerializationCallbackReceiver
    {
        [global::UnityEngine.SerializeField]
        private global::System.Collections.Generic.List<global::UnityEditor.Graphing.SerializationHelper.JSONSerializedElement> m_SerializableColors;
        public CustomColorData() { }
        public void OnAfterDeserialize() { }
        public void OnBeforeSerialize() { }
        public void Remove(string provider) { }
        public void Set(string provider, global::UnityEngine.Color color) { }
        public bool TryGetColor(string provider, out global::UnityEngine.Color color) { color = default; return default; }
    }

    [global::System.Serializable]
    public partial class SerializableUserColor
    {
        public string Key;
        public global::UnityEngine.Color Value;
    }

}
