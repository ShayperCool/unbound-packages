using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace UnityEngine.AddressableAssets.RegressionTests
{
    public sealed class SampleLocalizedTable : ScriptableObject
    {
        public string TableName;
        public string Greeting;
    }

    public class EditorFastModeCatalogRegressionTests
    {
        private AddressableAssetSettings m_PrevSettings;
        private AddressableAssetSettings m_Settings;
        private readonly List<string> m_CreatedAssetPaths = new List<string>();
        private string m_TempFolder;

        [SetUp]
        public void SetUp()
        {
            m_PrevSettings = AddressableAssetSettingsDefaultObject.Settings;
            Addressables.ResetRuntimeInstance();
            m_TempFolder = "Assets/AddrFastModeReg_" + Guid.NewGuid().ToString("N").Substring(0, 8);
            AssetDatabase.CreateFolder("Assets", m_TempFolder.Substring("Assets/".Length));
        }

        [TearDown]
        public void TearDown()
        {
            Addressables.ResetRuntimeInstance();
            AddressableAssetSettingsDefaultObject.Settings = m_PrevSettings;

            if (m_Settings != null)
            {
                if (m_Settings.groups != null)
                {
                    for (int i = 0; i < m_Settings.groups.Count; i++)
                    {
                        var g = m_Settings.groups[i];
                        if (g != null)
                        {
                            if (g.Schemas != null)
                            {
                                for (int s = 0; s < g.Schemas.Count; s++)
                                {
                                    if (g.Schemas[s] != null)
                                        Object.DestroyImmediate(g.Schemas[s]);
                                }
                            }
                            Object.DestroyImmediate(g);
                        }
                    }
                }
                Object.DestroyImmediate(m_Settings);
                m_Settings = null;
            }

            for (int i = m_CreatedAssetPaths.Count - 1; i >= 0; i--)
            {
                AssetDatabase.DeleteAsset(m_CreatedAssetPaths[i]);
            }
            m_CreatedAssetPaths.Clear();

            if (!string.IsNullOrEmpty(m_TempFolder) && AssetDatabase.IsValidFolder(m_TempFolder))
            {
                AssetDatabase.DeleteAsset(m_TempFolder);
            }
        }

        [Test]
        public void EditorFastMode_InitializeAndLoad_ByAddressGuidAndLabels_ResolvesRealAssets()
        {
            string tableAssetPath = m_TempFolder + "/MainMenu_en.asset";
            var tableAsset = ScriptableObject.CreateInstance<SampleLocalizedTable>();
            tableAsset.TableName = "MainMenu";
            tableAsset.Greeting = "Welcome GUEST_123456!";
            AssetDatabase.CreateAsset(tableAsset, tableAssetPath);
            m_CreatedAssetPaths.Add(tableAssetPath);

            string secondAssetPath = m_TempFolder + "/HUD_en.asset";
            var secondAsset = ScriptableObject.CreateInstance<SampleLocalizedTable>();
            secondAsset.TableName = "HUD";
            secondAsset.Greeting = "The Dragon's Lair";
            AssetDatabase.CreateAsset(secondAsset, secondAssetPath);
            m_CreatedAssetPaths.Add(secondAssetPath);

            string excludedAssetPath = m_TempFolder + "/Excluded.asset";
            var excludedAsset = ScriptableObject.CreateInstance<SampleLocalizedTable>();
            excludedAsset.TableName = "Excluded";
            AssetDatabase.CreateAsset(excludedAsset, excludedAssetPath);
            m_CreatedAssetPaths.Add(excludedAssetPath);

            string tableGuid = AssetDatabase.AssetPathToGUID(tableAssetPath);
            string secondGuid = AssetDatabase.AssetPathToGUID(secondAssetPath);
            string excludedGuid = AssetDatabase.AssetPathToGUID(excludedAssetPath);
            Assert.IsFalse(string.IsNullOrEmpty(tableGuid), "Created asset must have a valid AssetDatabase GUID");
            Assert.IsFalse(string.IsNullOrEmpty(secondGuid));

            m_Settings = AddressableAssetSettings.Create("Assets/AddressableAssetsData", "TestSettings", false, false);
            var group = m_Settings.CreateGroup(
                "Localization-String-Tables-English (en)",
                true,
                false,
                false,
                null,
                typeof(BundledAssetGroupSchema));

            var e1 = m_Settings.CreateOrMoveEntry(tableGuid, group, false, false);
            e1.SetAddress("MainMenu_en", false);
            e1.SetLabel("Locale-en", true, true, false);
            e1.SetLabel("Preload", true, true, false);

            var e2 = m_Settings.CreateOrMoveEntry(secondGuid, group, false, false);
            e2.SetAddress("HUD_en", false);
            e2.SetLabel("Locale-en", true, true, false);

            var excludedGroup = m_Settings.CreateGroup(
                "ExcludedGroup",
                false,
                false,
                false,
                null,
                typeof(BundledAssetGroupSchema));
            excludedGroup.GetSchema<BundledAssetGroupSchema>().IncludeInBuild = false;
            var eEx = m_Settings.CreateOrMoveEntry(excludedGuid, excludedGroup, false, false);
            eEx.SetAddress("Excluded_en", false);
            eEx.SetLabel("Locale-en", true, true, false);

            // Round-trip the serialized group through OnBeforeSerialize/OnAfterDeserialize
            group.OnBeforeSerialize();
            group.OnAfterDeserialize();

            AddressableAssetSettingsDefaultObject.Settings = m_Settings;

            // 1. InitializeAsync must register a locator populated from AddressableAssetSettings
            var initHandle = Addressables.InitializeAsync();
            var primaryLocator = initHandle.WaitForCompletion();
            Assert.AreEqual(AsyncOperationStatus.Succeeded, initHandle.Status);
            Assert.IsNotNull(primaryLocator);
            Addressables.Release(initHandle);

            // 2. LoadResourceLocationsAsync by address, GUID, label, and label intersection
            var byAddrLocH = Addressables.LoadResourceLocationsAsync("MainMenu_en", typeof(SampleLocalizedTable));
            var byAddrLocs = byAddrLocH.WaitForCompletion();
            Assert.AreEqual(AsyncOperationStatus.Succeeded, byAddrLocH.Status);
            Assert.AreEqual(1, byAddrLocs.Count);
            Assert.AreEqual(tableAssetPath, byAddrLocs[0].InternalId);
            Addressables.Release(byAddrLocH);

            var byGuidLocH = Addressables.LoadResourceLocationsAsync(tableGuid, typeof(SampleLocalizedTable));
            var byGuidLocs = byGuidLocH.WaitForCompletion();
            Assert.AreEqual(AsyncOperationStatus.Succeeded, byGuidLocH.Status);
            Assert.AreEqual(1, byGuidLocs.Count);
            Assert.AreEqual(tableAssetPath, byGuidLocs[0].InternalId);
            Addressables.Release(byGuidLocH);

            var byLabelLocH = Addressables.LoadResourceLocationsAsync("Locale-en", typeof(SampleLocalizedTable));
            var byLabelLocs = byLabelLocH.WaitForCompletion();
            Assert.AreEqual(AsyncOperationStatus.Succeeded, byLabelLocH.Status);
            Assert.AreEqual(2, byLabelLocs.Count, "Excluded group (IncludeInBuild=false) must not appear");
            Addressables.Release(byLabelLocH);

            var intersectLocH = Addressables.LoadResourceLocationsAsync(
                (IEnumerable)new object[] { "Locale-en", "Preload" },
                Addressables.MergeMode.Intersection,
                typeof(SampleLocalizedTable));
            var intersectLocs = intersectLocH.WaitForCompletion();
            Assert.AreEqual(AsyncOperationStatus.Succeeded, intersectLocH.Status);
            Assert.AreEqual(1, intersectLocs.Count);
            Assert.AreEqual(tableAssetPath, intersectLocs[0].InternalId);
            Addressables.Release(intersectLocH);

            // 3. LoadAssetAsync by address and GUID must return the actual asset
            var byAddrAssetH = Addressables.LoadAssetAsync<SampleLocalizedTable>("MainMenu_en");
            var loadedByAddr = byAddrAssetH.WaitForCompletion();
            Assert.AreEqual(AsyncOperationStatus.Succeeded, byAddrAssetH.Status);
            Assert.IsNotNull(loadedByAddr);
            Assert.AreEqual("Welcome GUEST_123456!", loadedByAddr.Greeting);
            Addressables.Release(byAddrAssetH);

            var byGuidAssetH = Addressables.LoadAssetAsync<SampleLocalizedTable>(tableGuid);
            var loadedByGuid = byGuidAssetH.WaitForCompletion();
            Assert.AreEqual(AsyncOperationStatus.Succeeded, byGuidAssetH.Status);
            Assert.IsNotNull(loadedByGuid);
            Assert.AreEqual("MainMenu", loadedByGuid.TableName);
            Addressables.Release(byGuidAssetH);

            // 4. LoadAssetsAsync by label must invoke callback and return all matching assets
            var callbackNames = new List<string>();
            var byLabelAssetsH = Addressables.LoadAssetsAsync<SampleLocalizedTable>("Locale-en", t => callbackNames.Add(t.TableName));
            var loadedList = byLabelAssetsH.WaitForCompletion();
            Assert.AreEqual(AsyncOperationStatus.Succeeded, byLabelAssetsH.Status);
            Assert.AreEqual(2, loadedList.Count);
            CollectionAssert.AreEquivalent(new[] { "MainMenu", "HUD" }, callbackNames);
            Addressables.Release(byLabelAssetsH);
        }
    }
}
