// Clean-room Unbound Shader Graph contract types.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace UnityEditor.ShaderGraph.Serialization
{
    [global::System.Serializable]
    public partial class FakeJsonObject
    {
        [global::UnityEngine.SerializeField]
        private string m_Type;
        [global::UnityEngine.SerializeField]
        private string m_ObjectId;
        public string id { get; set; }
        public string type { get; set; }
        public FakeJsonObject() { }
        public void Reset() { }
    }

}
