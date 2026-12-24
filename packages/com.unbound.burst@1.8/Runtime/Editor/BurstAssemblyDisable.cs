// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;

namespace Unity.Burst.Editor
{
    [Serializable]
    internal class BackwardsCompatWrapper
    {
        public BurstDisableSettings MonoBehaviour;
    }

    [Serializable]
    internal class BurstDisableSettings
    {
        public string[] DisabledAssemblies;
    }

    internal static class BurstAssemblyDisable
    {
    }
}
