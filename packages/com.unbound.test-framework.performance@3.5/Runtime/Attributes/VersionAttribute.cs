// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using NUnit.Framework;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;

namespace Unity.PerformanceTesting
{
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
    public class VersionAttribute : NUnitAttribute, IApplyToTest
    {
        public string Version { get; }

        public VersionAttribute(string version)
        {
            Version = version;
        }

        public void ApplyToTest(Test test)
        {
            if (test == null)
                return;

            test.Properties.Add("Version", this);
        }
    }
}
