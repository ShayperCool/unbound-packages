// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor.Android;

namespace UnityEngine.Purchasing.RegressionTests
{
    /// <summary>
    /// Regression tests for Android Google Play BillingClient Gradle dependency injection
    /// via <see cref="IPostGenerateGradleAndroidProject"/> in the <c>IAPResolver</c> assembly.
    /// </summary>
    [TestFixture]
    public class IAPResolverGradleCallbackTests
    {
        private const string ExpectedBillingArtifact = "com.android.billingclient:billing:7.1.1";
        private const string BillingCoordinatePrefix = "com.android.billingclient:billing";

        private string m_TempDir;

        [SetUp]
        public void SetUp()
        {
            m_TempDir = Path.Combine(Path.GetTempPath(), "unbound-iap4-gradle-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(m_TempDir);
        }

        [TearDown]
        public void TearDown()
        {
            if (!string.IsNullOrEmpty(m_TempDir) && Directory.Exists(m_TempDir))
            {
                try { Directory.Delete(m_TempDir, recursive: true); } catch { }
            }
        }

        private static IPostGenerateGradleAndroidProject CreateResolverCallback()
        {
            Assembly asm = AppDomain.CurrentDomain.GetAssemblies()
                .FirstOrDefault(a => string.Equals(a.GetName().Name, "IAPResolver", StringComparison.Ordinal));
            Assert.IsNotNull(asm, "Expected Editor assembly 'IAPResolver' to be loaded.");

            Type callbackType = asm.GetTypes()
                .FirstOrDefault(t =>
                    t.IsClass &&
                    !t.IsAbstract &&
                    typeof(IPostGenerateGradleAndroidProject).IsAssignableFrom(t));

            Assert.IsNotNull(
                callbackType,
                "Expected assembly 'IAPResolver' to contain a concrete IPostGenerateGradleAndroidProject implementation.");

            object instance = Activator.CreateInstance(callbackType, nonPublic: true);
            Assert.IsNotNull(instance, $"Failed to instantiate '{callbackType.FullName}'.");
            return (IPostGenerateGradleAndroidProject)instance;
        }

        private static int CountBillingArtifactOccurrences(string text)
        {
            return Regex.Matches(text, @"com\.android\.billingclient:billing(?::[^\s'""\)]+)?").Count;
        }

        [Test]
        public void IAPResolverAssembly_ExposesPostGenerateGradleCallback()
        {
            IPostGenerateGradleAndroidProject callback = CreateResolverCallback();
            Assert.AreEqual("IAPResolver.IAPAndroidDependencies", callback.GetType().FullName);
            Assert.GreaterOrEqual(callback.callbackOrder, 0);
        }

        [Test]
        public void IAPAndroidDependencies_DeclaresBillingClient711ForBilling7Compatibility()
        {
            Assembly asm = AppDomain.CurrentDomain.GetAssemblies()
                .FirstOrDefault(a => string.Equals(a.GetName().Name, "IAPResolver", StringComparison.Ordinal));
            Assert.IsNotNull(asm, "Expected Editor assembly 'IAPResolver' to be loaded.");

            Type depsType = asm.GetType("IAPResolver.IAPAndroidDependencies");
            Assert.IsNotNull(depsType, "Expected IAPResolver.IAPAndroidDependencies type.");
            Assert.AreEqual("7.1.1", depsType.GetField("BillingLibraryVersion")?.GetRawConstantValue());
            Assert.AreEqual(ExpectedBillingArtifact, depsType.GetField("GooglePlayBillingArtifact")?.GetRawConstantValue());

            Type bootstrapType = asm.GetType("UnityEditor.Purchasing.IAPResolverBootstrap");
            Assert.IsNotNull(bootstrapType, "Expected UnityEditor.Purchasing.IAPResolverBootstrap type.");
            Assert.AreEqual("7.1.1",
                bootstrapType.GetField("BillingLibraryVersion", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)?.GetRawConstantValue());

            string gradlePath = Path.Combine(m_TempDir, "build.gradle");
            File.WriteAllText(gradlePath, "dependencies {\n    implementation project(':unbound_compat')\n}\n");
            CreateResolverCallback().OnPostGenerateGradleAndroidProject(m_TempDir);

            string updated = File.ReadAllText(gradlePath);
            StringAssert.Contains("com.android.billingclient:billing:7.1.1", updated);
            StringAssert.DoesNotContain("com.android.billingclient:billing:8.3.0", updated);
        }

        [Test]
        public void StandardPurchasingModule_ReportsV413PackageVersion()
        {
            ConstructorInfo ctor = typeof(StandardPurchasingModule)
                .GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic)
                .FirstOrDefault(c =>
                {
                    ParameterInfo[] parameters = c.GetParameters();
                    return parameters.Length == 2 && parameters[1].ParameterType == typeof(AppStore);
                });
            Assert.IsNotNull(ctor, "Expected private StandardPurchasingModule(UnityUtil, AppStore) constructor.");

            var module = (StandardPurchasingModule)ctor.Invoke(new object[] { null, AppStore.fake });
            Assert.AreEqual("4.13.0", module.Version);
        }

