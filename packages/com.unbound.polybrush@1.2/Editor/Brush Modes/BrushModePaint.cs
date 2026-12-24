// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;
using UnityEngine;
using UnityEngine.Polybrush;

namespace UnityEditor.Polybrush
{
    internal class BrushModePaint : BrushModeMesh
    {
        [Serializable]
        internal class VertexColorsPaintInfo
        {
            public Color[] OriginalColors;
            public Color[] TargetColors;
            public Color[] EraseColors;
            public Color[] Colors;

            [NonSerialized]
            public ComputeBuffer OriginalColorsBuffer;

            [NonSerialized]
            public ComputeBuffer TargetColorsBuffer;

            [NonSerialized]
            public ComputeBuffer EraseColorsBuffer;

            [NonSerialized]
            public ComputeBuffer ColorsBuffer;

            [NonSerialized]
            public ComputeBuffer WeightsBuffer;

            internal void ReleaseBuffers()
            {
                ReleaseBuffer(ref OriginalColorsBuffer);
                ReleaseBuffer(ref TargetColorsBuffer);
                ReleaseBuffer(ref EraseColorsBuffer);
                ReleaseBuffer(ref ColorsBuffer);
                ReleaseBuffer(ref WeightsBuffer);
            }

            static void ReleaseBuffer(ref ComputeBuffer buffer)
            {
                if (buffer != null)
                {
                    buffer.Release();
                    buffer = null;
                }
            }
        }

        [SerializeField]
        internal PaintMode paintMode = PaintMode.Brush;

        [SerializeField]
        private Color32 m_BrushColor = new Color32(255, 255, 255, 255);

        [SerializeField]
        private ColorPalette m_ColorPalette;

        private Color32 m_EraseColor = new Color32(255, 255, 255, 255);
        private VertexColorsPaintInfo m_PaintInfo;
        private float[] m_StrokeWeights;

        internal override string UndoMessage => "Paint Vertex Colors";
        internal override string ModeSettingsHeader => "Vertex Color Settings";
        internal override BrushTool Tool => BrushTool.Paint;

        internal Color32 brushColor
        {
            get => m_BrushColor;
            set => m_BrushColor = value;
        }

        internal ColorPalette colorPalette
        {
            get => m_ColorPalette;
            set => m_ColorPalette = value;
        }

        internal override void OnDisable()
        {
            ReleasePaintInfo();
            base.OnDisable();
        }

        internal override void OnDestroy()
        {
            ReleasePaintInfo();
            base.OnDestroy();
        }

        internal override void DrawGUI(BrushSettings brushSettings)
        {
            base.DrawGUI(brushSettings);

            paintMode = (PaintMode)EditorGUILayout.EnumPopup("Paint Mode", paintMode);
            m_BrushColor = EditorGUILayout.ColorField("Brush Color", m_BrushColor);
            m_EraseColor = EditorGUILayout.ColorField("Erase Color", m_EraseColor);

            ColorMask mask = PrefUtility.colorMask.value;
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PrefixLabel("Color Mask");
            mask.r = GUILayout.Toggle(mask.r, "R", EditorStyles.miniButtonLeft);
            mask.g = GUILayout.Toggle(mask.g, "G", EditorStyles.miniButtonMid);
            mask.b = GUILayout.Toggle(mask.b, "B", EditorStyles.miniButtonMid);
            mask.a = GUILayout.Toggle(mask.a, "A", EditorStyles.miniButtonRight);
            EditorGUILayout.EndHorizontal();
            PrefUtility.colorMask.value = mask;

            m_ColorPalette = (ColorPalette)EditorGUILayout.ObjectField("Color Palette", m_ColorPalette, typeof(ColorPalette), false);
            if (m_ColorPalette != null && m_ColorPalette.colors != null && m_ColorPalette.colors.Count > 0)
            {
                EditorGUILayout.BeginHorizontal();
                for (int i = 0; i < m_ColorPalette.colors.Count; i++)
                {
                    Color swatch = m_ColorPalette.colors[i];
                    Rect r = GUILayoutUtility.GetRect(20f, 20f, GUILayout.Width(20f));
                    PolyGUI.DrawSolidColorSwatch(r, swatch, swatch == (Color)m_BrushColor);
                    if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition))
                    {
                        m_BrushColor = swatch;
                        m_ColorPalette.current = swatch;
                        Event.current.Use();
                    }
                }
                EditorGUILayout.EndHorizontal();
            }

