// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Localization;
using UnityEngine.Localization.Settings;

namespace UnityEngine.Localization.RegressionTests
{
    public class LocalizationBuildRegressionTests
    {
        private const string ConfigKey = "com.unity.localization.settings";
        // Reading the public singleton can discover and cache settings before a cold-start test.
        private static readonly FieldInfo s_Instance = typeof(LocalizationSettings)
            .GetField("s_Instance", BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly FieldInfo s_Override = typeof(LocalizationEditorSettings)
            .GetField("s_ActiveSettings", BindingFlags.NonPublic | BindingFlags.Static);
        private Object[] m_Preloaded;
        private Object m_Config;
        private LocalizationSettings m_PreviousInstance;
        private LocalizationSettings m_PreviousOverride;
        private string m_AssetPath;
        private LocalizationSettings m_Asset;

        [SetUp]
        public void SetUp()
        {
            m_PreviousInstance = (LocalizationSettings)s_Instance.GetValue(null);
            m_PreviousOverride = (LocalizationSettings)s_Override.GetValue(null);
            if (!EditorBuildSettings.TryGetConfigObject(ConfigKey, out m_Config) &&
                Array.IndexOf(EditorBuildSettings.GetConfigObjectNames(), ConfigKey) >= 0)
                Assert.Ignore("Cannot restore an unresolved project config reference.");

            m_Preloaded = PlayerSettings.GetPreloadedAssets();
            LocalizationEditorSettings.ActiveLocalizationSettings = null;
        }

        [TearDown]
        public void TearDown()
        {
            if (m_Preloaded == null)
                return;
            PlayerSettings.SetPreloadedAssets(m_Preloaded);
            m_Preloaded = null;
            LocalizationEditorSettings.ActiveLocalizationSettings = null;
            if (m_Config != null)
                EditorBuildSettings.AddConfigObject(ConfigKey, m_Config, true);
            else
                EditorBuildSettings.RemoveConfigObject(ConfigKey);
            s_Override.SetValue(null, m_PreviousOverride);
            LocalizationSettings.Instance = m_PreviousInstance;
            if (m_AssetPath != null)
                AssetDatabase.DeleteAsset(m_AssetPath);
            if (m_Asset != null)
                Object.DestroyImmediate(m_Asset, true);
            m_AssetPath = null;
            m_Asset = null;
        }

        private LocalizationSettings CreateSettingsAsset()
        {
            m_Asset = ScriptableObject.CreateInstance<LocalizationSettings>();
            m_Asset.GetStringDatabase().DefaultTable = "Interface";
            m_AssetPath = AssetDatabase.GenerateUniqueAssetPath("Assets/BuildLocalizationSettings.asset");
            AssetDatabase.CreateAsset(m_Asset, m_AssetPath);
            return m_Asset;
        }

        private LocalizationSettings ConfigureFreshDomain()
        {
            var settings = CreateSettingsAsset();
            EditorBuildSettings.AddConfigObject(ConfigKey, settings, true);
            LocalizationSettings.Instance = null;
            return settings;
        }

        private static void PreprocessBuild()
        {
            var type = typeof(LocalizationEditorSettings).Assembly.GetType(
                "UnityEditor.Localization.LocalizationBuildPlayer", true);
            var callback = (IPreprocessBuildWithReport)Activator.CreateInstance(type, true);
            callback.OnPreprocessBuild(null);
        }

        [Test]
        public void PreprocessBuild_DiscoversConfiguredAssetOnceAndPreservesOtherPreloads()
        {
            var settings = ConfigureFreshDomain();
            PlayerSettings.SetPreloadedAssets(new Object[] { null });
            PreprocessBuild();
            var expected = new Object[] { null, settings };
            CollectionAssert.AreEqual(expected, PlayerSettings.GetPreloadedAssets());

            PreprocessBuild();
            CollectionAssert.AreEqual(expected, PlayerSettings.GetPreloadedAssets());
        }

        [Test]
        public void ActiveSettings_UsesConfiguredAssetWithItsDefaultTable()
        {
            var settings = ConfigureFreshDomain();
            var active = LocalizationEditorSettings.ActiveLocalizationSettings;
            Assert.AreSame(settings, active);
            Assert.AreEqual("Interface", active.GetStringDatabase().DefaultTable.TableCollectionName);
        }

        [Test]
        public void ActiveSettings_PersistsAssetAndRemovesConfigWhenCleared()
        {
            var settings = CreateSettingsAsset();
            LocalizationEditorSettings.ActiveLocalizationSettings = settings;
            Assert.IsTrue(EditorBuildSettings.TryGetConfigObject(ConfigKey, out LocalizationSettings config));
            Assert.AreSame(settings, config);
            Assert.AreSame(settings, LocalizationSettings.GetInstanceDontCreateDefault());

            LocalizationEditorSettings.ActiveLocalizationSettings = null;
            Assert.IsFalse(EditorBuildSettings.TryGetConfigObject(ConfigKey, out config));
            // Clearing the project selection does not unload the asset. A runtime lookup
            // can still find loaded settings, but must not reselect them for the build.
            Assert.IsNotNull(LocalizationSettings.GetInstanceDontCreateDefault());
            Assert.IsNull(LocalizationEditorSettings.ActiveLocalizationSettings);
            PreprocessBuild();
            CollectionAssert.AreEqual(m_Preloaded, PlayerSettings.GetPreloadedAssets());
        }

        [Test]
        public void NonCreatingLookup_RecoversConfiguredAssetAfterOverrideIsDestroyed()
        {
            var settings = ConfigureFreshDomain();
            var temporary = ScriptableObject.CreateInstance<LocalizationSettings>();
            try
            {
                LocalizationSettings.Instance = temporary;
                Assert.AreSame(temporary, LocalizationSettings.GetInstanceDontCreateDefault());
                Assert.AreSame(settings, LocalizationEditorSettings.ActiveLocalizationSettings);
            }
            finally
            {
                Object.DestroyImmediate(temporary);
            }
            Assert.AreSame(settings, LocalizationSettings.GetInstanceDontCreateDefault());
            Assert.AreSame(settings, LocalizationSettings.Instance);
        }

        [Test]
        public void NonCreatingLookup_WithoutConfig_DoesNotCreateSettings()
        {
            var loaded = Resources.FindObjectsOfTypeAll<LocalizationSettings>();
            var found = LocalizationSettings.GetInstanceDontCreateDefault();
            if (loaded.Length == 0)
            {
                Assert.IsNull(found);
                Assert.IsFalse(LocalizationSettings.HasSettings);
            }
            else
            {
                CollectionAssert.Contains(loaded, found);
                Assert.IsTrue(LocalizationSettings.HasSettings);
            }
            CollectionAssert.AreEquivalent(loaded, Resources.FindObjectsOfTypeAll<LocalizationSettings>());
        }
    }
}
