// Clean-room Unbound Shader Graph VFX asset contract type.
using System;
using System.Collections.Generic;
using UnityEditor.Graphing;
using UnityEditor.ShaderGraph.CodeGen;
using UnityEngine;
using UnityEngine.Rendering;

namespace UnityEditor.ShaderGraph.Internal
{
    public sealed partial class ShaderGraphVfxAsset : ScriptableObject, ISerializationCallbackReceiver
    {
        public const int AlphaSlotId = 4;
        public const int AlphaThresholdSlotId = 7;
        public const int BaseColorSlotId = 1;
        public const int ColorSlotId = 6;
        public const int EmissiveSlotId = 5;
        public const int MetallicSlotId = 2;
        public const int NormalSlotId = 8;
        public const int SmoothnessSlotId = 3;

        public bool alphaClipping;
        public bool generatesWithShaderGraph;
        public bool lit;

        [SerializeField] internal ShaderStageCapability[] m_PropertiesStages;
        [SerializeField] internal GraphCompilationResult compilationResult;
        [SerializeField] internal ShaderGraphRequirements[] portRequirements;
        [SerializeField] private string m_EvaluationFunctionName;
        [SerializeField] private string m_InputStructName;
        [SerializeField] private string m_OutputStructName;
        [SerializeField] private ConcretePrecision m_ConcretePrecision;
        [SerializeField, HideInInspector] private SerializationHelper.JSONSerializedElement m_SerializedVfxAssetData;
        [SerializeField] internal IntArray[] outputPropertyIndices;
        [SerializeField] private OutputMetadata[] m_Outputs;
        [SerializeField] private TextureInfo[] m_TextureInfos;

        [NonSerialized] private readonly List<ShaderInput> m_Properties = new List<ShaderInput>();
        [NonSerialized] private readonly List<AbstractShaderProperty> m_VertexProperties = new List<AbstractShaderProperty>();
        [NonSerialized] private readonly List<AbstractShaderProperty> m_FragmentProperties = new List<AbstractShaderProperty>();

        public string evaluationFunctionName => m_EvaluationFunctionName ?? string.Empty;
        public string inputStructName => m_InputStructName ?? string.Empty;
        public string outputStructName => m_OutputStructName ?? string.Empty;
        public List<ShaderInput> properties => m_Properties;
        public List<AbstractShaderProperty> vertexProperties => m_VertexProperties;
        public List<AbstractShaderProperty> fragmentProperties => m_FragmentProperties;
        public IEnumerable<TextureInfo> textureInfos => m_TextureInfos ?? Array.Empty<TextureInfo>();

        public ShaderGraphVfxAsset() { }

        [Serializable]
        private struct SerializedPropertyEntry
        {
            public string typeName;
            public string displayName;
            public string referenceName;
            public bool generatePropertyBlock;
            public bool hidden;
            public bool isHdrColor;
            public float floatValue;
            public bool boolValue;
            public Color colorValue;
            public Vector4 vectorValue;
            public Vector2 rangeValues;
            public int floatType;
            public int defaultTexType;
            public string defaultTexGuid;
            public int stage;
        }

        [Serializable]
        private class SerializedPropertyList
        {
            public List<SerializedPropertyEntry> entries = new List<SerializedPropertyEntry>();
        }

        internal void InitializeFromParsedGraph(ParsedGraph parsed, ParsedTarget vfxTarget, List<TextureInfo> texInfos)
        {
            generatesWithShaderGraph = vfxTarget != null && vfxTarget.PipelineKind != TargetPipelineKind.VFX;
            lit = vfxTarget != null && (
                vfxTarget.SubTargetKind == SubTargetKind.Lit ||
                vfxTarget.SubTargetKind == SubTargetKind.SpriteLit ||
                vfxTarget.SubTargetKind == SubTargetKind.SpriteCustomLit ||
                vfxTarget.SubTargetKind == SubTargetKind.SixWay);
            alphaClipping = vfxTarget != null && vfxTarget.AlphaClip;
            m_TextureInfos = texInfos != null ? texInfos.ToArray() : Array.Empty<TextureInfo>();

            m_Properties.Clear();
            m_VertexProperties.Clear();
            m_FragmentProperties.Clear();

            var serialized = new SerializedPropertyList();
            var stages = new List<ShaderStageCapability>();
            var propStages = ComputePropertyStages(parsed);

            if (parsed != null && parsed.Properties != null)
            {
                for (int i = 0; i < parsed.Properties.Count; i++)
                {
                    var p = parsed.Properties[i];
                    if (p == null)
                        continue;

                    ShaderStageCapability stage = ShaderStageCapability.Fragment;
                    if (!string.IsNullOrEmpty(p.ObjectId) && propStages.TryGetValue(p.ObjectId, out var traced) && traced != ShaderStageCapability.None)
                        stage = traced;

                    var entry = new SerializedPropertyEntry
                    {
                        typeName = p.TypeName ?? string.Empty,
                        displayName = p.DisplayName ?? string.Empty,
                        referenceName = p.ReferenceName ?? string.Empty,
                        generatePropertyBlock = p.GeneratePropertyBlock,
                        hidden = p.Hidden,
                        isHdrColor = p.IsHdrColor,
                        floatValue = p.FloatValue,
                        boolValue = p.BoolValue,
                        colorValue = p.ColorValue,
                        vectorValue = p.VectorValue,
                        rangeValues = p.RangeValues,
                        floatType = p.FloatType,
                        defaultTexType = p.DefaultTexType,
                        defaultTexGuid = p.DefaultTexGuid ?? string.Empty,
                        stage = (int)stage,
                    };

                    var shaderProp = CreateShaderPropertyFromEntry(entry);
                    if (shaderProp == null)
                        continue;

                    serialized.entries.Add(entry);
                    stages.Add(stage);
                    m_Properties.Add(shaderProp);
                    if (shaderProp.generatePropertyBlock && !shaderProp.hidden)
                    {
                        if ((stage & ShaderStageCapability.Vertex) != 0)
                            m_VertexProperties.Add(shaderProp);
                        if ((stage & ShaderStageCapability.Fragment) != 0)
                            m_FragmentProperties.Add(shaderProp);
                    }
                }
            }

            m_PropertiesStages = stages.ToArray();
            m_SerializedVfxAssetData = new SerializationHelper.JSONSerializedElement
            {
                JSONnodeData = JsonUtility.ToJson(serialized),
            };
        }

