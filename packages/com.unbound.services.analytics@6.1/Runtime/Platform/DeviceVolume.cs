// Copyright (c) Unbound Contributors. Licensed under the MIT License.

namespace Unity.Services.Analytics.Platform
{
    internal static class DeviceVolumeProvider
    {
        public static bool VolumeAvailable => false;

        public static float GetDeviceVolume()
        {
            return 0f;
        }
    }
}
