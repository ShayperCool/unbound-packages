// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;

namespace Unity.PerformanceTesting.Data
{
    [Serializable]
    public class Player
    {
        [RequiredMember] public bool Development;
        [RequiredMember] public int ScreenWidth;
        [RequiredMember] public int ScreenHeight;
        [RequiredMember] public int ScreenRefreshRate;
        [RequiredMember] public bool Fullscreen;
        [RequiredMember] public int Vsync;
        [RequiredMember] public int AntiAliasing;
        [RequiredMember] public bool Batchmode;
        [RequiredMember] public string RenderThreadingMode;
        [RequiredMember] public bool MtRendering;
        [RequiredMember] public bool GraphicsJobs;
        [RequiredMember] public bool GpuSkinning;
        [RequiredMember] public string Platform;
        [RequiredMember] public string ColorSpace;
        [RequiredMember] public string AnisotropicFiltering;
        [RequiredMember] public string BlendWeights;
        [RequiredMember] public string GraphicsApi;
        [RequiredMember] public string ScriptingBackend;
        [RequiredMember] public string AndroidTargetSdkVersion;
        [RequiredMember] public string AndroidBuildSystem;
        [RequiredMember] public string BuildTarget;
        [RequiredMember] public string StereoRenderingPath;
    }
}
