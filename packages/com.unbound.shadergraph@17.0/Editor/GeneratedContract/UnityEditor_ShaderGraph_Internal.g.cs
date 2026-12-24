// Clean-room Unbound Shader Graph contract types.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace UnityEditor.ShaderGraph.Internal
{
    public enum ColorMode
    {
        Default = 0,
        HDR = 1,
    }

    [global::System.Serializable]
    public enum ConcretePrecision
    {
        Single = 0,
        Half = 1,
    }

    public enum CoordinateSpace
    {
        Object = 0,
        View = 1,
        World = 2,
        Tangent = 3,
        AbsoluteWorld = 4,
        Screen = 5,
    }

    public enum EnumType
    {
        Enum = 0,
        CSharpEnum = 1,
        KeywordEnum = 2,
    }

    public enum FloatType
    {
        Default = 0,
        Slider = 1,
        Integer = 2,
        Enum = 3,
    }

    public partial struct GraphCode
    {
        public global::System.Collections.Generic.IEnumerable<global::UnityEditor.ShaderGraph.Internal.AbstractShaderProperty> properties;
        public string code { get => default; }
        public global::UnityEditor.ShaderGraph.Internal.ShaderGraphRequirements requirements { get => default; }
    }

    public enum GraphPrecision
    {
        Single = 0,
        Graph = 1,
        Half = 2,
    }

    [global::System.Flags]
    public enum HLSLDeclaration
    {
        DoNotDeclare = 0,
        Global = 1,
        UnityPerMaterial = 2,
        HybridPerInstance = 3,
    }

    public enum HLSLType
    {
        _float = 0,
        _float2 = 1,
        _float3 = 2,
        _float4 = 3,
        _matrix4x4 = 4,
        FirstObjectType = 5,
        _Texture2D = 5,
        _Texture3D = 6,
        _TextureCube = 7,
        _Texture2DArray = 8,
        _SamplerState = 9,
        _CUSTOM = 10,
    }

    public enum InterpolatorType
    {
        Normal = 0,
        BiTangent = 1,
        Tangent = 2,
        ViewDirection = 3,
        Position = 4,
        PositionPredisplacement = 5,
    }

    public static partial class KeywordDependentCollection
    {
        public partial interface IInstance
        {
            int permutationIndex { get; }
            global::UnityEditor.ShaderGraph.Internal.KeywordDependentCollection.KeywordPermutationInstanceType type { get; }
        }
        public partial interface ISet<IInstance>
        {
            int instanceCount { get; }
            global::System.Collections.Generic.IEnumerable<IInstance> instances { get; }
        }
        public enum KeywordPermutationInstanceType
        {
            Base = 0,
            Permutation = 1,
        }
    }

    public abstract partial class KeywordDependentCollection<TStorage, TAll, TAllPermutations, TForPermutation, TBase, TIInstance, TISet> where TStorage : new() where TAll : TISet where TAllPermutations : TISet where TForPermutation : TISet, TIInstance where TBase : TISet, TIInstance where TIInstance : global::UnityEditor.ShaderGraph.Internal.KeywordDependentCollection.IInstance where TISet : global::UnityEditor.ShaderGraph.Internal.KeywordDependentCollection.ISet<TIInstance>
    {
        public TAll all { get; }
        public TAllPermutations allPermutations { get; }
        public TBase baseInstance { get; }
        protected TStorage baseStorage { get; set; }
        public int permutationCount { get; }
        protected global::System.Collections.Generic.IEnumerable<TStorage> permutationStorages { get; }
        public TForPermutation this[int index] { get => default; }
        protected abstract TAllPermutations CreateAllPermutationsSmartPointer();
        protected abstract TAll CreateAllSmartPointer();
        protected abstract TBase CreateBaseSmartPointer();
        protected abstract TForPermutation CreateForPermutationSmartPointer(int index);
        protected TStorage GetOrCreateForPermutationIndex(int index) { return default; }
        protected void SetForPermutationIndex(int index, TStorage value) { }
    }

    [global::System.Flags]
    public enum NeededCoordinateSpace
    {
        None = 0,
        Object = 1,
        View = 2,
        World = 4,
        Tangent = 8,
        AbsoluteWorld = 16,
        Screen = 32,
    }

    [global::System.Serializable]
    public partial struct OutputMetadata
    {
        [global::UnityEngine.SerializeField]
        private int m_Index;
        [global::UnityEngine.SerializeField]
        private string m_ReferenceName;
        [global::UnityEngine.SerializeField]
        private int m_Id;
        public int id { get => default; }
        public int index { get => default; }
        public string referenceName { get => default; }
    }

    public enum PositionSource
    {
        Default = 0,
        Predisplacement = 1,
    }

    [global::UnityEditor.ShaderGraph.GenerationAPI]
    public enum PropertyType
    {
        Color = 0,
        Texture2D = 1,
        Texture2DArray = 2,
        Texture3D = 3,
        Cubemap = 4,
        Gradient = 5,
        Boolean = 6,
        Float = 7,
        Vector2 = 8,
        Vector3 = 9,
        Vector4 = 10,
        Matrix2 = 11,
        Matrix3 = 12,
        Matrix4 = 13,
        SamplerState = 14,
        VirtualTexture = 15,
        PropertyConnectionState = 16,
    }

    [global::System.Serializable]
    public sealed partial class SerializableCubemap : global::UnityEngine.ISerializationCallbackReceiver
    {
        [global::System.Serializable]
        public partial class CubemapHelper
        {
            public global::UnityEngine.Cubemap cubemap;
        }
        [global::System.Serializable]
        public partial class MinimalCubemapHelper
        {
            [global::System.Serializable]
            public partial class MinimalTextureRef
            {
                public string guid;
            }
            public global::UnityEditor.ShaderGraph.Internal.SerializableCubemap.MinimalCubemapHelper.MinimalTextureRef cubemap;
        }
        [global::UnityEngine.SerializeField]
        private string m_SerializedCubemap;
        [global::UnityEngine.SerializeField]
        private string m_Guid;
        public global::UnityEngine.Cubemap cubemap { get; set; }
        public SerializableCubemap() { }
        public void OnAfterDeserialize() { }
        public void OnBeforeSerialize() { }
    }

    [global::System.Serializable]
    public sealed partial class SerializableTexture : global::UnityEngine.ISerializationCallbackReceiver
    {
        [global::System.Serializable]
        public partial class MinimalTextureHelper
        {
            [global::System.Serializable]
            public partial class MinimalTextureRef
            {
                public string guid;
            }
            public global::UnityEditor.ShaderGraph.Internal.SerializableTexture.MinimalTextureHelper.MinimalTextureRef texture;
        }
        [global::System.Serializable]
        public partial class TextureHelper
        {
            public global::UnityEngine.Texture texture;
        }
        [global::UnityEngine.SerializeField]
        private string m_SerializedTexture;
        [global::UnityEngine.SerializeField]
        private string m_Guid;
        public global::UnityEngine.Texture texture { get; set; }
        public SerializableTexture() { }
        public void OnAfterDeserialize() { }
        public void OnBeforeSerialize() { }
    }

    [global::System.Serializable]
    public sealed partial class SerializableTextureArray : global::UnityEngine.ISerializationCallbackReceiver
    {
        [global::System.Serializable]
        public partial class MinimalTextureHelper
        {
            [global::System.Serializable]
            public partial class MinimalTextureRef
            {
                public string guid;
            }
            public global::UnityEditor.ShaderGraph.Internal.SerializableTextureArray.MinimalTextureHelper.MinimalTextureRef textureArray;
        }
        [global::System.Serializable]
        public partial class TextureHelper
        {
            public global::UnityEngine.Texture2DArray textureArray;
        }
        [global::UnityEngine.SerializeField]
        private string m_SerializedTexture;
        [global::UnityEngine.SerializeField]
        private string m_Guid;
        public global::UnityEngine.Texture2DArray textureArray { get; set; }
        public SerializableTextureArray() { }
        public void OnAfterDeserialize() { }
        public void OnBeforeSerialize() { }
    }

    [global::System.Serializable]
    public partial class SerializableVirtualTexture
    {
        [global::UnityEngine.SerializeField]
        public global::System.Collections.Generic.List<global::UnityEditor.ShaderGraph.Internal.SerializableVirtualTextureLayer> layers;
        [global::UnityEngine.SerializeField]
        public bool procedural;
        [global::UnityEngine.SerializeField]
        public global::UnityEditor.ShaderGraph.Internal.HLSLDeclaration shaderDeclaration;
    }

    [global::System.Serializable]
    public partial class SerializableVirtualTextureLayer
    {
        public string layerName;
        public string layerRefName;
        public global::UnityEditor.ShaderGraph.Internal.SerializableTexture layerTexture;
        public global::UnityEditor.ShaderGraph.Internal.LayerTextureType layerTextureType;
    }

    [global::System.Serializable]
    public partial struct TextureInfo
    {
        public global::UnityEngine.Rendering.TextureDimension dimension;
        public string name;
        public global::UnityEngine.Texture texture;
        public int instanceID { get => default; }
        public TextureInfo(string name, global::UnityEngine.Texture texture, global::UnityEngine.Rendering.TextureDimension dimension) { this = default; }
    }

    public enum UVChannel
    {
        UV0 = 0,
        UV1 = 1,
        UV2 = 2,
        UV3 = 3,
    }

}
