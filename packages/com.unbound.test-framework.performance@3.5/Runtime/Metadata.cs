// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using Unity.PerformanceTesting.Data;
using UnityEngine;

namespace Unity.PerformanceTesting
{
    public static class Metadata
    {
        public static Hardware GetHardware()
        {
            return new Hardware
            {
                OperatingSystem = SystemInfo.operatingSystem,
                DeviceModel = SystemInfo.deviceModel,
                DeviceName = SystemInfo.deviceName,
                ProcessorType = SystemInfo.processorType,
                ProcessorCount = SystemInfo.processorCount,
                GraphicsDeviceName = SystemInfo.graphicsDeviceName,
                SystemMemorySizeMB = SystemInfo.systemMemorySize
            };
        }

        public static void SetPlayerSettings(Run run)
        {
            if (run == null)
                return;

            if (run.Player == null)
                run.Player = new Player();

            var player = run.Player;
            player.Development = Debug.isDebugBuild;
            player.ScreenWidth = Screen.width;
            player.ScreenHeight = Screen.height;
#if UNITY_2022_2_OR_NEWER
            player.ScreenRefreshRate = (int)Math.Round(Screen.currentResolution.refreshRateRatio.value);
#else
            player.ScreenRefreshRate = Screen.currentResolution.refreshRate;
#endif
            player.Fullscreen = Screen.fullScreen;
            player.Vsync = QualitySettings.vSyncCount;
            player.AntiAliasing = QualitySettings.antiAliasing;
            player.Batchmode = Application.isBatchMode;

            string threadingMode = SystemInfo.renderingThreadingMode.ToString();
            player.RenderThreadingMode = threadingMode;
            player.MtRendering = SystemInfo.graphicsMultiThreaded;
            player.GraphicsJobs = threadingMode.IndexOf("Job", StringComparison.InvariantCultureIgnoreCase) >= 0;
            player.Platform = Application.platform.ToString();
            player.ColorSpace = QualitySettings.activeColorSpace.ToString();
            player.AnisotropicFiltering = QualitySettings.anisotropicFiltering.ToString();
            player.BlendWeights = QualitySettings.skinWeights.ToString();
            player.GraphicsApi = SystemInfo.graphicsDeviceType.ToString();
        }

        public static void SetRuntimeSettings(Run run)
        {
            if (run == null)
                return;

            run.Hardware = GetHardware();
            SetPlayerSettings(run);
            run.TestSuite = Application.isPlaying ? "Playmode" : "Editmode";
        }

        public static Run GetFromResources()
        {
            var run = ResourcesLoader.LoadRun() ?? new Run();
            SetRuntimeSettings(run);
            return run;
        }
    }
}
