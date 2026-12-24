#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.U2D.Aseprite
{
    internal class AsepriteImporterEditorExternalData : ScriptableObject
    {
        public List<TextureImporterPlatformSettings> platformSettings = new List<TextureImporterPlatformSettings>();
    }
}
#endif
