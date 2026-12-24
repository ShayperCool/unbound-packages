// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Polybrush;

namespace UnityEditor.Polybrush
{
    internal class ColorPalette : PolyAsset, IHasDefault
    {
        [SerializeField]
        internal Color current = Color.white;

        [SerializeField]
        internal List<Color> colors = new List<Color>();

        public void SetDefaultValues()
        {
            current = Color.white;
            colors = new List<Color>
            {
                Color.red,
                Color.green,
                Color.blue,
                Color.yellow,
                Color.cyan,
                Color.magenta,
                Color.white,
                Color.black
            };
        }

        internal void AddColor(Color color)
        {
            if (colors == null)
                colors = new List<Color>();
            colors.Add(color);
            current = color;
        }

        internal void RemoveColorAt(int index)
        {
            if (colors != null && index >= 0 && index < colors.Count)
                colors.RemoveAt(index);
        }
    }
}
