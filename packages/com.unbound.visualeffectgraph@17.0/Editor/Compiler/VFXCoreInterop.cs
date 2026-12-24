using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using UnityEditor.ShaderGraph;
using UnityEditor.ShaderGraph.Internal;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.VFX;
using VFXTaskType = UnityEditor.VFX.VFXTaskType;

namespace UnityEditor.VFX
{
    [Serializable]
    internal class SerializableType : ISerializationCallbackReceiver
    {
        [SerializeField]
        private string m_SerializableType;

        [NonSerialized]
        private Type m_Type;

        public string text => m_SerializableType;

        public Type Type
        {
            get
            {
                if (m_Type == null && !string.IsNullOrEmpty(m_SerializableType))
                    m_Type = ResolveType(m_SerializableType);
                return m_Type;
            }
            set
            {
                m_Type = value;
                m_SerializableType = value != null ? value.AssemblyQualifiedName : string.Empty;
            }
        }

        public static Type ResolveType(string assemblyQualified)
        {
            if (string.IsNullOrEmpty(assemblyQualified))
                return null;
            var t = Type.GetType(assemblyQualified, false);
            if (t != null)
                return t;
            int comma = assemblyQualified.IndexOf(',');
            string shortName = comma >= 0 ? assemblyQualified.Substring(0, comma).Trim() : assemblyQualified.Trim();
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                t = asm.GetType(shortName, false);
                if (t != null)
                    return t;
            }
            return null;
        }

        public void OnBeforeSerialize()
        {
            if (m_Type != null)
                m_SerializableType = m_Type.AssemblyQualifiedName;
        }

