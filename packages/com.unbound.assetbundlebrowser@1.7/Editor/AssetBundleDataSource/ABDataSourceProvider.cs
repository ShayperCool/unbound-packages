// Copyright (c) 2026 Unbound Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace AssetBundleBrowser.AssetBundleDataSource
{
    /// <summary>
    /// Reflection-based provider discovery for <see cref="ABDataSource"/> implementations.
    /// </summary>
    internal static class ABDataSourceProviderUtility
    {
        private static List<Type> s_CustomABDataSourceTypes;
        private static List<MethodInfo> s_FactoryMethods;

        internal static List<Type> CustomABDataSourceTypes
        {
            get
            {
                if (s_CustomABDataSourceTypes == null)
                {
                    DiscoverProviders();
                }
                return s_CustomABDataSourceTypes;
            }
        }

        internal static void InvalidateCache()
        {
            s_CustomABDataSourceTypes = null;
            s_FactoryMethods = null;
        }

        internal static List<ABDataSource> CreateAllDataSources()
        {
            if (s_CustomABDataSourceTypes == null || s_FactoryMethods == null)
            {
                DiscoverProviders();
            }

            var sources = new List<ABDataSource>(s_FactoryMethods.Count);
            for (int i = 0; i < s_FactoryMethods.Count; i++)
            {
                MethodInfo factory = s_FactoryMethods[i];
                try
                {
                    var created = factory.Invoke(null, null) as List<ABDataSource>;
                    if (created == null)
                    {
                        continue;
                    }

                    for (int j = 0; j < created.Count; j++)
                    {
                        ABDataSource ds = created[j];
                        if (ds != null)
                        {
                            sources.Add(ds);
                        }
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning(
                        "AssetBundleBrowser: Failed invoking CreateDataSources on " +
                        s_CustomABDataSourceTypes[i].FullName + ": " + ex.Message);
                }
            }

            if (sources.Count == 0)
            {
                sources.Add(new AssetDatabaseABDataSource());
            }

            return sources;
        }

        private static void DiscoverProviders()
        {
            var discoveredTypes = new List<Type>();
            var discoveredMethods = new List<MethodInfo>();

            Type builtInType = typeof(AssetDatabaseABDataSource);
            MethodInfo builtInFactory = FindCreateDataSourcesMethod(builtInType);
            if (builtInFactory != null)
            {
                discoveredTypes.Add(builtInType);
                discoveredMethods.Add(builtInFactory);
            }

            Type ifaceType = typeof(ABDataSource);
            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int a = 0; a < assemblies.Length; a++)
            {
                Assembly asm = assemblies[a];
                if (asm == null)
                {
                    continue;
                }

                Type[] types;
                try
                {
                    types = asm.GetTypes();
                }
                catch (ReflectionTypeLoadException rtle)
                {
                    types = rtle.Types;
                }
                catch (Exception)
                {
                    continue;
                }

                if (types == null)
                {
                    continue;
                }

                for (int t = 0; t < types.Length; t++)
                {
                    Type candidate = types[t];
                    if (candidate == null ||
                        candidate == ifaceType ||
                        candidate == builtInType ||
                        candidate.IsInterface ||
                        candidate.IsAbstract ||
                        candidate.IsGenericTypeDefinition ||
                        candidate.ContainsGenericParameters)
                    {
                        continue;
                    }

                    if (!ifaceType.IsAssignableFrom(candidate))
                    {
                        continue;
                    }

                    MethodInfo factory = FindCreateDataSourcesMethod(candidate);
                    if (factory == null)
                    {
                        continue;
                    }

                    discoveredTypes.Add(candidate);
                    discoveredMethods.Add(factory);
                }
            }

            s_CustomABDataSourceTypes = discoveredTypes;
            s_FactoryMethods = discoveredMethods;
        }

        private static MethodInfo FindCreateDataSourcesMethod(Type type)
        {
            try
            {
                MethodInfo mi = type.GetMethod(
                    "CreateDataSources",
                    BindingFlags.Public | BindingFlags.Static,
                    null,
                    Type.EmptyTypes,
                    null);

                if (mi != null && mi.ReturnType == typeof(List<ABDataSource>))
                {
                    return mi;
                }
            }
            catch (Exception)
            {
                // Ignore malformed or ambiguous provider types.
            }

            return null;
        }
    }
}
