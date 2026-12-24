// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using NUnit.Framework;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;
using Unity.PerformanceTesting.Data;
using UnityEngine;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace Unity.PerformanceTesting
{
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    public class PerformanceAttribute : CategoryAttribute, IOuterUnityTestAction, IApplyToTest
    {
        internal const string RunInfoPrefix = "##performancetestruninfo2:";
        internal const string TestResultPrefix = "##performancetestresult2:";

        public double Threshold { get; }

        public PerformanceAttribute() : base("Performance")
        {
            Threshold = -1.0;
        }

        public PerformanceAttribute(double threshold) : base("Performance")
        {
            Threshold = threshold;
        }

        public new void ApplyToTest(Test test)
        {
            if (test == null)
                return;

            if (Threshold > 0.0)
                test.Properties.Add("Threshold", Threshold);

            base.ApplyToTest(test);
        }

        public IEnumerator BeforeTest(ITest test)
        {
            if (RunSettings.Instance == null)
                RunSettings.Instance = ResourcesLoader.LoadRunSettings();

            if (PerformanceTest.Active == null)
            {
                var helperGo = new GameObject("PerformanceTestHelper");
                helperGo.hideFlags = HideFlags.HideAndDontSave;
                if (Application.isPlaying)
                    Object.DontDestroyOnLoad(helperGo);

                var helper = helperGo.AddComponent<PerformanceTestHelper>();
                PerformanceTest.ActiveHelperObject = helperGo;

                var active = new PerformanceTest();
                PopulateTestMetadata(active, test);
                helper.ActiveTest = active;
            }

            yield return null;
        }

        public IEnumerator AfterTest(ITest test)
        {
            DestroyHelperObjects();

            PerformanceTest.DisposeAllTracked();

            var active = PerformanceTest.Active;
            if (active != null)
            {
                try
                {
                    active.CalculateStatisticalValues();

                    try
                    {
                        PerformanceTest.InvokeOnTestEnded();
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"An exception occurred in OnTestEnd callback: {ex}");
                    }

                    EmitWireOutput(active);
                }
                finally
                {
                    PerformanceTest.Active = null;
                    GC.Collect();
                }
            }
            else
            {
                GC.Collect();
            }

            yield return null;
        }

        private static void DestroyHelperObjects()
        {
            if (PerformanceTest.ActiveHelperObject != null)
            {
                Object.DestroyImmediate(PerformanceTest.ActiveHelperObject);
                PerformanceTest.ActiveHelperObject = null;
            }

            var lingering = Resources.FindObjectsOfTypeAll<PerformanceTestHelper>();
            for (int i = 0; i < lingering.Length; i++)
            {
                var helper = lingering[i];
                if (helper != null && helper.gameObject != null)
                    Object.DestroyImmediate(helper.gameObject);
            }
        }

        private static void PopulateTestMetadata(PerformanceTest active, ITest test)
        {
            if (test == null)
            {
                active.Version = "1";
                return;
            }

            string rawName = test.Name ?? string.Empty;
            int parenIdx = rawName.IndexOf('(');
            string strippedMethodName = parenIdx >= 0 ? rawName.Substring(0, parenIdx) : rawName;

            active.ClassName = test.ClassName;
            active.MethodName = strippedMethodName;
            active.Name = !string.IsNullOrEmpty(test.MethodName) && !string.Equals(test.MethodName, strippedMethodName, StringComparison.Ordinal)
                ? $"{test.ClassName}.{test.MethodName}.{rawName}"
                : test.FullName;

            active.Categories = CollectCategories(test);
            active.Version = ResolveVersion(test);

            object thresholdProp = test.Properties?.Get("Threshold");
            active.Threshold = thresholdProp != null ? Convert.ToDouble(thresholdProp, CultureInfo.InvariantCulture) : -1.0;
        }

        private static List<string> CollectCategories(ITest test)
        {
            var result = new List<string>();
            var current = test;
            while (current != null)
            {
                var cats = current.Properties?["Category"];
                if (cats != null)
                {
                    foreach (object item in cats)
                    {
                        if (item is string cat && !result.Contains(cat))
                            result.Add(cat);
                    }
                }
                current = current.Parent;
            }
            return result;
        }

        private static string ResolveVersion(ITest test)
        {
            string methodVersion = ExtractVersionString(test);
            string classVersion = null;

            var parent = test.Parent;
            while (parent != null)
            {
                string candidate = ExtractVersionString(parent);
                if (!string.IsNullOrEmpty(candidate))
                {
                    classVersion = candidate;
                    break;
                }
                parent = parent.Parent;
            }

            if (classVersion == null && test.Method?.TypeInfo != null)
            {
                var attrs = test.Method.TypeInfo.GetCustomAttributes<VersionAttribute>(true);
                if (attrs != null && attrs.Length > 0)
                    classVersion = attrs[0].Version;
            }

            bool hasClass = !string.IsNullOrEmpty(classVersion);
            bool hasMethod = !string.IsNullOrEmpty(methodVersion);

            if (hasClass && hasMethod)
                return $"{classVersion}.{methodVersion}";
            if (hasClass)
                return $"{classVersion}.1";
            if (hasMethod)
                return methodVersion;
            return "1";
        }

        private static string ExtractVersionString(ITest test)
        {
            var versions = test?.Properties?["Version"];
            if (versions == null || versions.Count == 0)
                return null;

            object first = versions[0];
            if (first is VersionAttribute attr)
                return attr.Version;
            return first?.ToString();
        }

        private static void EmitWireOutput(PerformanceTest active)
        {
            string summary = active.ToString();
            if (!string.IsNullOrEmpty(summary))
                TestContext.Out.WriteLine(summary);

            string json = SerializePerformanceTest(active);
            TestContext.Out.WriteLine(TestResultPrefix + json);

            if (!PlayerCallbacks.Saved)
            {
                var run = Metadata.GetFromResources();
                if (run.Date == 0)
                    run.Date = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                TestContext.Out.WriteLine(RunInfoPrefix + JsonUtility.ToJson(run));
                PlayerCallbacks.Saved = true;
            }
        }

        private static string SerializePerformanceTest(PerformanceTest active)
        {
            string json = JsonUtility.ToJson(active);
            if (active.Threshold > 0.0 && !string.IsNullOrEmpty(json) && json[json.Length - 1] == '}')
            {
                string thresholdVal = active.Threshold.ToString("R", CultureInfo.InvariantCulture);
                return json.Substring(0, json.Length - 1) + ",\"Threshold\":" + thresholdVal + "}";
            }

            return json;
        }
    }
}