        [Test]
        public void OnPostGenerateGradleAndroidProject_InjectsBillingClientIntoMinimalBuildGradle()
        {
            string gradlePath = Path.Combine(m_TempDir, "build.gradle");
            File.WriteAllText(gradlePath,
                "plugins {\n" +
                "    id 'com.android.application'\n" +
                "}\n\n" +
                "dependencies {\n" +
                "    implementation fileTree(dir: 'libs', include: ['*.jar'])\n" +
                "    implementation project(':unbound_compat')\n" +
                "}\n");

            IPostGenerateGradleAndroidProject callback = CreateResolverCallback();
            callback.OnPostGenerateGradleAndroidProject(m_TempDir);

            string updated = File.ReadAllText(gradlePath);
            StringAssert.Contains($"implementation '{ExpectedBillingArtifact}'", updated);
            Assert.AreEqual(1, CountBillingArtifactOccurrences(updated));
        }

        [Test]
        public void OnPostGenerateGradleAndroidProject_IsIdempotentOnRepeatedInvocations()
        {
            string gradlePath = Path.Combine(m_TempDir, "build.gradle");
            File.WriteAllText(gradlePath,
                "dependencies {\n" +
                "    implementation fileTree(dir: 'libs', include: ['*.jar'])\n" +
                "}\n");

            IPostGenerateGradleAndroidProject callback = CreateResolverCallback();
            callback.OnPostGenerateGradleAndroidProject(m_TempDir);
            string afterFirst = File.ReadAllText(gradlePath);

            callback.OnPostGenerateGradleAndroidProject(m_TempDir);
            string afterSecond = File.ReadAllText(gradlePath);

            Assert.AreEqual(afterFirst, afterSecond, "Second invocation must be byte-identical (idempotent).");
            Assert.AreEqual(1, CountBillingArtifactOccurrences(afterSecond));
            StringAssert.Contains(ExpectedBillingArtifact, afterSecond);
        }

        [Test]
        public void OnPostGenerateGradleAndroidProject_SkipsWhenBillingClientAlreadyPresent()
        {
            string[] existingLines =
            {
                "    implementation 'com.android.billingclient:billing:8.3.0'",
                "    implementation(\"com.android.billingclient:billing:7.1.1\")",
                "    api \"com.android.billingclient:billing:6.2.1\"",
            };

            IPostGenerateGradleAndroidProject callback = CreateResolverCallback();
            for (int i = 0; i < existingLines.Length; i++)
            {
                string subDir = Path.Combine(m_TempDir, "case_" + i);
                Directory.CreateDirectory(subDir);
                string gradlePath = Path.Combine(subDir, "build.gradle");
                string initial =
                    "dependencies {\n" +
                    "    implementation fileTree(dir: 'libs', include: ['*.jar'])\n" +
                    existingLines[i] + "\n" +
                    "}\n";
                File.WriteAllText(gradlePath, initial);

                callback.OnPostGenerateGradleAndroidProject(subDir);

                string after = File.ReadAllText(gradlePath);
                Assert.AreEqual(initial, after, $"Must not duplicate or overwrite existing line: {existingLines[i]}");
                Assert.AreEqual(1, CountBillingArtifactOccurrences(after));
            }
        }

        [Test]
        public void OnPostGenerateGradleAndroidProject_SupportsKotlinDslBuildGradleKts()
        {
            string gradleKtsPath = Path.Combine(m_TempDir, "build.gradle.kts");
            File.WriteAllText(gradleKtsPath,
                "plugins {\n" +
                "    id(\"com.android.application\")\n" +
                "}\n\n" +
                "dependencies {\n" +
                "    implementation(project(\":unbound_compat\"))\n" +
                "}\n");

            IPostGenerateGradleAndroidProject callback = CreateResolverCallback();
            callback.OnPostGenerateGradleAndroidProject(m_TempDir);

            string afterFirst = File.ReadAllText(gradleKtsPath);
            StringAssert.Contains($"implementation(\"{ExpectedBillingArtifact}\")", afterFirst);
            Assert.AreEqual(1, CountBillingArtifactOccurrences(afterFirst));

            callback.OnPostGenerateGradleAndroidProject(m_TempDir);
            Assert.AreEqual(afterFirst, File.ReadAllText(gradleKtsPath));
        }