        public void OnAfterDeserialize()
        {
            m_Type = null;
        }
    }

    [Serializable]
    internal class VFXSerializableObject
    {
        [SerializeField]
        private SerializableType m_Type = new SerializableType();

        [SerializeField]
        private string m_SerializableObject;

        public Type type => m_Type?.Type;
        public string typeName => m_Type?.text ?? string.Empty;
        public string rawJson => m_SerializableObject ?? string.Empty;

        public object Get()
        {
            var t = type;
            if (t == null)
                return null;
            string s = m_SerializableObject ?? string.Empty;
            if (t == typeof(float))
                return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float fv) ? fv : 0f;
            if (t == typeof(int))
                return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int iv) ? iv : 0;
            if (t == typeof(uint))
                return uint.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out uint uv) ? uv : 0u;
            if (t == typeof(bool))
                return bool.TryParse(s, out bool bv) && bv;
            if (t == typeof(string))
                return s;
            if (t.IsEnum)
                return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int ev) ? Enum.ToObject(t, ev) : Activator.CreateInstance(t);
            if (typeof(UnityEngine.Object).IsAssignableFrom(t))
                return ResolveUnityObjectFromJson(s, t);
            if (string.IsNullOrWhiteSpace(s))
                return t.IsValueType ? Activator.CreateInstance(t) : null;
            try
            {
                if (t == typeof(AnimationCurve))
                    return ParseAnimationCurveJson(s);
                if (t == typeof(Gradient))
                    return ParseGradientJson(s);
                return JsonUtility.FromJson(s, t);
            }
            catch
            {
                return t.IsValueType ? Activator.CreateInstance(t) : null;
            }
        }

        [Serializable]
        private struct ObjectRefWrapper
        {
            public ObjectRefInner obj;
        }

        [Serializable]
        private struct ObjectRefInner
        {
            public long fileID;
            public string guid;
            public int type;
        }

        private static UnityEngine.Object ResolveUnityObjectFromJson(string json, Type targetType)
        {
            if (string.IsNullOrWhiteSpace(json))
                return null;
            try
            {
                // Extract guid from {"obj":{"fileID":...,"guid":"..."}}
                int gIdx = json.IndexOf("\"guid\"", StringComparison.Ordinal);
                if (gIdx >= 0)
                {
                    int colon = json.IndexOf(':', gIdx + 6);
                    int q1 = colon >= 0 ? json.IndexOf('"', colon + 1) : -1;
                    int q2 = q1 >= 0 ? json.IndexOf('"', q1 + 1) : -1;
                    if (q1 >= 0 && q2 > q1)
                    {
                        string guid = json.Substring(q1 + 1, q2 - q1 - 1);
                        if (!string.IsNullOrEmpty(guid))
                        {
                            string path = AssetDatabase.GUIDToAssetPath(guid);
                            if (!string.IsNullOrEmpty(path))
                            {
                                var asset = AssetDatabase.LoadAssetAtPath(path, targetType);
                                if (asset != null)
                                    return asset;
                                return AssetDatabase.LoadMainAssetAtPath(path);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[VFX] Failed to resolve serialized UnityEngine.Object reference: {ex.Message}");
            }
            return null;
        }

        [Serializable]
        private struct CurveJsonWrapper
        {
            public CurveKeyJson[] frames;
            public int preWrapMode;
            public int postWrapMode;
        }

        [Serializable]
        private struct CurveKeyJson
        {
            public float time;
            public float value;
            public float inTangent;
            public float outTangent;
            public int tangentMode;
            public int weightedMode;
            public float inWeight;
            public float outWeight;
        }

        private static AnimationCurve ParseAnimationCurveJson(string json)
        {
            var w = JsonUtility.FromJson<CurveJsonWrapper>(json);
            var curve = new AnimationCurve();
            if (w.frames != null && w.frames.Length > 0)
            {
                var keys = new Keyframe[w.frames.Length];
                for (int i = 0; i < w.frames.Length; i++)
                {
                    var f = w.frames[i];
                    keys[i] = new Keyframe(f.time, f.value, f.inTangent, f.outTangent, f.inWeight, f.outWeight);
                }
                curve.keys = keys;
            }
            if (w.preWrapMode != 0)
                curve.preWrapMode = (WrapMode)w.preWrapMode;
            if (w.postWrapMode != 0)
                curve.postWrapMode = (WrapMode)w.postWrapMode;
            return curve;
        }

        [Serializable]
        private struct GradientJsonWrapper
        {
            public GradientColorKeyJson[] colorKeys;
            public GradientAlphaKeyJson[] alphaKeys;
            public int mode;
        }

        [Serializable]
        private struct GradientColorKeyJson
        {
            public Color color;
            public float time;
        }

        [Serializable]
        private struct GradientAlphaKeyJson
        {
            public float alpha;
            public float time;
        }

        private static Gradient ParseGradientJson(string json)
        {
            var w = JsonUtility.FromJson<GradientJsonWrapper>(json);
            var g = new Gradient();
            if (w.colorKeys != null && w.alphaKeys != null)
            {
                var cks = new GradientColorKey[w.colorKeys.Length];
                for (int i = 0; i < w.colorKeys.Length; i++)
                    cks[i] = new GradientColorKey(w.colorKeys[i].color, w.colorKeys[i].time);
                var aks = new GradientAlphaKey[w.alphaKeys.Length];
                for (int i = 0; i < w.alphaKeys.Length; i++)
                    aks[i] = new GradientAlphaKey(w.alphaKeys[i].alpha, w.alphaKeys[i].time);
                g.SetKeys(cks, aks);
            }
            g.mode = (GradientMode)w.mode;
            return g;
        }
    }

    [Serializable]
    internal class VFXMaterialSerializedSettings : ISerializationCallbackReceiver
    {
        [SerializeField]
        private List<string> m_PropertyNames = new List<string>();

        [SerializeField]
        private List<float> m_PropertyValues = new List<float>();

        [SerializeField]
        private int renderQueue = -1;

        public int RenderQueue => renderQueue;

        public bool TryGetFloat(string propertyName, Material defaultMaterial, out float value)
        {
            if (m_PropertyNames != null && m_PropertyValues != null)
            {
                int count = Math.Min(m_PropertyNames.Count, m_PropertyValues.Count);
                for (int i = 0; i < count; i++)
                {
                    if (string.Equals(m_PropertyNames[i], propertyName, StringComparison.Ordinal))
                    {
                        value = m_PropertyValues[i];
                        return true;
                    }
                }
            }
            if (defaultMaterial != null && defaultMaterial.HasProperty(propertyName))
            {
                value = defaultMaterial.GetFloat(propertyName);
                return true;
            }
            value = 0f;
            return false;
        }

        public void OnBeforeSerialize() { }
        public void OnAfterDeserialize() { }
    }

    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    internal sealed class VFXInfoAttribute : Attribute
    {
        public string category;
        public bool experimental;
        public Type type;
        public Type variantProvider;
        public string[] synonyms;
    }

    [AttributeUsage(AttributeTargets.Field)]
    internal sealed partial class VFXSettingAttribute : Attribute
    {
        [Flags]
        public enum VisibleFlags
        {
            None = 0,
            InInspector = 1 << 0,
            InGraph = 1 << 1,
            Default = InInspector,
            All = InInspector | InGraph
        }

        public VisibleFlags visibleFlags;

        public VFXSettingAttribute(VisibleFlags visibleFlags = VisibleFlags.Default)
        {
            this.visibleFlags = visibleFlags;
        }
    }

    internal interface IVFXMultiMeshOutput
    {
        uint meshCount { get; }
        bool lodEnabled { get; }
    }

    internal static partial class VFXPlanarPrimitiveHelper
    {
        public static VFXTaskType GetTaskType(VFXPrimitiveType type)
        {
            switch (type)
            {
                case VFXPrimitiveType.Triangle: return VFXTaskType.ParticleTriangleOutput;
                case VFXPrimitiveType.Octagon: return VFXTaskType.ParticleOctagonOutput;
                default: return VFXTaskType.ParticleQuadOutput;
            }
        }

        public static string GetShaderDefine(VFXPrimitiveType type)
        {
            switch (type)
            {
                case VFXPrimitiveType.Triangle: return "VFX_PRIMITIVE_TRIANGLE";
                case VFXPrimitiveType.Octagon: return "VFX_PRIMITIVE_OCTAGON";
                default: return "VFX_PRIMITIVE_QUAD";
            }
        }
    }

    internal struct VFXPropertyWithValue
    {
        public string name;
        public Type type;
        public object defaultValue;

        public VFXPropertyWithValue(string name, Type type, object defaultValue = null)
        {
            this.name = name;
            this.type = type;
            this.defaultValue = defaultValue;
        }
    }

    internal class VFXExpression
    {
        public VFXValueType valueType;

        public static Type TypeToType(VFXValueType type)
        {
            switch (type)
            {
                case VFXValueType.Float: return typeof(float);
                case VFXValueType.Float2: return typeof(Vector2);
                case VFXValueType.Float3: return typeof(Vector3);
                case VFXValueType.Float4: return typeof(Vector4);
                case VFXValueType.Int32: return typeof(int);
                case VFXValueType.Uint32: return typeof(uint);
                case VFXValueType.Boolean: return typeof(bool);
                case VFXValueType.Matrix4x4: return typeof(Matrix4x4);
                case VFXValueType.Texture2D: return typeof(Texture2D);
                case VFXValueType.Texture2DArray: return typeof(Texture2DArray);
                case VFXValueType.Texture3D: return typeof(Texture3D);
                case VFXValueType.TextureCube: return typeof(Cubemap);
                case VFXValueType.TextureCubeArray: return typeof(CubemapArray);
                case VFXValueType.Curve: return typeof(AnimationCurve);
                case VFXValueType.ColorGradient: return typeof(Gradient);
                case VFXValueType.Mesh: return typeof(Mesh);
                case VFXValueType.Buffer: return typeof(GraphicsBuffer);
                case VFXValueType.SkinnedMeshRenderer: return typeof(SkinnedMeshRenderer);
                default: return null;
            }
        }
    }

    internal class VFXShaderGraphInputs
    {
        public Dictionary<string, VFXExpression> fragInputs = new Dictionary<string, VFXExpression>();
    }

    internal class VFXTaskCompiledData
    {
        public VFXShaderGraphInputs SGInputs = new VFXShaderGraphInputs();
    }

    internal partial interface IRequireVFXContext
    {
        void ConfigureContextData(VFXContext context, VFXTaskCompiledData data);
    }

    internal static partial class VFXSubTarget
    {
        public static readonly Dictionary<Type, ShaderValueType> kVFXShaderValueTypeMap = new Dictionary<Type, ShaderValueType>
        {
            { typeof(float), ShaderValueType.Float },
            { typeof(Vector2), ShaderValueType.Float2 },
            { typeof(Vector3), ShaderValueType.Float3 },
            { typeof(Vector4), ShaderValueType.Float4 },
            { typeof(Color), ShaderValueType.Float4 },
            { typeof(int), ShaderValueType.Integer },
            { typeof(uint), ShaderValueType.Uint },
            { typeof(bool), ShaderValueType.Boolean },
            { typeof(Matrix4x4), ShaderValueType.Matrix4 },
        };

        public static void GetFields(ref TargetFieldContext context, VFXContext vfxContext)
        {
            context.AddField(Fields.GraphVFX);
        }

        public static SubShaderDescriptor PostProcessSubShader(SubShaderDescriptor subShaderDescriptor, VFXContext vfxContext, VFXTaskCompiledData data)
        {
            return subShaderDescriptor;
        }
    }

    internal class VFXGenericShaderGraphMaterialGUI : ShaderGUI
    {
    }

    internal static class VFXSRPLibrary
    {
        private static VFXSRPBinder s_CurrentBinder;
        private static Type s_LastRPType;

        public static VFXSRPBinder currentSRPBinder
        {
            get
            {
                var rpAsset = GraphicsSettings.currentRenderPipeline;
                var rpType = rpAsset != null ? rpAsset.GetType() : null;
                if (s_CurrentBinder != null && rpType == s_LastRPType)
                    return s_CurrentBinder;

                s_LastRPType = rpType;
                s_CurrentBinder = ResolveBinder(rpType?.Name);
                return s_CurrentBinder;
            }
        }

        private static VFXSRPBinder ResolveBinder(string rpTypeName)
        {
            if (!string.IsNullOrEmpty(rpTypeName))
            {
                foreach (var t in TypeCache.GetTypesDerivedFrom<VFXSRPBinder>())
                {
                    if (t.IsAbstract || t.IsGenericType)
                        continue;
                    try
                    {
                        var inst = (VFXSRPBinder)Activator.CreateInstance(t);
                        if (string.Equals(inst.SRPAssetTypeStr, rpTypeName, StringComparison.Ordinal))
                            return inst;
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning($"[VFX] Failed to instantiate VFXSRPBinder '{t.FullName}': {ex.Message}");
                    }
                }
            }
            return new VFXBuiltInRPBinder();
        }
    }

    internal abstract partial class VFXAbstractRenderedOutput
    {
        public bool isBlendModeOpaque => blendMode == BlendMode.Opaque;
        public virtual VFXTaskType taskType => VFXTaskType.ParticleQuadOutput;
        public virtual string name => GetType().Name;
        public virtual string codeGeneratorTemplate => string.Empty;
        public virtual bool supportsUV => true;
        public virtual bool isLitShader => false;
        protected virtual bool bypassExposure => true;
        public virtual IEnumerable<string> additionalDefines => Array.Empty<string>();
        protected virtual IEnumerable<VFXPropertyWithValue> inputProperties => Array.Empty<VFXPropertyWithValue>();

        public virtual void OnEnable()
        {
        }

        protected string RenderPipeTemplate(string fileName)
        {
            var binder = VFXSRPLibrary.currentSRPBinder;
            return $"{binder.templatePath}/Templates/{fileName}.template";
        }

        protected IEnumerable<VFXPropertyWithValue> PropertiesFromType(string typeName)
        {
            var nested = GetType().GetNestedType(typeName, BindingFlags.Public | BindingFlags.NonPublic);
            if (nested == null)
                yield break;
            object instance = null;
            try
            {
                instance = Activator.CreateInstance(nested);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[VFX] Failed to construct nested property container '{nested.FullName}': {ex.Message}");
            }
            foreach (var f in nested.GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                object defVal = instance != null ? f.GetValue(instance) : null;
                yield return new VFXPropertyWithValue(f.Name, f.FieldType, defVal);
            }
        }
    }

    internal abstract partial class VFXAbstractParticleOutput
    {
        [NonSerialized]
        protected bool isStrip;

        protected VFXAbstractParticleOutput(bool strip = false)
        {
            isStrip = strip;
        }
    }

    internal abstract partial class VFXShaderGraphParticleOutput
    {
        protected VFXShaderGraphParticleOutput(bool strip = false) : base(strip)
        {
        }
    }
}
