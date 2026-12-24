// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using UnityEngine;
using UnityEngine.Polybrush;

namespace UnityEditor.Polybrush
{
    internal class BrushModeTexture : BrushModeMesh
    {
        [SerializeField]
        private int m_SelectedAttributeIndex = 0;

        private AttributeLayout[] m_ActiveAttributes;
        private SplatSet m_StrokeSource;
        private SplatSet m_StrokeWorking;
        private SplatWeight m_TargetWeight;
        private float[] m_StrokeWeights;

        internal override string UndoMessage => "Paint Texture Blend Weights";
        internal override string ModeSettingsHeader => "Texture Blending Settings";
        internal override BrushTool Tool => BrushTool.Texture;

        internal int selectedAttributeIndex
        {
            get => m_SelectedAttributeIndex;
            set => m_SelectedAttributeIndex = Mathf.Max(0, value);
        }

        internal override void DrawGUI(BrushSettings brushSettings)
        {
            base.DrawGUI(brushSettings);

            if (m_ActiveAttributes == null || m_ActiveAttributes.Length == 0)
            {
                EditorGUILayout.HelpBox(
                    "Select a mesh with a texture-blending shader to configure splat attributes.",
                    MessageType.Info);
            }
            else
            {
                m_SelectedAttributeIndex = Mathf.Clamp(m_SelectedAttributeIndex, 0, m_ActiveAttributes.Length - 1);
                EditorGUILayout.BeginHorizontal();
                for (int i = 0; i < m_ActiveAttributes.Length; i++)
                {
                    var attr = m_ActiveAttributes[i];
                    string label = string.IsNullOrEmpty(attr.propertyTarget) ? $"Tex {i}" : attr.propertyTarget;
                    var content = attr.previewTexture != null
                        ? new GUIContent(attr.previewTexture, label)
                        : new GUIContent(label);
                    bool selected = (i == m_SelectedAttributeIndex);
                    if (GUILayout.Toggle(selected, content, GUI.skin.button, GUILayout.Width(52f), GUILayout.Height(52f)) && !selected)
                    {
                        m_SelectedAttributeIndex = i;
                        RebuildTargetWeight();
                    }
                }
                EditorGUILayout.EndHorizontal();
            }

            mirrorSettings = MirrorSettingsEditor.DrawGUI(mirrorSettings);
        }

        internal override void OnBrushEnter(EditableObject target, BrushSettings settings)
        {
            base.OnBrushEnter(target, settings);
            RefreshAttributesForTarget(target);
        }

        internal override void OnBrushBeginApply(BrushTarget target, BrushSettings settings)
        {
            base.OnBrushBeginApply(target, settings);
            RefreshAttributesForTarget(target?.editableObject);

            if (target?.mesh == null || m_ActiveAttributes == null || m_ActiveAttributes.Length == 0)
                return;

            m_StrokeSource = new SplatSet(target.mesh, m_ActiveAttributes);
            m_StrokeWorking = new SplatSet(m_StrokeSource);
            int vCount = target.mesh.vertexCount;
            if (m_StrokeWeights == null || m_StrokeWeights.Length != vCount)
                m_StrokeWeights = new float[vCount];
            else
                System.Array.Clear(m_StrokeWeights, 0, vCount);
            RebuildTargetWeight();
        }

        internal override void OnBrushApply(BrushTarget target, BrushSettings settings)
        {
            if (target == null || !target.valid || settings == null)
                return;

            if (m_ActiveAttributes == null || m_ActiveAttributes.Length == 0)
                RefreshAttributesForTarget(target.editableObject);

            if (m_ActiveAttributes == null || m_ActiveAttributes.Length == 0)
                return;

            if (m_StrokeSource == null || m_StrokeWorking == null || m_TargetWeight == null)
                OnBrushBeginApply(target, settings);

            int vCount = target.mesh.vertexCount;
            if (m_StrokeWeights == null || m_StrokeWeights.Length != vCount)
                m_StrokeWeights = new float[vCount];

            float[] weights = target.GetAllWeights(settings, mirrorSettings);
            int len = Mathf.Min(vCount, weights.Length);
            for (int i = 0; i < len; i++)
            {
                float tickWeight = Mathf.Clamp01(weights[i] * settings.strength);
                if (tickWeight > m_StrokeWeights[i])
                    m_StrokeWeights[i] = tickWeight;
            }

            m_StrokeWorking.LerpWeights(m_StrokeSource, m_TargetWeight, 1f, m_StrokeWeights);
            m_StrokeWorking.Apply(target.mesh);
            target.editableObject.Apply(true, false);
        }

        internal override void OnBrushFinishApply(BrushTarget target, BrushSettings settings)
        {
            base.OnBrushFinishApply(target, settings);
            m_StrokeSource = null;
            m_StrokeWorking = null;
            if (m_StrokeWeights != null)
                System.Array.Clear(m_StrokeWeights, 0, m_StrokeWeights.Length);
        }

        void RefreshAttributesForTarget(EditableObject target)
        {
            if (target?.gameObject == null)
            {
                m_ActiveAttributes = System.Array.Empty<AttributeLayout>();
                return;
            }

            var mats = target.gameObject.GetMaterials();
            if (mats.Count > 0 && mats[0] != null)
                m_ActiveAttributes = PolyShaderUtil.GetAttributeLayout(mats[0]);
            else
                m_ActiveAttributes = System.Array.Empty<AttributeLayout>();

            RebuildTargetWeight();
        }

        void RebuildTargetWeight()
        {
            if (m_ActiveAttributes == null || m_ActiveAttributes.Length == 0)
            {
                m_TargetWeight = null;
                return;
            }

            m_SelectedAttributeIndex = Mathf.Clamp(m_SelectedAttributeIndex, 0, m_ActiveAttributes.Length - 1);
            var selectedAttr = m_ActiveAttributes[m_SelectedAttributeIndex];
            m_TargetWeight = new SplatWeight(m_ActiveAttributes);
            m_TargetWeight.SetAttributeValue(selectedAttr, selectedAttr.max, m_ActiveAttributes);
        }
    }
}
