using System;
using UnityEngine.Scripting;

namespace UnityEngine.Rendering.PostProcessing
{
    [Serializable]
    [Preserve]
    public sealed class TemporalAntialiasing
    {
        [Tooltip("The diameter (in texels) inside which jitter samples are spread. Smaller values result in crisper but more aliased output, while larger values result in more stable, but blurrier, output.")]
        [Range(0.1f, 1f)]
        public float jitterSpread = 0.75f;

        [Tooltip("Controls the amount of sharpening applied to the color buffer. High values may introduce dark-border artifacts.")]
        [Range(0f, 3f)]
        public float sharpness = 0.25f;

        [Tooltip("The blend coefficient for a stationary fragment. Controls the percentage of history sample blended into the final color.")]
        [Range(0f, 0.99f)]
        public float stationaryBlending = 0.95f;

        [Tooltip("The blend coefficient for a fragment with significant motion. Controls the percentage of history sample blended into the final color.")]
        [Range(0f, 0.99f)]
        public float motionBlending = 0.85f;

        public Func<Camera, Vector2, Matrix4x4> jitteredMatrixFunc;

        public Vector2 jitter { get; private set; }
        public int sampleIndex { get; private set; }

        const int k_SampleCount = 8;
        const int k_NumEyes = 2;
        const int k_NumHistoryTextures = 2;

        readonly RenderTexture[][] m_HistoryTextures = new RenderTexture[k_NumEyes][];
        readonly int[] m_HistoryPingPong = new int[k_NumEyes];
        bool m_ResetHistory = true;

        public bool IsSupported()
        {
            return SystemInfo.supportedRenderTargetCount >= 2
                && SystemInfo.supportsMotionVectors
                && SystemInfo.graphicsDeviceType != GraphicsDeviceType.OpenGLES2;
        }

        internal DepthTextureMode GetCameraFlags()
        {
            return DepthTextureMode.Depth | DepthTextureMode.MotionVectors;
        }

        internal void ResetHistory()
        {
            m_ResetHistory = true;
        }

        Vector2 GenerateRandomOffset()
        {
            var offset = new Vector2(
                HaltonSeq.Get((sampleIndex & 1023) + 1, 2) - 0.5f,
                HaltonSeq.Get((sampleIndex & 1023) + 1, 3) - 0.5f
            );

            if (++sampleIndex >= k_SampleCount)
                sampleIndex = 0;

            return offset;
        }

        public Matrix4x4 GetJitteredProjectionMatrix(Camera camera)
        {
            jitter = GenerateRandomOffset();
            jitter *= jitterSpread;

            Matrix4x4 cameraProj;
            if (jitteredMatrixFunc != null)
            {
                cameraProj = jitteredMatrixFunc(camera, jitter);
            }
            else
            {
                cameraProj = camera.orthographic
                    ? RuntimeUtilities.GetJitteredOrthographicProjectionMatrix(camera, jitter)
                    : RuntimeUtilities.GetJitteredPerspectiveProjectionMatrix(camera, jitter);
            }

            jitter = new Vector2(jitter.x / Mathf.Max(1, camera.pixelWidth), jitter.y / Mathf.Max(1, camera.pixelHeight));
            return cameraProj;
        }

        public void ConfigureJitteredProjectionMatrix(PostProcessRenderContext context)
        {
            var camera = context.camera;
            if (camera == null)
                return;

            camera.nonJitteredProjectionMatrix = camera.projectionMatrix;
            camera.projectionMatrix = GetJitteredProjectionMatrix(camera);
            camera.useJitteredProjectionMatrixForTransparentRendering = false;
        }

        public void ConfigureStereoJitteredProjectionMatrices(PostProcessRenderContext context)
        {
            ConfigureJitteredProjectionMatrix(context);
        }

        RenderTexture CheckHistory(int id, PostProcessRenderContext context)
        {
            int activeEye = context.xrActiveEye;
            if (m_HistoryTextures[activeEye] == null)
                m_HistoryTextures[activeEye] = new RenderTexture[k_NumHistoryTextures];

            var rt = m_HistoryTextures[activeEye][id];
            if (m_ResetHistory || rt == null || !rt.IsCreated())
            {
                RenderTexture.ReleaseTemporary(rt);
                rt = context.GetScreenSpaceTemporaryRT(0, context.sourceFormat);
                rt.name = "Temporal Anti-aliasing History id #" + id;
                rt.filterMode = FilterMode.Bilinear;
                m_HistoryTextures[activeEye][id] = rt;
                context.command.BlitFullscreenTriangle(context.source, rt);
            }
            else if (rt.width != context.width || rt.height != context.height)
            {
                RenderTexture.ReleaseTemporary(rt);
                rt = context.GetScreenSpaceTemporaryRT(0, context.sourceFormat);
                rt.name = "Temporal Anti-aliasing History id #" + id;
                rt.filterMode = FilterMode.Bilinear;
                m_HistoryTextures[activeEye][id] = rt;
                context.command.BlitFullscreenTriangle(context.source, rt);
            }

            return rt;
        }

        internal void Render(PostProcessRenderContext context)
        {
            var sheet = context.propertySheets.Get(context.resources.shaders.temporalAntialiasing);
            var cmd = context.command;
            cmd.BeginSample("TemporalAntialiasing");

            int pp = m_HistoryPingPong[context.xrActiveEye];
            var historyRead = CheckHistory(pp % 2, context);
            var historyWrite = CheckHistory((pp + 1) % 2, context);
            m_HistoryPingPong[context.xrActiveEye] = (pp + 1) % 2;

            sheet.properties.SetVector(ShaderIDs.Jitter, jitter);
            sheet.properties.SetFloat(ShaderIDs.Sharpness, sharpness);
            sheet.properties.SetVector(ShaderIDs.FinalBlendParameters, new Vector4(stationaryBlending, motionBlending, 6000f, 0f));
            sheet.properties.SetTexture(ShaderIDs.HistoryTex, historyRead);

            cmd.BlitFullscreenTriangle(context.source, historyWrite, sheet, 0);
            cmd.BlitFullscreenTriangle(historyWrite, context.destination);

            m_ResetHistory = false;
            cmd.EndSample("TemporalAntialiasing");
        }

        internal void Release()
        {
            for (int eye = 0; eye < k_NumEyes; eye++)
            {
                if (m_HistoryTextures[eye] != null)
                {
                    for (int i = 0; i < k_NumHistoryTextures; i++)
                    {
                        if (m_HistoryTextures[eye][i] != null)
                        {
                            RenderTexture.ReleaseTemporary(m_HistoryTextures[eye][i]);
                            m_HistoryTextures[eye][i] = null;
                        }
                    }
                    m_HistoryTextures[eye] = null;
                }
            }
            sampleIndex = 0;
            m_ResetHistory = true;
        }
    }
}
