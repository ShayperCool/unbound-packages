#if SHADERGRAPH_INSTALLED
using System;
using System.Collections.Generic;
using UnityEditor.ShaderGraph;
using UnityEditor.ShaderGraph.Serialization;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#if HAS_VFX_GRAPH
using UnityEditor.VFX;
#endif

namespace UnityEditor.Rendering.Universal.ShaderGraph
{
    internal enum RenderFace
    {
        Front = 2,
        Back = 1,
        Both = 0,
    }

    internal enum ZWriteControl
    {
        Auto = 0,
        ForceEnabled = 1,
        ForceDisabled = 2,
    }

    internal enum ZTestMode
    {
        Never = 1,
        Less = 2,
        Equal = 3,
        LEqual = 4,
        Greater = 5,
        NotEqual = 6,
        GEqual = 7,
        Always = 8,
    }

    [Serializable]
    internal sealed partial class UniversalTarget : Target, IHasMetadata, IMaySupportVFX
#if HAS_VFX_GRAPH
        , IRequireVFXContext
#endif
    {
        public const string kPipelineTag = "UniversalPipeline";
        public const string kTemplatePath = "Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Templates/ShaderPass.template";
        public const string kMeshTemplatePath = "Packages/com.unity.shadergraph/Editor/Generation/Templates/PassMesh.template";

        public static readonly string[] kSharedTemplateDirectories = BuildSharedTemplateDirectories();

        private static string[] BuildSharedTemplateDirectories()
        {
            var dirs = new List<string>(GenerationUtils.GetDefaultSharedTemplateDirectories())
            {
                "Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Templates",
            };
#if HAS_VFX_GRAPH
            dirs.Add("Packages/com.unity.visualeffectgraph/Editor/ShaderGraph/Templates");
#endif
            return dirs.ToArray();
        }

        [SerializeField] private List<JsonData<JsonObject>> m_Datas = new List<JsonData<JsonObject>>();
        [SerializeField] private JsonData<SubTarget> m_ActiveSubTarget;
        [SerializeField] private bool m_AllowMaterialOverride = false;
        [SerializeField] private SurfaceType m_SurfaceType = SurfaceType.Opaque;
        [SerializeField] private ZTestMode m_ZTestMode = ZTestMode.LEqual;
        [SerializeField] private ZWriteControl m_ZWriteControl = ZWriteControl.Auto;
        [SerializeField] private AlphaMode m_AlphaMode = AlphaMode.Alpha;
        [SerializeField] private RenderFace m_RenderFace = RenderFace.Front;
        [SerializeField] private bool m_AlphaClip = false;
        [SerializeField] private bool m_CastShadows = true;
        [SerializeField] private bool m_ReceiveShadows = true;
        [SerializeField] private bool m_DisableTint = false;
        [SerializeField] private string m_CustomEditorGUI = string.Empty;
        [SerializeField] private bool m_SupportVFX = false;

        public SubTarget activeSubTarget
        {
            get => m_ActiveSubTarget.value;
            set => m_ActiveSubTarget = value;
        }

        public SurfaceType surfaceType { get => m_SurfaceType; set => m_SurfaceType = value; }
        public AlphaMode alphaMode { get => m_AlphaMode; set => m_AlphaMode = value; }
        public RenderFace renderFace { get => m_RenderFace; set => m_RenderFace = value; }
        public ZWriteControl zWriteControl { get => m_ZWriteControl; set => m_ZWriteControl = value; }
        public ZTestMode zTestMode { get => m_ZTestMode; set => m_ZTestMode = value; }
        public bool alphaClip { get => m_AlphaClip; set => m_AlphaClip = value; }
        public bool castShadows { get => m_CastShadows; set => m_CastShadows = value; }
        public bool receiveShadows { get => m_ReceiveShadows; set => m_ReceiveShadows = value; }
        public bool allowMaterialOverride { get => m_AllowMaterialOverride; set => m_AllowMaterialOverride = value; }
        public bool disableTint { get => m_DisableTint; set => m_DisableTint = value; }
        public bool supportVFX { get => m_SupportVFX; set => m_SupportVFX = value; }

        public UniversalTarget()
        {
            displayName = "Universal";
        }

        private SubTarget ResolveSubTarget()
        {
            var st = m_ActiveSubTarget.value;
            if (st == null)
            {
                st = new UniversalLitSubTarget();
                m_ActiveSubTarget = st;
            }
            st.target = this;
            if (st is UniversalFullscreenSubTarget fs)
                fs.BindFullscreenData(m_Datas);
            return st;
        }

        public bool CanSupportVFX()
        {
            var st = m_ActiveSubTarget.value;
            return st is UniversalUnlitSubTarget
                || st is UniversalSixWaySubTarget
                || st is UniversalLitSubTarget
                || st is UniversalSpriteLitSubTarget
                || st is UniversalSpriteUnlitSubTarget
                || st is UniversalSpriteCustomLitSubTarget;
        }

        public bool SupportsVFX() => CanSupportVFX() && m_SupportVFX;

        string IHasMetadata.identifier => "UniversalTarget";

        ScriptableObject IHasMetadata.GetMetadataObject(GraphDataReadOnly graph)
        {
            var st = ResolveSubTarget();
            return (st as IHasMetadata)?.GetMetadataObject(graph);
        }

#if HAS_VFX_GRAPH
        public void ConfigureContextData(VFXContext context, VFXTaskCompiledData data)
        {
            var st = ResolveSubTarget();
            (st as IRequireVFXContext)?.ConfigureContextData(context, data);
        }
#endif

        public override bool IsActive() => true;

        internal override bool ignoreCustomInterpolators => false;

        public override bool WorksWithSRP(RenderPipelineAsset scriptableRenderPipeline)
        {
            return scriptableRenderPipeline is UniversalRenderPipelineAsset;
        }

        public override void Setup(ref TargetSetupContext context)
        {
            var st = ResolveSubTarget();
            st.Setup(ref context);
        }

        public override void GetActiveBlocks(ref TargetActiveBlockContext context)
        {
            var st = ResolveSubTarget();
            st.GetActiveBlocks(ref context);
        }

        public override void GetFields(ref TargetFieldContext context)
        {
            var st = ResolveSubTarget();
            st.GetFields(ref context);
        }

        public override void GetPropertiesGUI(ref TargetPropertyGUIContext context, Action onChange, Action<string> registerUndo)
        {
            var st = ResolveSubTarget();
            st.GetPropertiesGUI(ref context, onChange, registerUndo);
        }

        public override void CollectShaderProperties(PropertyCollector collector, GenerationMode generationMode)
        {
            var st = ResolveSubTarget();
            st.CollectShaderProperties(collector, generationMode);
        }

        public RenderStateCollection BuildRenderStates()
        {
            var states = new RenderStateCollection();
            switch (m_RenderFace)
            {
                case RenderFace.Both: states.Add(RenderState.Cull(Cull.Off)); break;
                case RenderFace.Back: states.Add(RenderState.Cull(Cull.Front)); break;
                default: states.Add(RenderState.Cull(Cull.Back)); break;
            }

            if (m_ZWriteControl == ZWriteControl.ForceEnabled)
                states.Add(RenderState.ZWrite(ZWrite.On));
            else if (m_ZWriteControl == ZWriteControl.ForceDisabled)
                states.Add(RenderState.ZWrite(ZWrite.Off));
            else
                states.Add(RenderState.ZWrite(m_SurfaceType == SurfaceType.Opaque ? ZWrite.On : ZWrite.Off));

            if (m_SurfaceType == SurfaceType.Transparent)
            {
                switch (m_AlphaMode)
                {
                    case AlphaMode.Premultiply:
                        states.Add(RenderState.Blend(Blend.One, Blend.OneMinusSrcAlpha));
                        break;
                    case AlphaMode.Additive:
                        states.Add(RenderState.Blend(Blend.SrcAlpha, Blend.One));
                        break;
                    case AlphaMode.Multiply:
                        states.Add(RenderState.Blend(Blend.DstColor, Blend.Zero));
                        break;
                    default:
                        states.Add(RenderState.Blend(Blend.SrcAlpha, Blend.OneMinusSrcAlpha));
                        break;
                }
            }
            return states;
        }
    }
}
#endif
