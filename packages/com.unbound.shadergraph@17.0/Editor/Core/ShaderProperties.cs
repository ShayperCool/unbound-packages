using System;
using System.Collections.Generic;
using UnityEditor.ShaderGraph.Serialization;
using UnityEngine;

namespace UnityEditor.ShaderGraph.Internal
{
    [Serializable]
    public abstract class ShaderInput : JsonObject
    {
        [SerializeField] private string m_Name;
        [SerializeField] private bool m_GeneratePropertyBlock = true;
        [SerializeField] private string m_DefaultReferenceName;
        [SerializeField] private string m_OverrideReferenceName;
        [SerializeField] protected int m_DismissedVersion;

        public virtual bool allowedInMainGraph => true;
        public virtual bool allowedInSubGraph => true;

        public int dismissedUpdateVersion
        {
            get => m_DismissedVersion;
            set => m_DismissedVersion = value;
        }

        public string displayName
        {
            get => m_Name;
            set => m_Name = value;
        }

        public bool generatePropertyBlock
        {
            get => m_GeneratePropertyBlock;
            set => m_GeneratePropertyBlock = value;
        }

        internal bool isExposed
        {
            get => m_GeneratePropertyBlock;
            set => m_GeneratePropertyBlock = value;
        }

        public string overrideReferenceName
        {
            get => m_OverrideReferenceName;
            set => m_OverrideReferenceName = value;
        }

        public string referenceName => string.IsNullOrEmpty(m_OverrideReferenceName) ? m_DefaultReferenceName : m_OverrideReferenceName;
        public virtual string referenceNameForEditing => referenceName;

        internal void SetDefaultReferenceName(string name)
        {
            m_DefaultReferenceName = name;
        }

        public virtual string GetOldDefaultReferenceName() => m_DefaultReferenceName ?? string.Empty;
        public bool IsUsingNewDefaultRefName() => string.IsNullOrEmpty(m_OverrideReferenceName);
        public bool IsUsingOldDefaultRefName() => !string.IsNullOrEmpty(m_OverrideReferenceName) && m_OverrideReferenceName == GetOldDefaultReferenceName();

        public override void OnBeforeDeserialize()
        {
            base.OnBeforeDeserialize();
        }
    }

    [Serializable]
    public abstract class AbstractShaderProperty : ShaderInput
    {
        [SerializeField] private Precision m_Precision = Precision.Inherit;
        [SerializeField] public bool overrideHLSLDeclaration = false;
        [SerializeField] public HLSLDeclaration hlslDeclarationOverride = HLSLDeclaration.UnityPerMaterial;
        [SerializeField] private bool m_Hidden = false;

        private ConcretePrecision m_ConcretePrecision = ConcretePrecision.Single;
        private bool m_GpuInstanced;

        public ConcretePrecision concretePrecision => m_ConcretePrecision;

        public bool gpuInstanced
        {
            get => m_GpuInstanced;
            set => m_GpuInstanced = value;
        }

        public bool hidden
        {
            get => m_Hidden;
            set => m_Hidden = value;
        }

        public abstract PropertyType propertyType { get; }

        internal virtual string GetHLSLVariableName(bool isSubgraphProperty = false, GenerationMode mode = GenerationMode.ForReals)
        {
            return referenceName ?? string.Empty;
        }

        public virtual string GetPropertyTypeString()
        {
            switch (propertyType)
            {
                case PropertyType.Color: return "Color";
                case PropertyType.Texture2D: return "Texture2D";
                case PropertyType.Texture2DArray: return "Texture2DArray";
                case PropertyType.Texture3D: return "Texture3D";
                case PropertyType.Cubemap: return "Cubemap";
                case PropertyType.Gradient: return "Gradient";
                case PropertyType.Vector2: return "Vector2";
                case PropertyType.Vector3: return "Vector3";
                case PropertyType.Vector4: return "Vector4";
                case PropertyType.Float: return "Float";
                case PropertyType.Boolean: return "Boolean";
                case PropertyType.Matrix2: return "Matrix2";
                case PropertyType.Matrix3: return "Matrix3";
                case PropertyType.Matrix4: return "Matrix4";
                case PropertyType.SamplerState: return "SamplerState";
                case PropertyType.VirtualTexture: return "VirtualTexture";
                default: return propertyType.ToString();
            }
        }
    }

    [Serializable]
    public abstract class AbstractShaderProperty<T> : AbstractShaderProperty
    {
        [SerializeField] private T m_Value;

        public virtual T value
        {
            get => m_Value;
            set => m_Value = value;
        }
    }

    [Serializable]
    public abstract class VectorShaderProperty : AbstractShaderProperty<Vector4>
    {
    }

