#if UNITY_EDITOR
using UnityEngine;

namespace UnityEditor.U2D.Aseprite
{
    internal interface IPaletteProvider
    {
        bool TryGetColor(int index, out Color32 color);
    }
}
#endif
