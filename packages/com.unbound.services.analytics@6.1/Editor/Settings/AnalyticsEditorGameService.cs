// Copyright (c) Unbound Contributors. Licensed under the MIT License.

namespace Unity.Services.Analytics.Editor.Settings
{
    internal sealed class AnalyticsEditorGameService
    {
        internal string Name => "Analytics";

        internal bool IsInitialized => AnalyticsService.CurrentOrNull != null;
    }
}