        private static Dictionary<string, ShaderStageCapability> ComputePropertyStages(ParsedGraph parsed)
        {
            var result = new Dictionary<string, ShaderStageCapability>(StringComparer.Ordinal);
            if (parsed == null)
                return result;

            TraceStageProperties(parsed, parsed.VertexBlocks, ShaderStageCapability.Vertex, result);
            TraceStageProperties(parsed, parsed.FragmentBlocks, ShaderStageCapability.Fragment, result);
            return result;
        }

        private static void TraceStageProperties(
            ParsedGraph parsed,
            List<ParsedNode> rootBlocks,
            ShaderStageCapability stageFlag,
            Dictionary<string, ShaderStageCapability> stages)
        {
            if (rootBlocks == null || rootBlocks.Count == 0 || parsed.IncomingEdges == null || parsed.NodesById == null)
                return;

            var visited = new HashSet<string>(StringComparer.Ordinal);
            var stack = new Stack<ParsedNode>();
            for (int i = 0; i < rootBlocks.Count; i++)
            {
                if (rootBlocks[i] != null && !string.IsNullOrEmpty(rootBlocks[i].ObjectId) && visited.Add(rootBlocks[i].ObjectId))
                    stack.Push(rootBlocks[i]);
            }

            while (stack.Count > 0)
            {
                var node = stack.Pop();
                if (string.Equals(node.ShortTypeName, "PropertyNode", StringComparison.Ordinal) && !string.IsNullOrEmpty(node.PropertyRefId))
                {
                    if (stages.TryGetValue(node.PropertyRefId, out var cur))
                        stages[node.PropertyRefId] = cur | stageFlag;
                    else
                        stages[node.PropertyRefId] = stageFlag;
                }

                if (node.Slots == null)
                    continue;

                for (int i = 0; i < node.Slots.Count; i++)
                {
                    var slot = node.Slots[i];
                    if (slot == null || slot.SlotType != 0)
                        continue;
                    if (parsed.IncomingEdges.TryGetValue((node.ObjectId, slot.Id), out var src) &&
                        !string.IsNullOrEmpty(src.outNodeId) &&
                        visited.Add(src.outNodeId) &&
                        parsed.NodesById.TryGetValue(src.outNodeId, out var srcNode) &&
                        srcNode != null)
                    {
                        stack.Push(srcNode);
                    }
                }
            }
        }