        [Test]
        public void OnPostGenerateGradleAndroidProject_PreservesCrlfLineEndings()
        {
            string gradlePath = Path.Combine(m_TempDir, "build.gradle");
            File.WriteAllText(gradlePath,
                "dependencies {\r\n" +
                "    implementation fileTree(dir: 'libs', include: ['*.jar'])\r\n" +
                "}\r\n");

            IPostGenerateGradleAndroidProject callback = CreateResolverCallback();
            callback.OnPostGenerateGradleAndroidProject(m_TempDir);

            string updated = File.ReadAllText(gradlePath);
            StringAssert.Contains($"implementation '{ExpectedBillingArtifact}'\r\n", updated);
            Assert.IsFalse(updated.Replace("\r\n", string.Empty).Contains("\n"), "Must not introduce bare LF line endings.");
        }

        [Test]
        public void OnPostGenerateGradleAndroidProject_HandlesSingleLineDependenciesBlock()
        {
            string gradlePath = Path.Combine(m_TempDir, "build.gradle");
            File.WriteAllText(gradlePath, "dependencies {}\n");

            IPostGenerateGradleAndroidProject callback = CreateResolverCallback();
            callback.OnPostGenerateGradleAndroidProject(m_TempDir);

            string afterFirst = File.ReadAllText(gradlePath);
            StringAssert.Contains($"implementation '{ExpectedBillingArtifact}'", afterFirst);
            Assert.AreEqual(1, CountBillingArtifactOccurrences(afterFirst));

            callback.OnPostGenerateGradleAndroidProject(m_TempDir);
            Assert.AreEqual(afterFirst, File.ReadAllText(gradlePath));
        }

        [Test]
        public void OnPostGenerateGradleAndroidProject_StillInjectsWhenBillingAppearsOnlyInResolutionStrategy()
        {
            string gradlePath = Path.Combine(m_TempDir, "build.gradle");
            File.WriteAllText(gradlePath,
                "configurations.all {\n" +
                "    resolutionStrategy {\n" +
                "        force 'com.android.billingclient:billing:7.1.1'\n" +
                "    }\n" +
                "}\n\n" +
                "dependencies {\n" +
                "    implementation fileTree(dir: 'libs', include: ['*.jar'])\n" +
                "}\n");

            IPostGenerateGradleAndroidProject callback = CreateResolverCallback();
            callback.OnPostGenerateGradleAndroidProject(m_TempDir);

            string afterFirst = File.ReadAllText(gradlePath);
            int depsPos = afterFirst.IndexOf("dependencies {", StringComparison.Ordinal);
            StringAssert.Contains($"implementation '{ExpectedBillingArtifact}'", afterFirst.Substring(depsPos));

            callback.OnPostGenerateGradleAndroidProject(m_TempDir);
            Assert.AreEqual(afterFirst, File.ReadAllText(gradlePath));
        }

        [Test]
        public void OnPostGenerateGradleAndroidProject_SkipsWhenLaterTopLevelDependenciesBlockDeclaresBilling()
        {
            string gradlePath = Path.Combine(m_TempDir, "build.gradle");
            string initial =
                "dependencies {\n" +
                "    implementation fileTree(dir: 'libs', include: ['*.jar'])\n" +
                "}\n\n" +
                "dependencies {\n" +
                "    implementation 'com.android.billingclient:billing:8.0.0'\n" +
                "}\n";
            File.WriteAllText(gradlePath, initial);

            IPostGenerateGradleAndroidProject callback = CreateResolverCallback();
            callback.OnPostGenerateGradleAndroidProject(m_TempDir);

            Assert.AreEqual(initial, File.ReadAllText(gradlePath));
        }