    [Serializable]
    [FormerName("UnityEditor.ShaderGraph.BooleanShaderProperty")]
    [BlackboardInputInfo(4, null)]
    public sealed class BooleanShaderProperty : AbstractShaderProperty<bool>
    {
        public BooleanShaderProperty()
        {
            displayName = "Boolean";
        }

        public override PropertyType propertyType => PropertyType.Boolean;
    }

    [Serializable]
    [FormerName("UnityEditor.ShaderGraph.Vector1ShaderProperty")]
    [BlackboardInputInfo(0, "Float")]
    public sealed class Vector1ShaderProperty : AbstractShaderProperty<float>
    {
        [SerializeField] private FloatType m_FloatType = FloatType.Default;
        [SerializeField] private Vector2 m_RangeValues = new Vector2(0f, 1f);

        private EnumType m_EnumType = EnumType.Enum;
        private Type m_CSharpEnumType;
        private List<string> m_EnumNames = new List<string>();
        private List<int> m_EnumValues = new List<int>();

        public Vector1ShaderProperty()
        {
            displayName = "Float";
        }

        public override int latestVersion => 1;
        public override PropertyType propertyType => PropertyType.Float;

        public override float value
        {
            get => base.value;
            set => base.value = value;
        }

        public FloatType floatType
        {
            get => m_FloatType;
            set => m_FloatType = value;
        }

        public Vector2 rangeValues
        {
            get => m_RangeValues;
            set => m_RangeValues = value;
        }

        public EnumType enumType
        {
            get => m_EnumType;
            set => m_EnumType = value;
        }

        public Type cSharpEnumType
        {
            get => m_CSharpEnumType;
            set => m_CSharpEnumType = value;
        }

        public List<string> enumNames
        {
            get => m_EnumNames;
            set => m_EnumNames = value ?? new List<string>();
        }

        public List<int> enumValues
        {
            get => m_EnumValues;
            set => m_EnumValues = value ?? new List<int>();
        }

        public override void OnAfterDeserialize(string json)
        {
            base.OnAfterDeserialize(json);
            if (m_EnumNames == null) m_EnumNames = new List<string>();
            if (m_EnumValues == null) m_EnumValues = new List<int>();
        }
    }

    [Serializable]
    [FormerName("UnityEditor.ShaderGraph.Vector2ShaderProperty")]
    [BlackboardInputInfo(1, "Vector2")]
    public sealed class Vector2ShaderProperty : VectorShaderProperty
    {
        public Vector2ShaderProperty()
        {
            displayName = "Vector2";
        }

        public override int latestVersion => 1;
        public override PropertyType propertyType => PropertyType.Vector2;

        public override void OnAfterDeserialize(string json)
        {
            base.OnAfterDeserialize(json);
        }
    }

    [Serializable]
    [FormerName("UnityEditor.ShaderGraph.Vector3ShaderProperty")]
    [BlackboardInputInfo(2, "Vector3")]
    public sealed class Vector3ShaderProperty : VectorShaderProperty
    {
        public Vector3ShaderProperty()
        {
            displayName = "Vector3";
        }

        public override int latestVersion => 1;
        public override PropertyType propertyType => PropertyType.Vector3;

        public override void OnAfterDeserialize(string json)
        {
            base.OnAfterDeserialize(json);
        }
    }

    [Serializable]
    [FormerName("UnityEditor.ShaderGraph.Vector4ShaderProperty")]
    [BlackboardInputInfo(3, "Vector4")]
    public sealed class Vector4ShaderProperty : VectorShaderProperty
    {
        public Vector4ShaderProperty()
        {
            displayName = "Vector4";
        }

        public override int latestVersion => 1;
        public override PropertyType propertyType => PropertyType.Vector4;

        public override void OnAfterDeserialize(string json)
        {
            base.OnAfterDeserialize(json);
        }
    }

    [Serializable]
    [FormerName("UnityEditor.ShaderGraph.ColorShaderProperty")]
    [BlackboardInputInfo(10, "Color")]
    public sealed class ColorShaderProperty : AbstractShaderProperty<Color>
    {
        public const int deprecatedVersion = 2;
        [SerializeField] public bool isMainColor;
        [SerializeField] private ColorMode m_ColorMode = ColorMode.Default;

        public ColorShaderProperty()
        {
            displayName = "Color";
            value = Color.white;
        }

        public override int latestVersion => 3;
        public override PropertyType propertyType => PropertyType.Color;

        public ColorMode colorMode
        {
            get => m_ColorMode;
            set => m_ColorMode = value;
        }

        public override string GetOldDefaultReferenceName() => "Color_" + objectId;

        public override void OnAfterDeserialize(string json)
        {
            base.OnAfterDeserialize(json);
        }
    }