        private static AbstractShaderProperty CreateShaderPropertyFromEntry(SerializedPropertyEntry entry)
        {
            string tn = entry.typeName ?? string.Empty;
            AbstractShaderProperty prop;
            if (tn.Contains("ColorShaderProperty"))
            {
                var c = new ColorShaderProperty
                {
                    value = entry.colorValue,
                    colorMode = entry.isHdrColor ? ColorMode.HDR : ColorMode.Default,
                };
                prop = c;
            }
            else if (tn.Contains("BooleanShaderProperty"))
            {
                prop = new BooleanShaderProperty { value = entry.boolValue };
            }
            else if (tn.Contains("Vector1ShaderProperty") || tn.Contains("IntegerShaderProperty"))
            {
                prop = new Vector1ShaderProperty
                {
                    value = entry.floatValue,
                    floatType = (FloatType)entry.floatType,
                    rangeValues = entry.rangeValues,
                };
            }
            else if (tn.Contains("Vector2ShaderProperty"))
            {
                prop = new Vector2ShaderProperty { value = entry.vectorValue };
            }
            else if (tn.Contains("Vector3ShaderProperty"))
            {
                prop = new Vector3ShaderProperty { value = entry.vectorValue };
            }
            else if (tn.Contains("Vector4ShaderProperty"))
            {
                prop = new Vector4ShaderProperty { value = entry.vectorValue };
            }
            else if (tn.Contains("Texture2DArrayShaderProperty"))
            {
                Texture loaded = LoadDefaultTexture(entry.defaultTexGuid);
                prop = new Texture2DArrayShaderProperty
                {
                    value = new SerializableTextureArray { textureArray = loaded as Texture2DArray },
                };
            }
            else if (tn.Contains("Texture3DShaderProperty"))
            {
                Texture loaded = LoadDefaultTexture(entry.defaultTexGuid);
                prop = new Texture3DShaderProperty
                {
                    value = new SerializableTexture { texture = loaded },
                };
            }
            else if (tn.Contains("CubemapShaderProperty"))
            {
                Texture loaded = LoadDefaultTexture(entry.defaultTexGuid);
                prop = new CubemapShaderProperty
                {
                    value = new SerializableCubemap { cubemap = loaded as Cubemap },
                };
            }
            else if (tn.Contains("Texture2DShaderProperty") || tn.Contains("TextureShaderProperty"))
            {
                Texture loaded = LoadDefaultTexture(entry.defaultTexGuid);
                var texProp = new Texture2DShaderProperty
                {
                    defaultType = (Texture2DShaderProperty.DefaultType)entry.defaultTexType,
                    value = new SerializableTexture { texture = loaded },
                };
                prop = texProp;
            }
            else if (tn.Contains("Matrix2ShaderProperty"))
            {
                prop = new Matrix2ShaderProperty { value = Matrix4x4.identity };
            }
            else if (tn.Contains("Matrix3ShaderProperty"))
            {
                prop = new Matrix3ShaderProperty { value = Matrix4x4.identity };
            }
            else if (tn.Contains("Matrix4ShaderProperty"))
            {
                prop = new Matrix4ShaderProperty { value = Matrix4x4.identity };
            }
            else if (tn.Contains("GradientShaderProperty"))
            {
                prop = new GradientShaderProperty { value = new Gradient() };
            }
            else
            {
                // Skip non-VFX/unsupported properties (SamplerStateShaderProperty, VirtualTextureShaderProperty, etc.)
                return null;
            }

            prop.displayName = string.IsNullOrEmpty(entry.displayName) ? entry.referenceName : entry.displayName;
            prop.SetDefaultReferenceName(entry.referenceName);
            prop.overrideReferenceName = entry.referenceName;
            prop.generatePropertyBlock = entry.generatePropertyBlock;
            prop.hidden = entry.hidden;
            return prop;
        }

        private static Texture LoadDefaultTexture(string guid)
        {
            if (string.IsNullOrEmpty(guid))
                return null;
            try
            {
                string texPath = AssetDatabase.GUIDToAssetPath(guid);
                return !string.IsNullOrEmpty(texPath) ? AssetDatabase.LoadAssetAtPath<Texture>(texPath) : null;
            }
            catch
            {
                return null;
            }
        }

        public GraphCode GetCode(OutputMetadata[] outputs)
        {
            return default;
        }

        public OutputMetadata GetOutput(int id)
        {
            if (m_Outputs != null)
            {
                for (int i = 0; i < m_Outputs.Length; i++)
                {
                    if (m_Outputs[i].id == id)
                        return m_Outputs[i];
                }
            }
            return default;
        }

        public bool HasOutput(int id)
        {
            if (m_Outputs != null)
            {
                for (int i = 0; i < m_Outputs.Length; i++)
                {
                    if (m_Outputs[i].id == id)
                        return true;
                }
            }
            return false;
        }

        void ISerializationCallbackReceiver.OnAfterDeserialize() => OnAfterDeserialize();
        void ISerializationCallbackReceiver.OnBeforeSerialize() => OnBeforeSerialize();

        public void OnBeforeSerialize() { }

        public void OnAfterDeserialize()
        {
            m_Properties.Clear();
            m_VertexProperties.Clear();
            m_FragmentProperties.Clear();

            string json = m_SerializedVfxAssetData != null ? m_SerializedVfxAssetData.JSONnodeData : null;
            if (string.IsNullOrEmpty(json))
                return;

            try
            {
                var list = JsonUtility.FromJson<SerializedPropertyList>(json);
                if (list == null || list.entries == null)
                    return;

                for (int i = 0; i < list.entries.Count; i++)
                {
                    var entry = list.entries[i];
                    var prop = CreateShaderPropertyFromEntry(entry);
                    if (prop == null)
                        continue;

                    m_Properties.Add(prop);
                    if (prop.generatePropertyBlock && !prop.hidden)
                    {
                        var stage = (ShaderStageCapability)entry.stage;
                        if ((stage & ShaderStageCapability.Vertex) != 0)
                            m_VertexProperties.Add(prop);
                        if ((stage & ShaderStageCapability.Fragment) != 0)
                            m_FragmentProperties.Add(prop);
                    }
                }
            }
            catch
            {
            }
        }
    }
}
