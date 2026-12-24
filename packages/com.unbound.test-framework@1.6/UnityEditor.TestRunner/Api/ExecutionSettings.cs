// MIT License - Copyright (c) 2026 Unbound Contributors

using System;
using System.Text;
using UnityEngine;
using UnityEngine.TestRunner.NUnitExtensions.Runner;

namespace UnityEditor.TestTools.TestRunner.Api
{
    [Serializable]
    internal class IgnoreTest
    {
        public string test;
        public string ignoreComment;
    }

    [Serializable]
    public class ExecutionSettings
    {
        [SerializeField]
        private BuildTarget m_TargetPlatform;

        [SerializeField]
        private bool m_HasTargetPlatform;

        [SerializeField]
        internal Filter filter;

        [SerializeField]
        public Filter[] filters;

        [NonSerialized]
        public ITestRunSettings overloadTestRunSettings;

        [SerializeField]
        public bool runSynchronously;

        [SerializeField]
        public int playerHeartbeatTimeout = 600;

        [SerializeField]
        internal string[] orderedTestNames;

        [SerializeField]
        internal IgnoreTest[] ignoreTests;

        [SerializeField]
        internal FeatureFlags featureFlags = new FeatureFlags();

        [SerializeField]
        internal int randomOrderSeed;

        internal BuildTarget? targetPlatform
        {
            get => m_HasTargetPlatform ? (BuildTarget?)m_TargetPlatform : null;
            set
            {
                m_HasTargetPlatform = value.HasValue;
                if (value.HasValue)
                    m_TargetPlatform = value.Value;
            }
        }

        public ExecutionSettings(params Filter[] filtersToExecute)
        {
            filters = filtersToExecute ?? Array.Empty<Filter>();
            if (filters.Length == 1)
                filter = filters[0];
        }

        internal bool HasTargetPlatform => m_HasTargetPlatform || HasFilterTargetPlatform();

        private bool HasFilterTargetPlatform()
        {
            if (filters == null) return false;
            for (int i = 0; i < filters.Length; i++)
            {
                if (filters[i]?.targetPlatform != null)
                    return true;
            }
            return false;
        }

        public override string ToString()
        {
            var sb = new StringBuilder(256);
            sb.Append("ExecutionSettings with details:\n");
            sb.Append("targetPlatform = ").Append(targetPlatform.HasValue ? targetPlatform.Value.ToString() : "null").Append('\n');
            sb.Append("playerHeartbeatTimeout = ").Append(playerHeartbeatTimeout).Append('\n');
            sb.Append("runSynchronously = ").Append(runSynchronously).Append('\n');
            if (filters != null)
            {
                for (int i = 0; i < filters.Length; i++)
                {
                    sb.Append("filters[").Append(i).Append("] = ").Append(filters[i] != null ? filters[i].ToString() : "null");
                }
            }
            return sb.ToString();
        }
    }
}