    [Serializable]
    [FormerName("UnityEditor.ShaderGraph.TextureShaderProperty")]
    [BlackboardInputInfo(20, "Texture2D")]
    public class Texture2DShaderProperty : AbstractShaderProperty<SerializableTexture>
    {
        public enum DefaultType
        {
            White = 0,
            Black = 1,
            Grey = 2,
            NormalMap = 3,
            LinearGrey = 4,
            Red = 5,
        }

        [SerializeField] public bool isMainTexture;
        [SerializeField] public bool useTilingAndOffset;
        [SerializeField] public bool isHDR;
        [SerializeField] private bool m_Modifiable = true;
        [SerializeField] private DefaultType m_DefaultType = DefaultType.White;

        public Texture2DShaderProperty()
        {
            displayName = "Texture2D";
            value = new SerializableTexture();
        }

        public override PropertyType propertyType => PropertyType.Texture2D;

        public DefaultType defaultType
        {
            get => m_DefaultType;
            set => m_DefaultType = value;
        }

        public bool modifiable
        {
            get => m_Modifiable;
            set => m_Modifiable = value;
        }
    }

    [Serializable]
    [FormerName("UnityEditor.ShaderGraph.Texture2DArrayShaderProperty")]
    [BlackboardInputInfo(21, "Texture2DArray")]
    public class Texture2DArrayShaderProperty : AbstractShaderProperty<SerializableTextureArray>
    {
        [SerializeField] public bool isHDR;
        [SerializeField] private bool m_Modifiable = true;

        public Texture2DArrayShaderProperty()
        {
            displayName = "Texture2DArray";
            value = new SerializableTextureArray();
        }

        public override PropertyType propertyType => PropertyType.Texture2DArray;
    }

    [Serializable]
    [FormerName("UnityEditor.ShaderGraph.Texture3DShaderProperty")]
    [BlackboardInputInfo(22, "Texture3D")]
    public sealed class Texture3DShaderProperty : AbstractShaderProperty<SerializableTexture>
    {
        [SerializeField] public bool isHDR;
        [SerializeField] private bool m_Modifiable = true;

        public Texture3DShaderProperty()
        {
            displayName = "Texture3D";
            value = new SerializableTexture();
        }

        public override PropertyType propertyType => PropertyType.Texture3D;

        public bool modifiable
        {
            get => m_Modifiable;
            set => m_Modifiable = value;
        }
    }

    [Serializable]
    [FormerName("UnityEditor.ShaderGraph.CubemapShaderProperty")]
    [BlackboardInputInfo(23, "Cubemap")]
    public sealed class CubemapShaderProperty : AbstractShaderProperty<SerializableCubemap>
    {
        [SerializeField] public bool isHDR;
        [SerializeField] private bool m_Modifiable = true;

        public CubemapShaderProperty()
        {
            displayName = "Cubemap";
            value = new SerializableCubemap();
        }

        public override PropertyType propertyType => PropertyType.Cubemap;
    }

    public static class LightmappingShaderProperties
    {
        public class LightmapTextureArrayProperty : Texture2DArrayShaderProperty
        {
            public LightmapTextureArrayProperty()
            {
                hidden = true;
                generatePropertyBlock = false;
            }
        }

        public static readonly LightmapTextureArrayProperty kLightmapsArray = new LightmapTextureArrayProperty
        {
            displayName = "unity_Lightmaps",
            overrideReferenceName = "unity_Lightmaps",
            overrideHLSLDeclaration = true,
            hlslDeclarationOverride = HLSLDeclaration.Global,
        };

        public static readonly LightmapTextureArrayProperty kLightmapsIndirectionArray = new LightmapTextureArrayProperty
        {
            displayName = "unity_LightmapsInd",
            overrideReferenceName = "unity_LightmapsInd",
            overrideHLSLDeclaration = true,
            hlslDeclarationOverride = HLSLDeclaration.Global,
        };

        public static readonly LightmapTextureArrayProperty kShadowMasksArray = new LightmapTextureArrayProperty
        {
            displayName = "unity_ShadowMasks",
            overrideReferenceName = "unity_ShadowMasks",
            overrideHLSLDeclaration = true,
            hlslDeclarationOverride = HLSLDeclaration.Global,
        };
    }

    public static class MipmapStreamingShaderProperties
    {
        public sealed class MipmapStreamingShaderProperty : Texture2DShaderProperty
        {
            public MipmapStreamingShaderProperty()
            {
                hidden = true;
                generatePropertyBlock = false;
            }
        }

        public static readonly MipmapStreamingShaderProperty kDebugTex = new MipmapStreamingShaderProperty
        {
            displayName = "_MipmapStreamingDebugTex",
            overrideReferenceName = "_MipmapStreamingDebugTex",
            overrideHLSLDeclaration = true,
            hlslDeclarationOverride = HLSLDeclaration.Global,
        };
    }
}
