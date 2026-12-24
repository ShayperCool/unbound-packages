// Clean-room Unbound Shader Graph contract type.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace UnityEditor.Rendering.Fullscreen.ShaderGraph
{
    public partial class FullscreenMetaData : global::UnityEngine.ScriptableObject
    {
        [global::UnityEngine.SerializeField]
        private global::UnityEditor.Rendering.Fullscreen.ShaderGraph.FullscreenMode m_FullscreenMode;
    }
}
