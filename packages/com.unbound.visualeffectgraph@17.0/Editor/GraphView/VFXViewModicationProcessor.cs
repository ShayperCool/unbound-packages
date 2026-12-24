using System;

namespace UnityEditor.VFX.UI
{
    [Obsolete("Unexpected public API VFXViewModicationProcessor : Use a custom UnityEditor.AssetModificationProcessor")]
    public class VFXViewModicationProcessor : AssetModificationProcessor
    {
        public static bool assetMoved;

        public VFXViewModicationProcessor()
        {
        }
    }
}
