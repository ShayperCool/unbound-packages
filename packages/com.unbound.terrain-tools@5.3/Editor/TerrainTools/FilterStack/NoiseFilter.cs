using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.TerrainTools
{
    [Serializable]
    internal class NoiseFilter : Filter
    {
        private static readonly int s_BlendTexId = Shader.PropertyToID("_BlendTex");
        private static readonly int s_BlendParamsId = Shader.PropertyToID("_BlendParams");

        [SerializeField]
        private NoiseSettings m_noiseSettings;

        [SerializeField]
        private NoiseSettings m_noiseSource;

        [SerializeField]
        private bool m_isLocalSpace;

        [SerializeField]
        private bool m_useHeightmap;

        public override string GetDisplayName() => "Noise";
        public override string GetToolTip() => "Masks the brush using procedural GPU noise settings.";

        public override List<UnityEngine.Object> GetObjectsToSerialize()
        {
            var list = new List<UnityEngine.Object>();
            if (m_noiseSettings != null) list.Add(m_noiseSettings);
            if (m_noiseSource != null && m_noiseSource != m_noiseSettings) list.Add(m_noiseSource);
            return list;
        }

        protected override void OnEval(FilterContext fc, RenderTexture sourceRenderTexture, RenderTexture destinationRenderTexture)
        {
            NoiseSettings settings = m_noiseSettings != null ? m_noiseSettings : m_noiseSource;
            if (settings == null)
            {
                Graphics.Blit(sourceRenderTexture, destinationRenderTexture);
                return;
            }

            RTHandle noiseRT = RTUtils.GetTempHandle(
                destinationRenderTexture.width,
                destinationRenderTexture.height,
                0,
                NoiseUtils.singleChannelFormat).WithName("NoiseFilterRT");

            try
            {
                Matrix4x4? worldTransform = null;
                if (!m_isLocalSpace && fc != null)
                {
                    float scale = Mathf.Max(fc.brushSize, 1e-4f);
                    Matrix4x4 brushMatrix = Matrix4x4.TRS(
                        fc.brushPos,
                        Quaternion.Euler(0f, fc.brushRotation, 0f),
                        new Vector3(scale, scale, scale));
                    Matrix4x4 baseTrs = settings.transformSettings != null ? settings.transformSettings.trs : Matrix4x4.identity;
                    worldTransform = baseTrs * brushMatrix;
                }

                Texture posTex = null;
                if (m_useHeightmap && fc != null)
                {
                    RTHandle heightHandle = fc.rtHandleCollection?[FilterContext.Keywords.Heightmap];
                    if (heightHandle != null)
                        posTex = heightHandle.RT;
                }

                NoiseUtils.Blit2D(settings, noiseRT.RT, null, worldTransform, posTex, heightmapAsY: posTex != null);
                Material blendMat = FilterUtility.blendModesMaterial;
                if (blendMat != null)
                {
                    blendMat.SetTexture(s_BlendTexId, noiseRT.RT);
                    blendMat.SetVector(s_BlendParamsId, new Vector4(1f, 0f, 0f, 0f));
                    Graphics.Blit(sourceRenderTexture, destinationRenderTexture, blendMat, 0);
                }
                else
                {
                    Graphics.Blit(noiseRT.RT, destinationRenderTexture);
                }
            }
            finally
            {
                RTUtils.Release(noiseRT);
            }
        }
    }
}
