// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using UnityEngine;

namespace Unity.Services.Analytics.Data
{
    internal sealed class CommonDataWrapper
    {
        public string SdkVersionValue { get; }
        public string AppVersion { get; }
        public string Platform { get; }

        public CommonDataWrapper()
        {
            SdkVersionValue = SdkVersion.SDK_VERSION;
            AppVersion = Application.version ?? string.Empty;
            Platform = Application.platform.ToString();
        }
    }
}
