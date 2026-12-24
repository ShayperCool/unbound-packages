// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;

namespace Unity.Burst.CompilerServices
{
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
    public class IgnoreWarningAttribute : Attribute
    {
        public IgnoreWarningAttribute(int warning)
        {
        }
    }
}
