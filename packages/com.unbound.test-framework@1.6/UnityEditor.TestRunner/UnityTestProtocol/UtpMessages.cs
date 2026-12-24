// MIT License - Copyright (c) 2026 Unbound Contributors

using System;

namespace UnityEditor.TestTools.TestRunner.UnityTestProtocol
{
    [Serializable]
    internal class Message
    {
        public string type;
        public ulong time;
        public int version;
        public string phase;
        public int processId;
    }

    [Serializable]
    internal class BuildSettings
    {
        public string Platform;
        public string BuildTarget;
        public bool DevelopmentPlayer;
        public string AndroidBuildSystem;
    }

    [Serializable]
    internal class BuildSettingsMessage : Message
    {
        public BuildSettings BuildSettings;
    }

    [Serializable]
    internal class PlayerSettings
    {
        public string ScriptingBackend;
        public bool MtRendering;
        public bool GraphicsJobs;
        public bool GpuSkinning;
        public string GraphicsApi;
        public string Batchmode;
        public string StereoRenderingPath;
        public string RenderThreadingMode;
        public string AndroidMinimumSdkVersion;
        public string AndroidTargetSdkVersion;
        public string ScriptingRuntimeVersion;
        public string AndroidTargetArchitecture;
        public bool StripEngineCode;
    }

    [Serializable]
    internal class PlayerSettingsMessage : Message
    {
        public PlayerSettings PlayerSettings;
    }

    [Serializable]
    internal class PlayerSystemInfo
    {
        public string OperatingSystem;
        public string DeviceModel;
        public string DeviceName;
        public string ProcessorType;
        public int ProcessorCount;
        public string GraphicsDeviceName;
        public int SystemMemorySize;
        public string XrModel;
        public string XrDevice;
    }

    [Serializable]
    internal class PlayerSystemInfoMessage : Message
    {
        public PlayerSystemInfo PlayerSystemInfo;
    }

    [Serializable]
    internal class QualitySettings
    {
        public int Vsync;
        public int AntiAliasing;
        public string ColorSpace;
        public string AnisotropicFiltering;
        public string BlendWeights;
    }

    [Serializable]
    internal class QualitySettingsMessage : Message
    {
        public QualitySettings QualitySettings;
    }

    [Serializable]
    internal class ScreenSettings
    {
        public int ScreenWidth;
        public int ScreenHeight;
        public int ScreenRefreshRate;
        public bool Fullscreen;
    }
}
