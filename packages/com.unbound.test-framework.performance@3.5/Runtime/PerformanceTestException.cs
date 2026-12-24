// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;

namespace Unity.PerformanceTesting.Exceptions
{
    [Serializable]
    public class PerformanceTestException : Exception
    {
        public PerformanceTestException(string message) : base(message)
        {
        }
    }
}