            mirrorSettings = MirrorSettingsEditor.DrawGUI(mirrorSettings);
        }

        internal override void OnBrushBeginApply(BrushTarget target, BrushSettings settings)
        {
            base.OnBrushBeginApply(target, settings);
            ReleasePaintInfo();

            if (target == null || !target.valid)
                return;

            PolyMesh pm = target.mesh;
            int vCount = pm.vertexCount;
            if (pm.colors == null || pm.colors.Length != vCount)
                pm.colors = Util.Fill(Color.white, vCount);

            if (m_StrokeWeights == null || m_StrokeWeights.Length != vCount)
                m_StrokeWeights = new float[vCount];
            else
                Array.Clear(m_StrokeWeights, 0, vCount);

            m_PaintInfo = new VertexColorsPaintInfo
            {
                OriginalColors = Util.Duplicate(pm.colors),
                TargetColors = Util.Fill((Color)m_BrushColor, vCount),
                EraseColors = Util.Fill((Color)m_EraseColor, vCount),
                Colors = Util.Duplicate(pm.colors)
            };

            if (PrefUtility.useGpuCompute.value && SystemInfo.supportsComputeShaders && vCount > 0)
            {
                int stride = sizeof(float) * 4;
                m_PaintInfo.OriginalColorsBuffer = new ComputeBuffer(vCount, stride);
                m_PaintInfo.TargetColorsBuffer = new ComputeBuffer(vCount, stride);
                m_PaintInfo.EraseColorsBuffer = new ComputeBuffer(vCount, stride);
                m_PaintInfo.ColorsBuffer = new ComputeBuffer(vCount, stride);
                m_PaintInfo.WeightsBuffer = new ComputeBuffer(vCount, sizeof(float));

                m_PaintInfo.OriginalColorsBuffer.SetData(m_PaintInfo.OriginalColors);
                m_PaintInfo.TargetColorsBuffer.SetData(m_PaintInfo.TargetColors);
                m_PaintInfo.EraseColorsBuffer.SetData(m_PaintInfo.EraseColors);
                m_PaintInfo.ColorsBuffer.SetData(m_PaintInfo.Colors);
            }
        }

        internal override void OnBrushApply(BrushTarget target, BrushSettings settings)
        {
            if (target == null || !target.valid || settings == null)
                return;

            PolyMesh pm = target.mesh;
            int vCount = pm.vertexCount;
            if (vCount == 0)
                return;

            if (m_PaintInfo == null || m_PaintInfo.OriginalColors == null || m_PaintInfo.OriginalColors.Length != vCount)
                OnBrushBeginApply(target, settings);

            bool erasing = Event.current != null && Event.current.control;
            Color targetColor = erasing ? (Color)m_EraseColor : (Color)m_BrushColor;
            ColorMask mask = PrefUtility.colorMask.value;

            if (paintMode == PaintMode.Flood)
            {
                for (int i = 0; i < vCount; i++)
                {
                    Color blended = Color.Lerp(m_PaintInfo.OriginalColors[i], targetColor, settings.strength);
                    pm.colors[i] = mask.Apply(m_PaintInfo.OriginalColors[i], blended);
                }
                target.editableObject.Apply(true, false);
                return;
            }

            if (paintMode == PaintMode.Fill)
            {
                int[] tris = pm.GetTriangles();
                for (int h = 0; h < target.raycastHits.Count; h++)
                {
                    int tri = target.raycastHits[h].triangle;
                    int b = tri * 3;
                    if (b >= 0 && b + 2 < tris.Length)
                    {
                        for (int k = 0; k < 3; k++)
                        {
                            int idx = tris[b + k];
                            if ((uint)idx < (uint)vCount)
                            {
                                Color blended = Color.Lerp(m_PaintInfo.OriginalColors[idx], targetColor, settings.strength);
                                pm.colors[idx] = mask.Apply(m_PaintInfo.OriginalColors[idx], blended);
                            }
                        }
                    }
                }
                target.editableObject.Apply(true, false);
                return;
            }

            float[] weights = target.GetAllWeights(settings, mirrorSettings);
            if (m_StrokeWeights == null || m_StrokeWeights.Length != vCount)
                m_StrokeWeights = new float[vCount];

            for (int i = 0; i < vCount; i++)
            {
                float tickWeight = Mathf.Clamp01(weights[i] * settings.strength);
                if (tickWeight > m_StrokeWeights[i])
                    m_StrokeWeights[i] = tickWeight;
            }

            ComputeShader cs = PolyEditorUtility.colorLerpCompute;
            if (PrefUtility.useGpuCompute.value &&
                SystemInfo.supportsComputeShaders &&
                cs != null &&
                cs.HasKernel("ColorLerpKernel") &&
                m_PaintInfo.ColorsBuffer != null)
            {
                int kernel = cs.FindKernel("ColorLerpKernel");
                m_PaintInfo.WeightsBuffer.SetData(m_StrokeWeights);
                cs.SetBuffer(kernel, "resultColors", m_PaintInfo.ColorsBuffer);
                cs.SetBuffer(kernel, "weightBuffer", m_PaintInfo.WeightsBuffer);
                cs.SetBuffer(kernel, "originalColorBuffer", m_PaintInfo.OriginalColorsBuffer);
                cs.SetBuffer(kernel, "lerpColorBuffer", erasing ? m_PaintInfo.EraseColorsBuffer : m_PaintInfo.TargetColorsBuffer);
                cs.SetVector("mask", mask.ToVector4());
                cs.SetInt("numVerts", vCount);

                int groups = (vCount + 511) / 512;
                cs.Dispatch(kernel, groups, 1, 1);
                m_PaintInfo.ColorsBuffer.GetData(pm.colors);
            }
            else
            {
                for (int i = 0; i < vCount; i++)
                {
                    float w = m_StrokeWeights[i];
                    Color orig = m_PaintInfo.OriginalColors[i];
                    if (w > 0.0001f)
                    {
                        Color blended = Color.Lerp(orig, targetColor, w);
                        pm.colors[i] = mask.Apply(orig, blended);
                    }
                    else
                    {
                        pm.colors[i] = orig;
                    }
                }
            }

            target.editableObject.Apply(true, false);
        }

        internal override void OnBrushFinishApply(BrushTarget target, BrushSettings settings)
        {
            base.OnBrushFinishApply(target, settings);
            if (m_StrokeWeights != null)
                Array.Clear(m_StrokeWeights, 0, m_StrokeWeights.Length);
            ReleasePaintInfo();
        }

        void ReleasePaintInfo()
        {
            if (m_PaintInfo != null)
            {
                m_PaintInfo.ReleaseBuffers();
                m_PaintInfo = null;
            }
        }
    }
}
