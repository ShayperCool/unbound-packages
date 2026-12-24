#if UNITY_EDITOR
using System;

namespace UnityEditor.Tilemaps
{
    [AttributeUsage(AttributeTargets.Method)]
    public class CreateTileFromPaletteAttribute : Attribute
    {
        public CreateTileFromPaletteAttribute()
        {
        }
    }
}
#endif
