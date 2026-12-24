// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;

namespace Unity.PerformanceTesting.Data
{
    [Serializable]
    public class PerformanceTestResult
    {
        [RequiredMember] public string Name;
        [RequiredMember] public string ClassName;
        [RequiredMember] public string MethodName;
        [RequiredMember] public string Version;
        [RequiredMember] public List<string> Categories;
        [RequiredMember] public List<SampleGroup> SampleGroups;
        public double Threshold = -1.0;
    }
}
