// Clean-room Unbound VectorGraphics UIElements VectorImage Bridge (MIT License)
using UnityEngine;
using UnityEngine.UIElements;

namespace Unity.VectorGraphics
{
    internal struct VectorImageVertexData
    {
        public Vector3 Position;
        public Color32 Tint;
        public Vector2 UV;
        public uint SettingIndex;
    }

    internal struct VectorImageGradientSettingData
    {
        public int GradientType; // 0 = Linear, 1 = Radial
        public int AddressMode;  // 0 = Wrap, 1 = Clamp, 2 = Mirror
        public Vector2 RadialFocus;
        public RectInt Location;
    }

    internal static partial class InternalBridge
    {
        internal static VectorImage BuildVectorImage(
            Texture2D atlas,
            VectorImageVertexData[] vertices,
            ushort[] indices,
            VectorImageGradientSettingData[] settings,
            Vector2 size)
        {
            var vi = ScriptableObject.CreateInstance<VectorImage>();
            vi.version = 0;
            vi.atlas = atlas;
            vi.size = size;

            if (vertices != null)
            {
                var viVerts = new VectorImageVertex[vertices.Length];
                for (int i = 0; i < vertices.Length; i++)
                {
                    viVerts[i] = new VectorImageVertex
                    {
                        position = vertices[i].Position,
                        tint = vertices[i].Tint,
                        uv = vertices[i].UV,
                        settingIndex = vertices[i].SettingIndex
                    };
                }
                vi.vertices = viVerts;
            }
            else
            {
                vi.vertices = new VectorImageVertex[0];
            }

            vi.indices = indices ?? new ushort[0];

            if (settings != null)
            {
                var viSettings = new GradientSettings[settings.Length];
                for (int i = 0; i < settings.Length; i++)
                {
                    viSettings[i] = new GradientSettings
                    {
                        gradientType = settings[i].GradientType == 1 ? GradientType.Radial : GradientType.Linear,
                        addressMode = (UnityEngine.UIElements.AddressMode)settings[i].AddressMode,
                        radialFocus = settings[i].RadialFocus,
                        location = settings[i].Location
                    };
                }
                vi.settings = viSettings;
            }
            else
            {
                vi.settings = new GradientSettings[0];
            }

            return vi;
        }
    }
}
