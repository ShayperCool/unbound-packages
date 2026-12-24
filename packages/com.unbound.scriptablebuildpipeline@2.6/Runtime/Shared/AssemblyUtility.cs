using System;
using System.Collections.Generic;
using System.Reflection;

namespace UnityEditor.Build.Pipeline.Utilities
{
    public static class AssemblyUtility
    {
        public static IEnumerable<Assembly> GetAssemblies()
        {
            return AppDomain.CurrentDomain.GetAssemblies();
        }
    }
}
