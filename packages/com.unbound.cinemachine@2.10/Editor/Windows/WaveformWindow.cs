// MIT License - Copyright (c) 2026 Unbound Contributors
using UnityEditor;
using UnityEngine;

namespace Cinemachine.Editor
{
    internal class WaveformWindow : EditorWindow
    {
        private float m_Exposure = 0.25f;
        private ComputeShader m_ComputeShader;
        private Material m_Material;
        private ComputeBuffer m_Buffer;
        private RenderTexture m_SourceRT;
        private const int kWidth = 256;
        private const int kHeight = 128;

        [MenuItem("Window/Cinemachine/Waveform Monitor")]
        public static void OpenWindow()
        {
            var win = GetWindow<WaveformWindow>("CM Waveform");
            win.minSize = new Vector2(280f, 180f);
            win.Show();
        }

        private void OnDisable()
        {
            if (m_Buffer != null)
            {
                m_Buffer.Release();
                m_Buffer = null;
            }
            if (m_SourceRT != null)
            {
                m_SourceRT.Release();
                DestroyImmediate(m_SourceRT);
                m_SourceRT = null;
            }
            if (m_Material != null)
            {
                DestroyImmediate(m_Material);
                m_Material = null;
            }
        }

        private void OnGUI()
        {
            m_Exposure = EditorGUILayout.Slider("Exposure", m_Exposure, 0.05f, 2f);
            Rect viewRect = GUILayoutUtility.GetRect(kWidth, kHeight, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));

            if (Event.current.type == EventType.Repaint)
            {
                EnsureResources();
                if (m_ComputeShader != null && m_Material != null && m_Buffer != null && Camera.main != null && m_SourceRT != null)
                {
                    Camera cam = Camera.main;
                    RenderTexture prev = cam.targetTexture;
                    cam.targetTexture = m_SourceRT;
                    cam.Render();
                    cam.targetTexture = prev;

                    Vector4 cParams = new Vector4(kWidth, kHeight, QualitySettings.activeColorSpace == ColorSpace.Linear ? 1f : 0f, 0f);
                    int clearKernel = m_ComputeShader.FindKernel("KWaveformClear");
                    int gatherKernel = m_ComputeShader.FindKernel("KWaveformGather");
                    m_ComputeShader.SetVector("_Params", cParams);
                    m_ComputeShader.SetBuffer(clearKernel, "_WaveformBuffer", m_Buffer);
                    m_ComputeShader.Dispatch(clearKernel, kWidth / 16, kHeight / 16, 1);

                    m_ComputeShader.SetTexture(gatherKernel, "_Source", m_SourceRT);
                    m_ComputeShader.SetBuffer(gatherKernel, "_WaveformBuffer", m_Buffer);
                    m_ComputeShader.Dispatch(gatherKernel, kWidth / 16, kHeight / 16, 1);

                    m_Material.SetBuffer("_WaveformBuffer", m_Buffer);
                    m_Material.SetVector("_Params", new Vector4(kWidth, kHeight, m_Exposure, 0f));
                    EditorGUI.DrawPreviewTexture(viewRect, Texture2D.blackTexture, m_Material);
                }
                else
                {
                    EditorGUI.DrawRect(viewRect, new Color(0.1f, 0.1f, 0.12f, 1f));
                }
            }
        }

        private void EnsureResources()
        {
            if (m_ComputeShader == null)
            {
                string path = ScriptableObjectUtility.CinemachineRealativeInstallPath + "/Editor/EditorResources/CMWaveform.compute";
                m_ComputeShader = AssetDatabase.LoadAssetAtPath<ComputeShader>(path);
            }
            if (m_Material == null)
            {
                Shader sh = Shader.Find("CMWaveform");
                if (sh != null)
                    m_Material = new Material(sh);
            }
            if (m_Buffer == null)
                m_Buffer = new ComputeBuffer(kWidth * kHeight, sizeof(uint) * 4);
            if (m_SourceRT == null)
                m_SourceRT = new RenderTexture(kWidth, kHeight, 0, RenderTextureFormat.ARGBHalf);
        }
    }
}
