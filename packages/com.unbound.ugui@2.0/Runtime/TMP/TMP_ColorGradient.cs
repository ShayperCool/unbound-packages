// Clean-room Unbound TMP_ColorGradient (MIT License)
using System;
using UnityEngine;

namespace TMPro
{
    [Serializable]
    public partial class TMP_ColorGradient : ScriptableObject
    {
        public ColorMode colorMode = ColorMode.FourCornersGradient;
        public Color topLeft = Color.white;
        public Color topRight = Color.white;
        public Color bottomLeft = Color.white;
        public Color bottomRight = Color.white;

        public TMP_ColorGradient()
        {
            colorMode = ColorMode.FourCornersGradient;
            topLeft = Color.white;
            topRight = Color.white;
            bottomLeft = Color.white;
            bottomRight = Color.white;
        }

        public TMP_ColorGradient(Color color)
        {
            colorMode = ColorMode.FourCornersGradient;
            topLeft = color;
            topRight = color;
            bottomLeft = color;
            bottomRight = color;
        }

        public TMP_ColorGradient(Color color0, Color color1, Color color2, Color color3)
        {
            colorMode = ColorMode.FourCornersGradient;
            topLeft = color0;
            topRight = color1;
            bottomLeft = color2;
            bottomRight = color3;
        }
    }
}
