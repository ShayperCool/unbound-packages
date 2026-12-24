// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
#if HDRP_AVAILABLE
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.Rendering.HighDefinition.Attributes;
#endif

namespace UnityEditor.Recorder.Input
{
    internal class AOVCameraDebugFrameworkInput : CameraInput
    {
        private readonly Dictionary<AOVType, RenderTexture> m_AovTextures = new Dictionary<AOVType, RenderTexture>();
#if HDRP_AVAILABLE
        private HDAdditionalCameraData m_HdCameraData;
        private readonly Dictionary<(AOVType, AOVBuffers), RTHandle> m_CachedRtHandles = new Dictionary<(AOVType, AOVBuffers), RTHandle>();
#endif

        public RenderTexture GetAovTexture(AOVType aov)
        {
            return m_AovTextures.TryGetValue(aov, out var rt) ? rt : null;
        }

        protected internal override void BeginRecording(RecordingSession session)
        {
            if (!HdrpHelper.IsHdrpActive())
                throw new InvalidOperationException("AOV capture requires High Definition Render Pipeline (HDRP).");

            base.BeginRecording(session);
            if (!(session?.settings is AOVRecorderSettings aovSettings))
                return;

            var selected = aovSettings.GetAOVSelection();
            bool isExr = aovSettings.OutputFormat == ImageRecorderSettings.ImageRecorderOutputFormat.EXR;
            var fmt = isExr ? RenderTextureFormat.ARGBHalf : RenderTextureFormat.ARGB32;

            for (int i = 0; i < selected.Length; i++)
            {
                var rt = new RenderTexture(OutputWidth, OutputHeight, 0, fmt)
                {
                    hideFlags = HideFlags.HideAndDontSave
                };
                rt.Create();
                m_AovTextures[selected[i]] = rt;
            }

#if HDRP_AVAILABLE
            ConfigureHdrpAovRequests(selected, isExr);
#endif
        }

#if HDRP_AVAILABLE
        private void ConfigureHdrpAovRequests(AOVType[] selected, bool isExr)
        {
            if (TargetCamera == null || selected == null || selected.Length == 0)
                return;

            m_HdCameraData = TargetCamera.GetComponent<HDAdditionalCameraData>();
            if (m_HdCameraData == null)
                return;

            GraphicsFormat rtColorFormat = isExr
                ? GraphicsFormat.R16G16B16A16_SFloat
                : GraphicsFormat.R8G8B8A8_UNorm;

            var builder = new AOVRequestBuilder();
            for (int i = 0; i < selected.Length; i++)
            {
                var aov = selected[i];
                var destRt = m_AovTextures[aov];
                var request = CreateHdrpRequestForAov(aov);
                var buffers = GetHdrpBuffersForAov(aov);

                // Pre-allocate reusable RTHandle per (aov, bufferId) with HDR format when recording EXR
                for (int b = 0; b < buffers.Length; b++)
                {
                    var key = (aov, buffers[b]);
                    if (!m_CachedRtHandles.ContainsKey(key))
                    {
                        m_CachedRtHandles[key] = RTHandles.Alloc(
                            OutputWidth,
                            OutputHeight,
                            colorFormat: rtColorFormat,
                            name: $"RecorderAOV_{aov}_{buffers[b]}");
                    }
                }

                builder.Add(
                    request,
                    bufferId =>
                    {
                        var key = (aov, bufferId);
                        if (!m_CachedRtHandles.TryGetValue(key, out var handle) || handle == null)
                        {
                            handle = RTHandles.Alloc(
                                OutputWidth,
                                OutputHeight,
                                colorFormat: rtColorFormat,
                                name: $"RecorderAOV_{aov}_{bufferId}");
                            m_CachedRtHandles[key] = handle;
                        }
                        return handle;
                    },
                    null,
                    buffers,
                    (cmd, textures, customPassTextures, properties) =>
                    {
                        if (textures != null && textures.Count > 0 && textures[0] != null && destRt != null)
                            cmd.Blit(textures[0], destRt);
                    });
            }

            m_HdCameraData.SetAOVRequests(builder.Build());
        }

        private static AOVRequest CreateHdrpRequestForAov(AOVType aov)
        {
            var req = AOVRequest.NewDefault();
            switch (aov)
            {
                case AOVType.Albedo: return req.SetFullscreenOutput(MaterialSharedProperty.Albedo);
                case AOVType.Normal: return req.SetFullscreenOutput(MaterialSharedProperty.Normal);
                case AOVType.Smoothness: return req.SetFullscreenOutput(MaterialSharedProperty.Smoothness);
                case AOVType.AmbientOcclusion: return req.SetFullscreenOutput(MaterialSharedProperty.AmbientOcclusion);
                case AOVType.Metal: return req.SetFullscreenOutput(MaterialSharedProperty.Metal);
                case AOVType.Specular: return req.SetFullscreenOutput(MaterialSharedProperty.Specular);
                case AOVType.Alpha: return req.SetFullscreenOutput(MaterialSharedProperty.Alpha);
                case AOVType.DirectDiffuse: return req.SetFullscreenOutput(LightingProperty.DirectDiffuseOnly);
                case AOVType.DirectSpecular: return req.SetFullscreenOutput(LightingProperty.DirectSpecularOnly);
                case AOVType.IndirectDiffuse: return req.SetFullscreenOutput(LightingProperty.IndirectDiffuseOnly);
                case AOVType.Reflection: return req.SetFullscreenOutput(LightingProperty.ReflectionOnly);
                case AOVType.Refraction: return req.SetFullscreenOutput(LightingProperty.RefractionOnly);
                case AOVType.Emissive: return req.SetFullscreenOutput(LightingProperty.EmissiveOnly);
                case AOVType.Depth: return req.SetFullscreenOutput(DebugFullScreen.Depth);
                case AOVType.MotionVectors: return req.SetFullscreenOutput(DebugFullScreen.MotionVectors);
                case AOVType.Beauty:
                default: return req;
            }
        }

        private static AOVBuffers[] GetHdrpBuffersForAov(AOVType aov)
        {
            // All configured AOV requests render into the fullscreen color output buffer (including DebugFullScreen.Depth and MotionVectors).
            return new[] { AOVBuffers.Output };
        }
#endif

        protected internal override void NewFrameReady(RecordingSession session)
        {
            // base.NewFrameReady renders TargetCamera once (triggering HDRP AOVRequests on that render).
            base.NewFrameReady(session);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
#if HDRP_AVAILABLE
                if (m_HdCameraData != null)
                {
                    m_HdCameraData.SetAOVRequests(null);
                    m_HdCameraData = null;
                }
                foreach (var kv in m_CachedRtHandles)
                    kv.Value?.Release();
                m_CachedRtHandles.Clear();
#endif
                foreach (var kv in m_AovTextures)
                {
                    if (kv.Value != null)
                    {
                        kv.Value.Release();
                        UnityHelpers.Destroy(kv.Value);
                    }
                }
                m_AovTextures.Clear();
            }
            base.Dispose(disposing);
        }
    }
}
