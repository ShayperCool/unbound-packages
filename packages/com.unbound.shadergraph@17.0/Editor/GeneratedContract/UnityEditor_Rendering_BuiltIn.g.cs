// Clean-room Unbound Shader Graph contract types.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace UnityEditor.Rendering.BuiltIn
{
    public static partial class ShaderUtils
    {
        public enum ShaderID { Unknown = 0, SG_Lit = 1, SG_Unlit = 2, SG_SpriteUnlit = 3, SG_Canvas = 4 }
    }

}
