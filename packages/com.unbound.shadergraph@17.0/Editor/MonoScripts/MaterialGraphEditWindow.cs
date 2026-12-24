// Clean-room Unbound Shader Graph contract type.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace UnityEditor.ShaderGraph.Drawing
{
    public partial class MaterialGraphEditWindow : global::UnityEditor.EditorWindow
    {
        [global::UnityEngine.SerializeField]
        private string m_Selected;
        [global::UnityEngine.SerializeField]
        private global::UnityEditor.Graphing.GraphObject m_GraphObject;
        [global::UnityEngine.SerializeField]
        private string m_LastSerializedFileContents;
        [global::UnityEngine.SerializeField]
        private bool m_AssetMaybeChangedOnDisk;
        [global::UnityEngine.SerializeField]
        private bool m_AssetMaybeDeleted;
    }
}
