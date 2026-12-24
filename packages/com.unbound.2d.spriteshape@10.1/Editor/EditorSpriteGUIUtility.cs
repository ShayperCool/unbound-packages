using UnityEngine;

namespace UnityEditor.U2D
{
    internal static class EditorSpriteGUIUtility
    {
        private static Material s_SpriteMaterial;

        internal static Material spriteMaterial
        {
            get
            {
                if (s_SpriteMaterial == null)
                {
                    var shader = Shader.Find("Hidden/InternalSpritesInspector");
                    if (shader != null)
                    {
                        s_SpriteMaterial = new Material(shader)
                        {
                            hideFlags = HideFlags.HideAndDontSave
                        };
                    }
                }
                return s_SpriteMaterial;
            }
        }
    }
}