        [Test]
        public void OnPostGenerateGradleAndroidProject_DoesNotConfuseBillingKtxWithBillingArtifact()
        {
            string gradlePath = Path.Combine(m_TempDir, "build.gradle");
            File.WriteAllText(gradlePath,
                "dependencies {\n" +
                "    implementation 'com.android.billingclient:billing-ktx:7.1.1'\n" +
                "}\n");

            IPostGenerateGradleAndroidProject callback = CreateResolverCallback();
            callback.OnPostGenerateGradleAndroidProject(m_TempDir);

            string updated = File.ReadAllText(gradlePath);
            StringAssert.Contains($"implementation '{ExpectedBillingArtifact}'", updated);
        }

        [Test]
        public void OnPostGenerateGradleAndroidProject_KotlinDslRawTripleQuotedStringEndingWithBackslash()
        {
            string gradleKtsPath = Path.Combine(m_TempDir, "build.gradle.kts");
            File.WriteAllText(gradleKtsPath,
                "val sdkDir = \"\"\"C:\\sdk\\\"\"\"\n\n" +
                "dependencies {\n" +
                "    implementation(project(\":unbound_compat\"))\n" +
                "}\n");

            IPostGenerateGradleAndroidProject callback = CreateResolverCallback();
            callback.OnPostGenerateGradleAndroidProject(m_TempDir);

            string afterFirst = File.ReadAllText(gradleKtsPath);
            Assert.AreEqual(1, Regex.Matches(afterFirst, @"\bdependencies\s*\{").Count,
                "Must inject into existing dependencies block, not append a duplicate block.");
            StringAssert.Contains($"implementation(\"{ExpectedBillingArtifact}\")", afterFirst);

            callback.OnPostGenerateGradleAndroidProject(m_TempDir);
            Assert.AreEqual(afterFirst, File.ReadAllText(gradleKtsPath));
        }

        [Test]
        public void OnPostGenerateGradleAndroidProject_IgnoresCommentsAndBuildscriptDependencies()
        {
            string gradlePath = Path.Combine(m_TempDir, "build.gradle");
            File.WriteAllText(gradlePath,
                "buildscript {\n" +
                "    dependencies {\n" +
                "        classpath 'com.android.tools.build:gradle:8.7.0'\n" +
                "    }\n" +
                "}\n\n" +
                "dependencies {\n" +
                "    // implementation 'com.android.billingclient:billing:6.2.1'\n" +
                "    /* implementation \"com.android.billingclient:billing:5.0.0\" */\n" +
                "    implementation fileTree(dir: 'libs', include: ['*.jar'])\n" +
                "}\n");

            IPostGenerateGradleAndroidProject callback = CreateResolverCallback();
            callback.OnPostGenerateGradleAndroidProject(m_TempDir);

            string after = File.ReadAllText(gradlePath);
            int buildscriptEnd = after.IndexOf("\n}\n\ndependencies", StringComparison.Ordinal);
            int injectedPos = after.IndexOf($"implementation '{ExpectedBillingArtifact}'", StringComparison.Ordinal);
            Assert.Greater(injectedPos, buildscriptEnd, "Dependency must be injected into top-level dependencies block, not buildscript.");
            StringAssert.Contains(BillingCoordinatePrefix + ":", after.Substring(buildscriptEnd));
        }

        [Test]
        public void OnPostGenerateGradleAndroidProject_AppendsDependenciesBlockWhenMissing()
        {
            string gradlePath = Path.Combine(m_TempDir, "build.gradle");
            File.WriteAllText(gradlePath, "plugins {\n    id 'com.android.application'\n}\n");

            IPostGenerateGradleAndroidProject callback = CreateResolverCallback();
            callback.OnPostGenerateGradleAndroidProject(m_TempDir);
            string afterFirst = File.ReadAllText(gradlePath);

            StringAssert.Contains("dependencies {", afterFirst);
            StringAssert.Contains($"implementation '{ExpectedBillingArtifact}'", afterFirst);
            Assert.AreEqual(1, CountBillingArtifactOccurrences(afterFirst));

            callback.OnPostGenerateGradleAndroidProject(m_TempDir);
            Assert.AreEqual(afterFirst, File.ReadAllText(gradlePath));
        }

        [Test]
        public void OnPostGenerateGradleAndroidProject_HandlesMissingFilesGracefully()
        {
            IPostGenerateGradleAndroidProject callback = CreateResolverCallback();
            Assert.DoesNotThrow(() => callback.OnPostGenerateGradleAndroidProject(null));
            Assert.DoesNotThrow(() => callback.OnPostGenerateGradleAndroidProject(string.Empty));
            Assert.DoesNotThrow(() => callback.OnPostGenerateGradleAndroidProject(m_TempDir));
        }
    }
}
