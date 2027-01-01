// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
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
        private Object[] m_Preloaded;
        private Object m_Config;
        private LocalizationSettings m_PreviousInstance;
        private string m_AssetPath;
        private LocalizationSettings m_Asset;

        [SetUp]
        public void SetUp()
        {
            m_Preloaded = PlayerSettings.GetPreloadedAssets();
            EditorBuildSettings.TryGetConfigObject(ConfigKey, out m_Config);
            m_PreviousInstance = LocalizationSettings.GetInstanceDontCreateDefault();
            LocalizationEditorSettings.ActiveLocalizationSettings = null;
        }

        [TearDown]
        public void TearDown()
        {
            PlayerSettings.SetPreloadedAssets(m_Preloaded);
            LocalizationEditorSettings.ActiveLocalizationSettings = null;
            if (m_Config != null)
                EditorBuildSettings.AddConfigObject(ConfigKey, m_Config, true);
            else
                EditorBuildSettings.RemoveConfigObject(ConfigKey);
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

        [Test]
        public void PreprocessBuild_DiscoversConfiguredAssetOnceAndPreservesOtherPreloads()
        {
            var settings = ConfigureFreshDomain();
            PlayerSettings.SetPreloadedAssets(new Object[] { null });
            var type = typeof(LocalizationEditorSettings).Assembly.GetType(
                "UnityEditor.Localization.LocalizationBuildPlayer", true);
            var callback = (IPreprocessBuildWithReport)Activator.CreateInstance(type, true);
            callback.OnPreprocessBuild(null);
            var expected = new Object[] { null, settings };
            CollectionAssert.AreEqual(expected, PlayerSettings.GetPreloadedAssets());

            callback.OnPreprocessBuild(null);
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
            Assert.IsNull(LocalizationEditorSettings.ActiveLocalizationSettings);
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
            }
            finally
            {
                Object.DestroyImmediate(temporary);
            }
            Assert.AreSame(settings, LocalizationSettings.GetInstanceDontCreateDefault());
            Assert.AreSame(settings, LocalizationSettings.Instance);
        }

        [Test]
        public void NonCreatingLookup_WithoutConfigOrLoadedSettings_LeavesSingletonEmpty()
        {
            Assert.IsEmpty(Resources.FindObjectsOfTypeAll<LocalizationSettings>());
            Assert.IsNull(LocalizationSettings.GetInstanceDontCreateDefault());
            Assert.IsFalse(LocalizationSettings.HasSettings);
            Assert.IsEmpty(Resources.FindObjectsOfTypeAll<LocalizationSettings>());
        }
    }
}
