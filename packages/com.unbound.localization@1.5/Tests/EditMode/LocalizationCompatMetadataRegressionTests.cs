// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.IO;
using NUnit.Framework;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace UnityEngine.Localization.RegressionTests
{
    public class LocalizationCompatMetadataRegressionTests
    {
        private static string ResolveLocalizationPackageRoot()
        {
#if UNITY_EDITOR
            var info = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(Locale).Assembly);
            if (info != null && !string.IsNullOrEmpty(info.resolvedPath) && Directory.Exists(info.resolvedPath))
                return info.resolvedPath;
#endif
            string[] fallbacks =
            {
                Path.GetFullPath("Packages/com.unity.localization"),
                Path.GetFullPath("Packages/com.unbound.localization"),
            };
            for (int i = 0; i < fallbacks.Length; i++)
            {
                if (Directory.Exists(fallbacks[i]))
                    return fallbacks[i];
            }
            return null;
        }

        [Test]
        public void UnboundCompat_SupportedVersions_Accepts1_0Through1_5()
        {
            string pkgRoot = ResolveLocalizationPackageRoot();
            Assert.IsNotNull(pkgRoot, "Could not resolve localization package root via PackageInfo or Packages/.");

            string pkgJsonPath = Path.Combine(pkgRoot, "package.json");
            Assert.IsTrue(File.Exists(pkgJsonPath), $"package.json not found under resolved package root: {pkgRoot}");
            string pkgJson = File.ReadAllText(pkgJsonPath);
            if (pkgJson.Contains("\"name\": \"com.unity.localization\""))
                Assert.Ignore("Running against non-Unbound com.unity.localization provider.");

            string compatPath = Path.Combine(pkgRoot, "unbound-compat.json");
            Assert.IsTrue(File.Exists(compatPath), $"unbound-compat.json missing under clean-room package root: {pkgRoot}");

            string json = File.ReadAllText(compatPath);
            StringAssert.Contains("\"replaces\": \"com.unity.localization\"", json);
            StringAssert.Contains("\"supportedVersions\": \">=1.0.0 <2.0.0\"", json);
        }

        [Test]
        public void Localization1x_CoreApiSurface_WorksWithoutThrow()
        {
            var en = Locale.CreateLocale("en");
            var fr = Locale.CreateLocale("fr");
            Assert.IsNotNull(en);
            Assert.IsNotNull(fr);
            Assert.AreEqual("en", en.Identifier.Code);
            Assert.AreEqual("fr", fr.Identifier.Code);

            var ls = new LocalizedString("UI", "LOADING");
            Assert.IsFalse(ls.IsEmpty);
            Assert.AreEqual("UI", ls.TableReference.TableCollectionName);
            Assert.AreEqual("LOADING", ls.TableEntryReference.Key);

            UnityEngine.Object.DestroyImmediate(en);
            UnityEngine.Object.DestroyImmediate(fr);
        }
    }
}
