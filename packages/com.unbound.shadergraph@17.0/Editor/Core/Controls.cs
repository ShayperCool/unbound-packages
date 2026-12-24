using UnityEditor.ShaderGraph.Internal;
using UnityEngine;

namespace UnityEditor.ShaderGraph
{
    public class FloatControl : IControl
    {
        private readonly float m_Value;
        public float value => m_Value;
        public FloatControl(float value) => m_Value = value;
        public ShaderGraphRequirements GetRequirements() => default(ShaderGraphRequirements);
    }

    public class ColorControl : IControl
    {
        private readonly Color m_Value;
        private readonly bool m_Hdr;
        public Color value => m_Value;
        public bool hdr => m_Hdr;
        public ColorControl(Color value, bool hdr)
        {
            m_Value = value;
            m_Hdr = hdr;
        }
        public ShaderGraphRequirements GetRequirements() => default(ShaderGraphRequirements);
    }

    public class ColorRGBAControl : IControl
    {
        private readonly Color m_Value;
        public Color value => m_Value;
        public ColorRGBAControl(Color value) => m_Value = value;
        public ShaderGraphRequirements GetRequirements() => default(ShaderGraphRequirements);
    }

    public class Vector2Control : IControl
    {
        private readonly Vector2 m_Value;
        public Vector2 value => m_Value;
        public Vector2Control(Vector2 value) => m_Value = value;
        public ShaderGraphRequirements GetRequirements() => default(ShaderGraphRequirements);
    }

    public class Vector3Control : IControl
    {
        private readonly Vector3 m_Value;
        public Vector3 value => m_Value;
        public Vector3Control(Vector3 value) => m_Value = value;
        public ShaderGraphRequirements GetRequirements() => default(ShaderGraphRequirements);
    }

    public class Vector4Control : IControl
    {
        private readonly Vector4 m_Value;
        public Vector4 value => m_Value;
        public Vector4Control(Vector4 value) => m_Value = value;
        public ShaderGraphRequirements GetRequirements() => default(ShaderGraphRequirements);
    }

    public class NormalControl : IControl
    {
        private readonly CoordinateSpace m_Space;
        public CoordinateSpace space => m_Space;
        public NormalControl(CoordinateSpace space) => m_Space = space;
        public ShaderGraphRequirements GetRequirements() => ShaderGraphRequirements.CreateForNormal(m_Space.ToNeededCoordinateSpace());
    }

    public class PositionControl : IControl
    {
        private readonly CoordinateSpace m_Space;
        public CoordinateSpace space => m_Space;
        public PositionControl(CoordinateSpace space) => m_Space = space;
        public ShaderGraphRequirements GetRequirements() => ShaderGraphRequirements.CreateForPosition(m_Space.ToNeededCoordinateSpace());
    }

    public class TangentControl : IControl
    {
        private readonly CoordinateSpace m_Space;
        public CoordinateSpace space => m_Space;
        public TangentControl(CoordinateSpace space) => m_Space = space;
        public ShaderGraphRequirements GetRequirements() => ShaderGraphRequirements.CreateForTangent(m_Space.ToNeededCoordinateSpace());
    }

    public class VertexColorControl : IControl
    {
        private readonly Color m_Value;
        public Color value => m_Value;
        public VertexColorControl(Color value) => m_Value = value;
        public ShaderGraphRequirements GetRequirements() => ShaderGraphRequirements.CreateForVertexColor();
    }
}

namespace UnityEditor.ShaderGraph.Internal
{
    public partial struct ShaderGraphRequirements
    {
        internal static ShaderGraphRequirements CreateForNormal(NeededCoordinateSpace space)
        {
            var r = default(ShaderGraphRequirements);
            r.m_RequiresNormal = space;
            return r;
        }

        internal static ShaderGraphRequirements CreateForPosition(NeededCoordinateSpace space)
        {
            var r = default(ShaderGraphRequirements);
            r.m_RequiresPosition = space;
            return r;
        }

        internal static ShaderGraphRequirements CreateForTangent(NeededCoordinateSpace space)
        {
            var r = default(ShaderGraphRequirements);
            r.m_RequiresTangent = space;
            return r;
        }

        internal static ShaderGraphRequirements CreateForVertexColor()
        {
            var r = default(ShaderGraphRequirements);
            r.m_RequiresVertexColor = true;
            return r;
        }
    }
}
