// MIT License - Copyright (c) 2026 Unbound Contributors

using System;
using UnityEngine.TestRunner.NUnitExtensions.Runner;
using UnityEngine.TestTools.TestRunner.GUI;

namespace UnityEngine.TestTools.TestRunner
{
    [Serializable]
    internal class PlaymodeTestsControllerSettings
    {
        [SerializeField]
        public RuntimeTestRunnerFilter[] filters;

        public bool sceneBased;
        public string originalScene;
        public string bootstrapScene;
        public string[] orderedTestNames;
        public FeatureFlags featureFlags = new FeatureFlags();

        [SerializeField]
        public int retryCount;

        [SerializeField]
        public int repeatCount;

        [SerializeField]
        public bool automated;

        [SerializeField]
        public int randomOrderSeed;
    }
}
