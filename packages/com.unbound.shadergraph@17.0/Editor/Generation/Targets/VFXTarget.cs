using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace UnityEditor.ShaderGraph
{
    /// <summary>
    /// Clean-room replacement for the Visual Effect Shader Graph target.
    /// Supports both legacy standalone VFX graphs and VFX Graph editor integration.
    /// </summary>
    [Serializable]
    public sealed class VFXTarget : Target
    {
        public const string kDisplayName = "Visual Effect";
        public const string kVisualEffectTargetListedKey = "VisualEffectTarget.Listed";

        [SerializeField] private bool m_Lit;
        [SerializeField] private bool m_AlphaTest;

        public VFXTarget()
        {
            displayName = kDisplayName;
            isHidden = !EditorPrefs.GetBool(kVisualEffectTargetListedKey, false);
        }

        public bool lit
        {
            get => m_Lit;
            set => m_Lit = value;
        }

        public bool alphaTest
        {
            get => m_AlphaTest;
            set => m_AlphaTest = value;
        }

        public override bool IsActive() => true;

        public override bool WorksWithSRP(RenderPipelineAsset scriptableRenderPipeline) => true;

        public override bool IsNodeAllowedByTarget(Type nodeType) => true;

        public override void Setup(ref TargetSetupContext context)
        {
        }

        public override void GetActiveBlocks(ref TargetActiveBlockContext context)
        {
            if (context == null)
                return;

            context.AddBlock(BlockFields.VertexDescription.Position);
            context.AddBlock(BlockFields.VertexDescription.Normal);
            context.AddBlock(BlockFields.VertexDescription.Tangent);

            context.AddBlock(BlockFields.SurfaceDescription.BaseColor);
            context.AddBlock(BlockFields.SurfaceDescription.Alpha);
            context.AddBlock(BlockFields.SurfaceDescription.AlphaClipThreshold, m_AlphaTest);
            context.AddBlock(BlockFields.SurfaceDescription.NormalTS, m_Lit);
            context.AddBlock(BlockFields.SurfaceDescription.Metallic, m_Lit);
            context.AddBlock(BlockFields.SurfaceDescription.Smoothness, m_Lit);
            context.AddBlock(BlockFields.SurfaceDescription.Occlusion, m_Lit);
            context.AddBlock(BlockFields.SurfaceDescription.Emission, m_Lit);
        }

        public override void GetFields(ref TargetFieldContext context)
        {
            if (context == null)
                return;

            context.AddField(Fields.GraphVFX);
            context.AddField(Fields.GraphVertex);
            context.AddField(Fields.GraphPixel);
            context.AddField(Fields.AlphaTest, m_AlphaTest);
        }

        public override void GetPropertiesGUI(ref TargetPropertyGUIContext context, Action onChange, Action<string> registerUndo)
        {
            if (context == null)
                return;

            context.AddProperty("Lit", new Toggle { value = m_Lit }, evt =>
            {
                if (m_Lit == evt.newValue)
                    return;
                registerUndo?.Invoke("Change Lit");
                m_Lit = evt.newValue;
                onChange?.Invoke();
            });

            context.AddProperty("Alpha Clipping", new Toggle { value = m_AlphaTest }, evt =>
            {
                if (m_AlphaTest == evt.newValue)
                    return;
                registerUndo?.Invoke("Change Alpha Clipping");
                m_AlphaTest = evt.newValue;
                onChange?.Invoke();
            });
        }
    }
}
