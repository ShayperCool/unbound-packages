#if HAS_VFX_GRAPH
using UnityEditor;
using UnityEngine;

namespace UnityEditor.VFX.URP
{
    internal class VFXShaderGraphGUI : BaseShaderGUI
    {
        public override void OnGUI(MaterialEditor materialEditorIn, MaterialProperty[] properties)
        {
            base.OnGUI(materialEditorIn, properties);
        }
    }
}
#endif
