using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor.ShaderGraph.Internal;
using UnityEditor.ShaderGraph.Serialization;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnityEditor.ShaderGraph
{
    public class AssetCollection
    {
        [Flags]
        public enum Flags
        {
            SourceDependency = 1,
            ArtifactDependency = 2,
            IsSubGraph = 4,
            IncludeInExportPackage = 8,
        }

        private readonly Dictionary<GUID, Flags> m_Assets = new Dictionary<GUID, Flags>();

        public AssetCollection() { }

        public void AddAssetDependency(GUID assetGUID, Flags flags)
        {
            if (m_Assets.TryGetValue(assetGUID, out var existing))
                m_Assets[assetGUID] = existing | flags;
            else
                m_Assets[assetGUID] = flags;
        }

        public IReadOnlyDictionary<GUID, Flags> assets => m_Assets;
    }

    public class PassCollection : IEnumerable<PassCollection.Item>
    {
        public class Item : IConditional
        {
            public PassDescriptor descriptor { get; }
            public FieldCondition[] fieldConditions { get; }

            public Item(PassDescriptor descriptor, FieldCondition[] fieldConditions)
            {
                this.descriptor = descriptor;
                this.fieldConditions = fieldConditions;
            }
        }

        private readonly List<Item> m_Items = new List<Item>();

        public PassCollection() { }

        public PassCollection Add(PassDescriptor descriptor)
        {
            m_Items.Add(new Item(descriptor, null));
            return this;
        }

        public PassCollection Add(PassDescriptor descriptor, FieldCondition fieldCondition)
        {
            m_Items.Add(new Item(descriptor, new[] { fieldCondition }));
            return this;
        }

        public PassCollection Add(PassDescriptor descriptor, FieldCondition[] fieldConditions)
        {
            m_Items.Add(new Item(descriptor, fieldConditions));
            return this;
        }

        public PassCollection Add(PassCollection passes)
        {
            if (passes != null)
                m_Items.AddRange(passes.m_Items);
            return this;
        }

        public IEnumerator<Item> GetEnumerator() => m_Items.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => m_Items.GetEnumerator();
    }

    public class FieldCollection : IEnumerable<FieldCollection.Item>
    {
        public class Item
        {
            public FieldDescriptor field { get; }
            public Item(FieldDescriptor field) => this.field = field;
        }

        private readonly List<Item> m_Items = new List<Item>();

        public FieldCollection() { }

        public FieldCollection Add(FieldDescriptor field)
        {
            m_Items.Add(new Item(field));
            return this;
        }

        public FieldCollection Add(FieldCollection fields)
        {
            if (fields != null)
                m_Items.AddRange(fields.m_Items);
            return this;
        }

        public IEnumerator<Item> GetEnumerator() => m_Items.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => m_Items.GetEnumerator();
    }

    public class DefineCollection : IEnumerable<DefineCollection.Item>
    {
        public class Item : IConditional
        {
            public KeywordDescriptor descriptor { get; }
            public int index { get; }
            public FieldCondition[] fieldConditions { get; }

            public Item(KeywordDescriptor descriptor, int index, FieldCondition[] fieldConditions)
            {
                this.descriptor = descriptor;
                this.index = index;
                this.fieldConditions = fieldConditions;
            }
        }

        private readonly List<Item> m_Items = new List<Item>();

        public DefineCollection() { }

        public DefineCollection(DefineCollection defines)
        {
            if (defines != null)
                m_Items.AddRange(defines.m_Items);
        }

        public DefineCollection Add(KeywordDescriptor descriptor, int index)
        {
            m_Items.Add(new Item(descriptor, index, null));
            return this;
        }

        public DefineCollection Add(KeywordDescriptor descriptor, int index, FieldCondition fieldCondition)
        {
            m_Items.Add(new Item(descriptor, index, new[] { fieldCondition }));
            return this;
        }

        public DefineCollection Add(KeywordDescriptor descriptor, int index, FieldCondition[] fieldConditions)
        {
            m_Items.Add(new Item(descriptor, index, fieldConditions));
            return this;
        }

        public DefineCollection Add(DefineCollection defines)
        {
            if (defines != null)
                m_Items.AddRange(defines.m_Items);
            return this;
        }

        public IEnumerator<Item> GetEnumerator() => m_Items.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => m_Items.GetEnumerator();
    }

    public class KeywordCollection : IEnumerable<KeywordCollection.Item>
    {
        public class Item : IConditional
        {
            public KeywordDescriptor descriptor { get; }
            public FieldCondition[] fieldConditions { get; }

            public Item(KeywordDescriptor descriptor, FieldCondition[] fieldConditions)
            {
                this.descriptor = descriptor;
                this.fieldConditions = fieldConditions;
            }
        }

        private readonly List<Item> m_Items = new List<Item>();

        public KeywordCollection() { }

        public KeywordCollection Add(KeywordDescriptor descriptor)
        {
            m_Items.Add(new Item(descriptor, null));
            return this;
        }

        public KeywordCollection Add(KeywordDescriptor descriptor, FieldCondition fieldCondition)
        {
            m_Items.Add(new Item(descriptor, new[] { fieldCondition }));
            return this;
        }

        public KeywordCollection Add(KeywordDescriptor descriptor, FieldCondition[] fieldConditions)
        {
            m_Items.Add(new Item(descriptor, fieldConditions));
            return this;
        }

        public KeywordCollection Add(KeywordCollection keywords)
        {
            if (keywords != null)
                m_Items.AddRange(keywords.m_Items);
            return this;
        }

        public IEnumerator<Item> GetEnumerator() => m_Items.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => m_Items.GetEnumerator();
    }

    public partial class IncludeDescriptor
    {
        internal FieldCondition[] fieldConditions;
        internal string value => _path;
        internal IncludeLocation location => _location;
        internal bool shouldIncludeWithPragmas => _shouldIncludeWithPragmas;

        public IncludeDescriptor() { }

        internal IncludeDescriptor(string guid, string path, IncludeLocation location, FieldCondition[] conditions, bool withPragmas)
        {
            _guid = guid;
            _path = path;
            _location = location;
            fieldConditions = conditions;
            _shouldIncludeWithPragmas = withPragmas;
        }
    }

    [Serializable]
    public class IncludeCollection : IEnumerable<IncludeDescriptor>
    {
        [SerializeField] private List<IncludeDescriptor> includes = new List<IncludeDescriptor>();

        public IncludeCollection() { }

        public IncludeCollection AddInternal(string includeGUID, string includePath, IncludeLocation location, FieldCondition[] fieldConditions = null, bool shouldIncludeWithPragmas = false)
        {
            includes.Add(new IncludeDescriptor(includeGUID, includePath, location, fieldConditions, shouldIncludeWithPragmas));
            return this;
        }

        public IncludeCollection Add(string includePath, IncludeLocation location)
            => AddInternal(null, includePath, location, null, false);

        public IncludeCollection Add(string includePath, IncludeLocation location, bool shouldIncludeWithPragmas)
            => AddInternal(null, includePath, location, null, shouldIncludeWithPragmas);

        public IncludeCollection Add(string includePath, IncludeLocation location, FieldCondition fieldCondition)
            => AddInternal(null, includePath, location, new[] { fieldCondition }, false);

        public IncludeCollection Add(string includePath, IncludeLocation location, FieldCondition fieldCondition, bool shouldIncludeWithPragmas)
            => AddInternal(null, includePath, location, new[] { fieldCondition }, shouldIncludeWithPragmas);

        public IncludeCollection Add(string includePath, IncludeLocation location, FieldCondition[] fieldConditions)
            => AddInternal(null, includePath, location, fieldConditions, false);

        public IncludeCollection Add(string includePath, IncludeLocation location, FieldCondition[] fieldConditions, bool shouldIncludeWithPragmas)
            => AddInternal(null, includePath, location, fieldConditions, shouldIncludeWithPragmas);

        public IncludeCollection Add(IncludeCollection includes)
        {
            if (includes != null)
                this.includes.AddRange(includes.includes);
            return this;
        }

        public IEnumerator<IncludeDescriptor> GetEnumerator() => includes.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => includes.GetEnumerator();
    }

    public class PragmaCollection : IEnumerable<PragmaCollection.Item>
    {
        public class Item : IConditional
        {
            public PragmaDescriptor descriptor { get; }
            public FieldCondition[] fieldConditions { get; }

            public Item(PragmaDescriptor descriptor, FieldCondition[] fieldConditions)
            {
                this.descriptor = descriptor;
                this.fieldConditions = fieldConditions;
            }
        }

        private readonly List<Item> m_Items = new List<Item>();

        public PragmaCollection() { }

        public PragmaCollection Add(PragmaDescriptor descriptor)
        {
            m_Items.Add(new Item(descriptor, null));
            return this;
        }

        public PragmaCollection Add(PragmaDescriptor descriptor, FieldCondition fieldCondition)
        {
            m_Items.Add(new Item(descriptor, new[] { fieldCondition }));
            return this;
        }

        public PragmaCollection Add(PragmaDescriptor descriptor, FieldCondition[] fieldConditions)
        {
            m_Items.Add(new Item(descriptor, fieldConditions));
            return this;
        }

        public PragmaCollection Add(PragmaCollection pragmas)
        {
            if (pragmas != null)
                m_Items.AddRange(pragmas.m_Items);
            return this;
        }

        public IEnumerator<Item> GetEnumerator() => m_Items.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => m_Items.GetEnumerator();
    }

    public class RenderStateCollection : IEnumerable<RenderStateCollection.Item>
    {
        public class Item : IConditional
        {
            public RenderStateDescriptor descriptor { get; }
            public FieldCondition[] fieldConditions { get; }

            public Item(RenderStateDescriptor descriptor, FieldCondition[] fieldConditions)
            {
                this.descriptor = descriptor;
                this.fieldConditions = fieldConditions;
            }
        }

        private readonly List<Item> m_Items = new List<Item>();

        public RenderStateCollection() { }

        public RenderStateCollection Add(RenderStateDescriptor descriptor)
        {
            m_Items.Add(new Item(descriptor, null));
            return this;
        }

        public RenderStateCollection Add(RenderStateDescriptor descriptor, FieldCondition fieldCondition)
        {
            m_Items.Add(new Item(descriptor, new[] { fieldCondition }));
            return this;
        }

        public RenderStateCollection Add(RenderStateDescriptor descriptor, FieldCondition[] fieldConditions)
        {
            m_Items.Add(new Item(descriptor, fieldConditions));
            return this;
        }

        public RenderStateCollection Add(RenderStateCollection renderStates)
        {
            if (renderStates != null)
                m_Items.AddRange(renderStates.m_Items);
            return this;
        }

        public IEnumerator<Item> GetEnumerator() => m_Items.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => m_Items.GetEnumerator();
    }

    public class StructCollection : IEnumerable<StructCollection.Item>
    {
        public class Item : IConditional
        {
            public StructDescriptor descriptor { get; }
            public FieldCondition[] fieldConditions { get; }

            public Item(StructDescriptor descriptor, FieldCondition[] fieldConditions)
            {
                this.descriptor = descriptor;
                this.fieldConditions = fieldConditions;
            }
        }

        private readonly List<Item> m_Items = new List<Item>();

        public StructCollection() { }

        public StructCollection Add(StructDescriptor descriptor)
        {
            m_Items.Add(new Item(descriptor, null));
            return this;
        }

        public StructCollection Add(StructDescriptor descriptor, FieldCondition fieldCondition)
        {
            m_Items.Add(new Item(descriptor, new[] { fieldCondition }));
            return this;
        }

        public StructCollection Add(StructDescriptor descriptor, FieldCondition[] fieldConditions)
        {
            m_Items.Add(new Item(descriptor, fieldConditions));
            return this;
        }

        public StructCollection Add(StructCollection structs)
        {
            if (structs != null)
                m_Items.AddRange(structs.m_Items);
            return this;
        }

        public IEnumerator<Item> GetEnumerator() => m_Items.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => m_Items.GetEnumerator();
    }

    public class DependencyCollection : IEnumerable<DependencyCollection.Item>
    {
        public class Item
        {
            public FieldDependency dependency { get; }
            public Item(FieldDependency dependency) => this.dependency = dependency;
        }

        private readonly List<Item> m_Items = new List<Item>();

        public DependencyCollection() { }

        public DependencyCollection Add(FieldDependency dependency)
        {
            m_Items.Add(new Item(dependency));
            return this;
        }

        public DependencyCollection Add(DependencyCollection dependencies)
        {
            if (dependencies != null)
                m_Items.AddRange(dependencies.m_Items);
            return this;
        }

        public IEnumerator<Item> GetEnumerator() => m_Items.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => m_Items.GetEnumerator();
    }

    public class CustomInterpSubGen
    {
        public static class Splice
        {
            public static string k_spliceCopyToSDI => "CustomInterpolatorCopyToSDI";
            public static string k_splicePreSurface => "CustomInterpolatorPreSurface";

            public static Descriptor PreInclude => Descriptor.MakeBlock("CustomInterpolatorPreInclude", "", "");
            public static Descriptor PrePacking => Descriptor.MakeBlock("CustomInterpolatorPrePacking", "output", "input");
            public static Descriptor PreVertex => Descriptor.MakeBlock("CustomInterpolatorPreVertex", "output", "input");
            public static Descriptor PreSurface => Descriptor.MakeBlock(k_splicePreSurface, "output", "input");
            public static Descriptor CopyToSDI => Descriptor.MakeBlock(k_spliceCopyToSDI, "output", "input");
        }

        public struct Descriptor
        {
            public string splice;
            public string dst;
            public string src;
            public string name;
            public string dstType;
            public string srcType;
            public string define;
            public string preprocessor;

            public static Descriptor MakeBlock(string splice, string dst, string src, string preprocessor = "")
            {
                return new Descriptor { splice = splice, dst = dst, src = src, preprocessor = preprocessor };
            }

            public static Descriptor MakeFunc(string splice, string name, string dstType, string srcType, string define = "", string preprocessor = "")
            {
                return new Descriptor
                {
                    splice = splice,
                    name = name,
                    dstType = dstType,
                    srcType = srcType,
                    define = define,
                    preprocessor = preprocessor,
                };
            }
        }

        public class Collection : IEnumerable<Collection.Item>
        {
            public class Item
            {
                public Descriptor descriptor { get; }
                public Item(Descriptor descriptor) => this.descriptor = descriptor;
            }

            private readonly List<Item> m_Items = new List<Item>();

            public Collection() { }

            public Collection Add(Descriptor descriptor)
            {
                m_Items.Add(new Item(descriptor));
                return this;
            }

            public Collection Add(Collection structs)
            {
                if (structs != null)
                    m_Items.AddRange(structs.m_Items);
                return this;
            }

            public IEnumerator<Item> GetEnumerator() => m_Items.GetEnumerator();
            IEnumerator IEnumerable.GetEnumerator() => m_Items.GetEnumerator();
        }
    }

    public class PropertyCollector
    {
        public struct TextureInfo
        {
            public string name;
            public int textureId;
            public bool modifiable;
        }

        private readonly List<AbstractShaderProperty> m_Properties = new List<AbstractShaderProperty>();
        private readonly HashSet<string> m_RefNames = new HashSet<string>(StringComparer.Ordinal);
        private bool m_ReadOnly;

        public IEnumerable<AbstractShaderProperty> properties => m_Properties;
        public int propertyCount => m_Properties.Count;

        public PropertyCollector() { }

        public void AddShaderProperty(AbstractShaderProperty prop)
        {
            if (m_ReadOnly || prop == null)
                return;
            string refName = prop.referenceName;
            if (!string.IsNullOrEmpty(refName) && !m_RefNames.Add(refName))
                return;
            m_Properties.Add(prop);
        }

        public AbstractShaderProperty GetProperty(int index) => m_Properties[index];

        public List<TextureInfo> GetConfiguredTextures()
        {
            var result = new List<TextureInfo>();
            for (int i = 0; i < m_Properties.Count; i++)
            {
                if (m_Properties[i] is Texture2DShaderProperty t2d)
                {
                    result.Add(new TextureInfo
                    {
                        name = t2d.referenceName,
                        textureId = 0,
                        modifiable = t2d.modifiable,
                    });
                }
            }
            return result;
        }

        public void GetPropertiesDeclaration(ShaderStringBuilder builder, GenerationMode mode, ConcretePrecision defaultPrecision)
        {
            if (builder == null)
                return;
            for (int i = 0; i < m_Properties.Count; i++)
            {
                var p = m_Properties[i];
                if (string.IsNullOrEmpty(p.referenceName))
                    continue;
                switch (p.propertyType)
                {
                    case PropertyType.Float:
                    case PropertyType.Boolean:
                        builder.AppendLine($"float {p.referenceName};");
                        break;
                    case PropertyType.Vector2:
                        builder.AppendLine($"float2 {p.referenceName};");
                        break;
                    case PropertyType.Vector3:
                        builder.AppendLine($"float3 {p.referenceName};");
                        break;
                    case PropertyType.Vector4:
                    case PropertyType.Color:
                        builder.AppendLine($"float4 {p.referenceName};");
                        break;
                    case PropertyType.Texture2D:
                        builder.AppendLine($"TEXTURE2D({p.referenceName});");
                        builder.AppendLine($"SAMPLER(sampler{p.referenceName});");
                        break;
                }
            }
        }

        public bool HasDotsProperties()
        {
            for (int i = 0; i < m_Properties.Count; i++)
            {
                if (m_Properties[i].gpuInstanced)
                    return true;
            }
            return false;
        }

        public void SetReadOnly() => m_ReadOnly = true;

        public void Sort()
        {
            m_Properties.Sort((a, b) => string.CompareOrdinal(a?.referenceName, b?.referenceName));
        }
    }

    public class FunctionRegistry
    {
        private readonly ShaderStringBuilder m_Builder;
        private readonly IncludeCollection m_Includes;
        private readonly HashSet<string> m_NameSet = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<string> m_Names = new List<string>();
        private readonly Dictionary<string, FunctionSource> m_Sources = new Dictionary<string, FunctionSource>(StringComparer.Ordinal);

        public List<string> names => m_Names;
        public Dictionary<string, FunctionSource> sources => m_Sources;

        public FunctionRegistry(ShaderStringBuilder builder, IncludeCollection includes, bool validate = false)
        {
            m_Builder = builder;
            m_Includes = includes;
        }

        public void ProvideFunction(string name, Action<ShaderStringBuilder> generator)
        {
            if (string.IsNullOrEmpty(name) || generator == null)
                return;
            if (!m_NameSet.Add(name))
                return;
            m_Names.Add(name);
            m_Sources[name] = FunctionSource.String;
            if (m_Builder != null)
                generator(m_Builder);
        }

        public void ProvideFunction(string name, GraphPrecision graphPrecision, ConcretePrecision concretePrecision, Action<ShaderStringBuilder> generator)
        {
            ProvideFunction(name, generator);
        }

        public void RequiresIncludePath(string includePath, bool shouldIncludeWithPragmas = false)
        {
            if (m_Includes != null && !string.IsNullOrEmpty(includePath))
                m_Includes.Add(includePath, IncludeLocation.Pregraph, shouldIncludeWithPragmas);
        }

        public void RequiresIncludes(IncludeCollection includes)
        {
            if (m_Includes != null && includes != null)
                m_Includes.Add(includes);
        }
    }

    public static class RenderState
    {
        public static RenderStateDescriptor AlphaToMask(string value) => new RenderStateDescriptor { type = RenderStateType.AlphaToMask, value = $"AlphaToMask {value}" };
        public static RenderStateDescriptor Blend(string value) => new RenderStateDescriptor { type = RenderStateType.Blend, value = $"Blend {value}" };
        public static RenderStateDescriptor Blend(string src, string dst) => new RenderStateDescriptor { type = RenderStateType.Blend, value = $"Blend {src} {dst}" };
        public static RenderStateDescriptor Blend(string src, string dst, string alphaSrc, string alphaDst) => new RenderStateDescriptor { type = RenderStateType.Blend, value = $"Blend {src} {dst}, {alphaSrc} {alphaDst}" };
        public static RenderStateDescriptor Blend(UnityEditor.ShaderGraph.Blend src, UnityEditor.ShaderGraph.Blend dst) => Blend(src.ToString(), dst.ToString());
        public static RenderStateDescriptor Blend(UnityEditor.ShaderGraph.Blend src, UnityEditor.ShaderGraph.Blend dst, UnityEditor.ShaderGraph.Blend alphaSrc, UnityEditor.ShaderGraph.Blend alphaDst) => Blend(src.ToString(), dst.ToString(), alphaSrc.ToString(), alphaDst.ToString());
        public static RenderStateDescriptor BlendOp(string op) => new RenderStateDescriptor { type = RenderStateType.Blend, value = $"BlendOp {op}" };
        public static RenderStateDescriptor BlendOp(string op, string opAlpha) => new RenderStateDescriptor { type = RenderStateType.Blend, value = $"BlendOp {op}, {opAlpha}" };
        public static RenderStateDescriptor BlendOp(UnityEditor.ShaderGraph.BlendOp op) => BlendOp(op.ToString());
        public static RenderStateDescriptor BlendOp(UnityEditor.ShaderGraph.BlendOp op, UnityEditor.ShaderGraph.BlendOp opAlpha) => BlendOp(op.ToString(), opAlpha.ToString());
        public static RenderStateDescriptor ColorMask(string value) => new RenderStateDescriptor { type = RenderStateType.ColorMask, value = $"ColorMask {value}" };
        public static RenderStateDescriptor Cull(string value) => new RenderStateDescriptor { type = RenderStateType.Cull, value = $"Cull {value}" };
        public static RenderStateDescriptor Cull(UnityEditor.ShaderGraph.Cull value) => Cull(value.ToString());
        public static RenderStateDescriptor Stencil(StencilDescriptor value)
        {
            var sb = new System.Text.StringBuilder(128);
            sb.Append("Stencil\n{\n");
            if (!string.IsNullOrEmpty(value.Ref)) sb.Append("    Ref ").Append(value.Ref).Append('\n');
            if (!string.IsNullOrEmpty(value.ReadMask)) sb.Append("    ReadMask ").Append(value.ReadMask).Append('\n');
            if (!string.IsNullOrEmpty(value.WriteMask)) sb.Append("    WriteMask ").Append(value.WriteMask).Append('\n');
            if (!string.IsNullOrEmpty(value.Comp)) sb.Append("    Comp ").Append(value.Comp).Append('\n');
            if (!string.IsNullOrEmpty(value.Pass)) sb.Append("    Pass ").Append(value.Pass).Append('\n');
            if (!string.IsNullOrEmpty(value.Fail)) sb.Append("    Fail ").Append(value.Fail).Append('\n');
            if (!string.IsNullOrEmpty(value.ZFail)) sb.Append("    ZFail ").Append(value.ZFail).Append('\n');
            if (!string.IsNullOrEmpty(value.CompFront)) sb.Append("    CompFront ").Append(value.CompFront).Append('\n');
            if (!string.IsNullOrEmpty(value.PassFront)) sb.Append("    PassFront ").Append(value.PassFront).Append('\n');
            if (!string.IsNullOrEmpty(value.FailFront)) sb.Append("    FailFront ").Append(value.FailFront).Append('\n');
            if (!string.IsNullOrEmpty(value.ZFailFront)) sb.Append("    ZFailFront ").Append(value.ZFailFront).Append('\n');
            if (!string.IsNullOrEmpty(value.CompBack)) sb.Append("    CompBack ").Append(value.CompBack).Append('\n');
            if (!string.IsNullOrEmpty(value.PassBack)) sb.Append("    PassBack ").Append(value.PassBack).Append('\n');
            if (!string.IsNullOrEmpty(value.FailBack)) sb.Append("    FailBack ").Append(value.FailBack).Append('\n');
            if (!string.IsNullOrEmpty(value.ZFailBack)) sb.Append("    ZFailBack ").Append(value.ZFailBack).Append('\n');
            sb.Append('}');
            return new RenderStateDescriptor { type = RenderStateType.Stencil, value = sb.ToString() };
        }
        public static RenderStateDescriptor ZClip(string value) => new RenderStateDescriptor { type = RenderStateType.ZClip, value = $"ZClip {value}" };
        public static RenderStateDescriptor ZTest(string value) => new RenderStateDescriptor { type = RenderStateType.ZTest, value = $"ZTest {value}" };
        public static RenderStateDescriptor ZTest(UnityEditor.ShaderGraph.ZTest value) => ZTest(value.ToString());
        public static RenderStateDescriptor ZWrite(string value) => new RenderStateDescriptor { type = RenderStateType.ZWrite, value = $"ZWrite {value}" };
        public static RenderStateDescriptor ZWrite(UnityEditor.ShaderGraph.ZWrite value) => ZWrite(value.ToString());
    }

    public static class Pragma
    {
        public static PragmaDescriptor DOTSInstancing => new PragmaDescriptor { value = "multi_compile _ DOTS_INSTANCING_ON" };
        public static PragmaDescriptor DebugSymbols => new PragmaDescriptor { value = "enable_d3d11_debug_symbols" };
        public static PragmaDescriptor EditorSyncCompilation => new PragmaDescriptor { value = "editor_sync_compilation" };
        public static PragmaDescriptor MultiCompileFog => new PragmaDescriptor { value = "multi_compile_fog" };
        public static PragmaDescriptor MultiCompileForwardAddFullShadowsBase => new PragmaDescriptor { value = "multi_compile_fwdadd_fullshadows" };
        public static PragmaDescriptor MultiCompileForwardBase => new PragmaDescriptor { value = "multi_compile_fwdbase" };
        public static PragmaDescriptor MultiCompileInstancing => new PragmaDescriptor { value = "multi_compile_instancing" };
        public static PragmaDescriptor MultiCompilePrePassFinal => new PragmaDescriptor { value = "multi_compile_prepassfinal" };
        public static PragmaDescriptor MultiCompileShadowCaster => new PragmaDescriptor { value = "multi_compile_shadowcaster" };

        public static PragmaDescriptor Vertex(string value) => new PragmaDescriptor { value = $"vertex {value}" };
        public static PragmaDescriptor Fragment(string value) => new PragmaDescriptor { value = $"fragment {value}" };
        public static PragmaDescriptor Geometry(string value) => new PragmaDescriptor { value = $"geometry {value}" };
        public static PragmaDescriptor Hull(string value) => new PragmaDescriptor { value = $"hull {value}" };
        public static PragmaDescriptor Domain(string value) => new PragmaDescriptor { value = $"domain {value}" };
        public static PragmaDescriptor Kernel(string value) => new PragmaDescriptor { value = $"kernel {value}" };
        public static PragmaDescriptor Raytracing(string value) => new PragmaDescriptor { value = $"raytracing {value}" };
        public static PragmaDescriptor Target(ShaderModel value) => new PragmaDescriptor { value = $"target {FormatShaderModel(value)}" };
        public static PragmaDescriptor TargetForKeyword(ShaderModel value, string keyword) => new PragmaDescriptor { value = $"target {FormatShaderModel(value)} {keyword}" };
        public static PragmaDescriptor InstancingOptions(UnityEditor.ShaderGraph.InstancingOptions value) => new PragmaDescriptor { value = $"instancing_options {value}" };
        public static PragmaDescriptor ExcludeRenderers(Platform[] renderers) => new PragmaDescriptor { value = JoinPlatforms("exclude_renderers", renderers) };
        public static PragmaDescriptor OnlyRenderers(Platform[] renderers) => new PragmaDescriptor { value = JoinPlatforms("only_renderers", renderers) };
        public static PragmaDescriptor NeverUseDXC(Platform[] renderers) => new PragmaDescriptor { value = JoinPlatforms("never_use_dxc", renderers) };
        public static PragmaDescriptor PreferHlslCC(Platform[] renderers) => new PragmaDescriptor { value = JoinPlatforms("prefer_hlslcc", renderers) };
        public static PragmaDescriptor SkipVariants(string[] variants) => new PragmaDescriptor { value = variants != null ? "skip_variants " + string.Join(" ", variants) : "skip_variants" };

        private static string FormatShaderModel(ShaderModel m)
        {
            switch (m)
            {
                case ShaderModel.Target20: return "2.0";
                case ShaderModel.Target25: return "2.5";
                case ShaderModel.Target30: return "3.0";
                case ShaderModel.Target35: return "3.5";
                case ShaderModel.Target40: return "4.0";
                case ShaderModel.Target45: return "4.5";
                case ShaderModel.Target46: return "4.6";
                case ShaderModel.Target50: return "5.0";
                default: return "3.5";
            }
        }

        private static string JoinPlatforms(string prefix, Platform[] platforms)
        {
            if (platforms == null || platforms.Length == 0)
                return prefix;
            return prefix + " " + string.Join(" ", platforms);
        }
    }

    public class TargetSetupContext
    {
        private readonly Dictionary<string, string> m_CustomEditors = new Dictionary<string, string>(StringComparer.Ordinal);
        private string m_DefaultShaderGUI;

        public AssetCollection assetCollection { get; }
        public KernelCollection kernels { get; } = new KernelCollection();
        public List<SubShaderDescriptor> subShaders { get; } = new List<SubShaderDescriptor>();

        public TargetSetupContext(AssetCollection assetCollection = null)
        {
            this.assetCollection = assetCollection ?? new AssetCollection();
        }

        public void AddSubShader(SubShaderDescriptor subShader) => subShaders.Add(subShader);
        public void AddKernel(KernelDescriptor kernel) => kernels.Add(kernel);
        public void AddAssetDependency(GUID guid, AssetCollection.Flags flags) => assetCollection?.AddAssetDependency(guid, flags);

        public void AddCustomEditorForRenderPipeline(string shaderGUI, string renderPipelineAssetTypeFullName)
        {
            if (!string.IsNullOrEmpty(renderPipelineAssetTypeFullName))
                m_CustomEditors[renderPipelineAssetTypeFullName] = shaderGUI;
        }

        public void AddCustomEditorForRenderPipeline(string shaderGUI, Type renderPipelineAssetType)
        {
            if (renderPipelineAssetType != null)
                AddCustomEditorForRenderPipeline(shaderGUI, renderPipelineAssetType.FullName);
        }

        public bool HasCustomEditorForRenderPipeline(string renderPipelineAssetTypeFullName)
            => !string.IsNullOrEmpty(renderPipelineAssetTypeFullName) && m_CustomEditors.ContainsKey(renderPipelineAssetTypeFullName);

        public bool HasCustomEditorForRenderPipeline(Type renderPipelineAssetType)
            => renderPipelineAssetType != null && HasCustomEditorForRenderPipeline(renderPipelineAssetType.FullName);

        public bool HasCustomEditorForRenderPipeline<RPT>()
            => HasCustomEditorForRenderPipeline(typeof(RPT));

        public void SetDefaultShaderGUI(string defaultShaderGUI) => m_DefaultShaderGUI = defaultShaderGUI;

        public void SetupFinalize() { }
    }

    public class TargetActiveBlockContext
    {
        public List<BlockFieldDescriptor> activeBlocks { get; } = new List<BlockFieldDescriptor>();
        public List<BlockFieldDescriptor> currentBlocks { get; }
        public PassDescriptor? pass { get; }

        public TargetActiveBlockContext(List<BlockFieldDescriptor> currentBlocks, PassDescriptor? pass)
        {
            this.currentBlocks = currentBlocks ?? new List<BlockFieldDescriptor>();
            this.pass = pass;
        }

        public void AddBlock(BlockFieldDescriptor block, bool conditional = true)
        {
            if (conditional && block != null && !activeBlocks.Contains(block))
                activeBlocks.Add(block);
        }
    }

    public class TargetFieldContext
    {
        public List<(BlockFieldDescriptor descriptor, bool isDefaultValue)> blocks { get; }
        public List<ConditionalField> conditionalFields { get; } = new List<ConditionalField>();
        public List<BlockFieldDescriptor> connectedBlocks { get; }
        public bool hasDotsProperties { get; }
        public PassDescriptor pass { get; }

        public TargetFieldContext(PassDescriptor pass, List<(BlockFieldDescriptor descriptor, bool isDefaultValue)> activeBlocks, List<BlockFieldDescriptor> connectedBlocks, bool hasDotsProperties)
        {
            this.pass = pass;
            this.blocks = activeBlocks ?? new List<(BlockFieldDescriptor descriptor, bool isDefaultValue)>();
            this.connectedBlocks = connectedBlocks ?? new List<BlockFieldDescriptor>();
            this.hasDotsProperties = hasDotsProperties;
        }

        public void AddField(FieldDescriptor field, bool conditional = true)
        {
            if (field != null)
                conditionalFields.Add(new ConditionalField(field, conditional));
        }
    }

    public class TargetPropertyGUIContext : VisualElement
    {
        public readonly Action graphValidation;
        public int globalIndentLevel { get; set; }

        public TargetPropertyGUIContext(Action graphValidationCallback)
        {
            graphValidation = graphValidationCallback;
        }

        public void AddHelpBox(MessageType messageType, string messageText)
        {
            var label = new Label(messageText ?? string.Empty);
            Add(label);
        }

        public void AddLabel(string label, int indentLevel)
        {
            var el = new Label(label ?? string.Empty);
            Add(el);
        }

        public void AddProperty<T>(string label, int indentLevel, BaseField<T> field, bool condition, EventCallback<ChangeEvent<T>> evt)
        {
            if (!condition || field == null)
                return;
            AddProperty(label, indentLevel, field, evt);
        }

        public void AddProperty<T>(string label, int indentLevel, BaseField<T> field, EventCallback<ChangeEvent<T>> evt)
        {
            if (field == null)
                return;
            field.label = label;
            if (evt != null)
                field.RegisterValueChangedCallback(evt);
            Add(field);
        }

        public void AddProperty<T>(string label, string tooltip, int indentLevel, BaseField<T> field, EventCallback<ChangeEvent<T>> evt)
        {
            if (field == null)
                return;
            field.tooltip = tooltip;
            AddProperty(label, indentLevel, field, evt);
        }

        public void AddProperty<T>(string label, BaseField<T> field, bool condition, EventCallback<ChangeEvent<T>> evt)
        {
            if (!condition || field == null)
                return;
            AddProperty(label, globalIndentLevel, field, evt);
        }

        public void AddProperty<T>(string label, BaseField<T> field, EventCallback<ChangeEvent<T>> evt)
        {
            AddProperty(label, globalIndentLevel, field, evt);
        }
    }

    public static class TargetUtils
    {
        public static List<SubTarget> GetSubTargets<T>(T target) where T : Target
        {
            var result = new List<SubTarget>();
            var subBaseType = typeof(SubTarget<T>);
            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int a = 0; a < assemblies.Length; a++)
            {
                Type[] types;
                try { types = assemblies[a].GetTypes(); }
                catch (ReflectionTypeLoadException ex) { types = ex.Types; }
                catch { continue; }
                if (types == null) continue;
                for (int i = 0; i < types.Length; i++)
                {
                    var ty = types[i];
                    if (ty == null || ty.IsAbstract || ty.IsGenericTypeDefinition) continue;
                    if (!subBaseType.IsAssignableFrom(ty)) continue;
                    try
                    {
                        if (Activator.CreateInstance(ty) is SubTarget st)
                        {
                            st.target = target;
                            result.Add(st);
                        }
                    }
                    catch { }
                }
            }
            return result;
        }

        public static void ProcessSubTargetList(ref JsonData<SubTarget> activeSubTarget, ref List<SubTarget> subTargets)
        {
            if (subTargets == null)
                subTargets = new List<SubTarget>();
            var current = activeSubTarget.value;
            if (current != null)
            {
                bool found = false;
                for (int i = 0; i < subTargets.Count; i++)
                {
                    if (subTargets[i] != null && subTargets[i].GetType() == current.GetType())
                    {
                        subTargets[i] = current;
                        found = true;
                        break;
                    }
                }
                if (!found)
                    subTargets.Add(current);
            }
            else if (subTargets.Count > 0)
            {
                activeSubTarget = subTargets[0];
            }
        }
    }

    public static class NodeClassCache
    {
        private static readonly Dictionary<Type, Attribute[]> s_AttrCache = new Dictionary<Type, Attribute[]>();
        private static readonly List<Type> s_KnownNodeTypes = new List<Type>();
        private static readonly List<SubGraphAsset> s_KnownSubGraphAssets = new List<SubGraphAsset>();
        private static bool s_Initialized;

        private static void EnsureInitialized()
        {
            if (s_Initialized)
                return;
            s_Initialized = true;
            var baseType = typeof(AbstractMaterialNode);
            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int a = 0; a < assemblies.Length; a++)
            {
                Type[] types;
                try { types = assemblies[a].GetTypes(); }
                catch (ReflectionTypeLoadException ex) { types = ex.Types; }
                catch { continue; }
                if (types == null) continue;
                for (int i = 0; i < types.Length; i++)
                {
                    var ty = types[i];
                    if (ty != null && !ty.IsAbstract && baseType.IsAssignableFrom(ty))
                        s_KnownNodeTypes.Add(ty);
                }
            }
        }

        public static IEnumerable<Type> knownNodeTypes
        {
            get
            {
                EnsureInitialized();
                return s_KnownNodeTypes;
            }
        }

        public static IEnumerable<SubGraphAsset> knownSubGraphAssets => s_KnownSubGraphAssets;

        public static T GetAttributeOnNodeType<T>(Type nodeType) where T : Attribute
        {
            if (nodeType == null)
                return null;
            if (!s_AttrCache.TryGetValue(nodeType, out var attrs))
            {
                attrs = Attribute.GetCustomAttributes(nodeType, inherit: true);
                s_AttrCache[nodeType] = attrs;
            }
            for (int i = 0; i < attrs.Length; i++)
            {
                if (attrs[i] is T match)
                    return match;
            }
            return null;
        }

        public static IEnumerable<ContextFilterableAttribute> GetFilterableAttributesOnNodeType(Type nodeType)
        {
            var result = new List<ContextFilterableAttribute>();
            if (nodeType == null)
                return result;
            if (!s_AttrCache.TryGetValue(nodeType, out var attrs))
            {
                attrs = Attribute.GetCustomAttributes(nodeType, inherit: true);
                s_AttrCache[nodeType] = attrs;
            }
            for (int i = 0; i < attrs.Length; i++)
            {
                if (attrs[i] is ContextFilterableAttribute cfa)
                    result.Add(cfa);
            }
            return result;
        }

        public static void UpdateSubGraphEntry(string path)
        {
            if (string.IsNullOrEmpty(path))
                return;
            var asset = AssetDatabase.LoadAssetAtPath<SubGraphAsset>(path);
            if (asset != null && !s_KnownSubGraphAssets.Contains(asset))
                s_KnownSubGraphAssets.Add(asset);
        }
    }
}
