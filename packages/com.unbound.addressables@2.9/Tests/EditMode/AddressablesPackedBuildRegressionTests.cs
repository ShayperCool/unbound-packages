using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Build;
using UnityEditor.AddressableAssets.Build.BuildPipelineTasks;
using UnityEditor.AddressableAssets.Build.DataBuilders;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEditor.Build.Content;
using UnityEditor.Build.Pipeline;
using UnityEditor.Build.Pipeline.Interfaces;
using UnityEditor.Build.Pipeline.WriteTypes;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.AddressableAssets.Initialization;
using UnityEngine.AddressableAssets.ResourceLocators;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;

namespace UnityEngine.AddressableAssets.RegressionTests
{
    public class AddressablesPackedBuildRegressionTests
    {
        private AddressableAssetSettings m_PrevSettings;
        private string m_PrevLibraryPath;
        private AddressableAssetSettings m_Settings;
        private BuildScriptPackedMode m_PackedBuilder;
        private BuildScriptPackedPlayMode m_PackedPlayModeBuilder;
        private readonly List<string> m_CreatedAssetPaths = new List<string>();
        private readonly List<string> m_TempDiskDirs = new List<string>();
        private string m_TempFolder;

        [SetUp]
        public void SetUp()
        {
            m_PrevSettings = AddressableAssetSettingsDefaultObject.Settings;
            m_PrevLibraryPath = Addressables.LibraryPath;
            string isolatedLib = "Library/AddrPackedRegLib_" + Guid.NewGuid().ToString("N").Substring(0, 8) + "/";
            Addressables.LibraryPath = isolatedLib;
            m_TempDiskDirs.Add(isolatedLib);

            Addressables.ResetRuntimeInstance();
            m_TempFolder = "Assets/AddrPackedReg_" + Guid.NewGuid().ToString("N").Substring(0, 8);
            AssetDatabase.CreateFolder("Assets", m_TempFolder.Substring("Assets/".Length));
        }

        [TearDown]
        public void TearDown()
        {
            Addressables.ResetRuntimeInstance();
            Addressables.LibraryPath = m_PrevLibraryPath;
            AddressableAssetSettingsDefaultObject.Settings = m_PrevSettings;

            if (m_PackedBuilder != null)
            {
                Object.DestroyImmediate(m_PackedBuilder);
                m_PackedBuilder = null;
            }
            if (m_PackedPlayModeBuilder != null)
            {
                Object.DestroyImmediate(m_PackedPlayModeBuilder);
                m_PackedPlayModeBuilder = null;
            }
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
                AssetDatabase.DeleteAsset(m_CreatedAssetPaths[i]);
            m_CreatedAssetPaths.Clear();

            if (!string.IsNullOrEmpty(m_TempFolder) && AssetDatabase.IsValidFolder(m_TempFolder))
                AssetDatabase.DeleteAsset(m_TempFolder);

            for (int i = 0; i < m_TempDiskDirs.Count; i++)
            {
                try
                {
                    if (Directory.Exists(m_TempDiskDirs[i]))
                        Directory.Delete(m_TempDiskDirs[i], true);
                }
                catch { }
            }
            m_TempDiskDirs.Clear();
        }

        [Test]
        public void CanonicalScriptGuids_DeserializeAddressablesAssetsWithoutMissingScripts()
        {
            void AssertYamlLoads<T>(string fileName, string scriptGuid) where T : ScriptableObject
            {
                string path = m_TempFolder + "/" + fileName;
                string yaml = "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!114 &11400000\nMonoBehaviour:\n"
                    + "  m_ObjectHideFlags: 0\n"
                    + "  m_CorrespondingSourceObject: {fileID: 0}\n"
                    + "  m_PrefabInstance: {fileID: 0}\n"
                    + "  m_PrefabAsset: {fileID: 0}\n"
                    + "  m_GameObject: {fileID: 0}\n"
                    + "  m_Enabled: 1\n"
                    + "  m_EditorHideFlags: 0\n"
                    + $"  m_Script: {{fileID: 11500000, guid: {scriptGuid}, type: 3}}\n"
                    + $"  m_Name: {Path.GetFileNameWithoutExtension(fileName)}\n"
                    + "  m_EditorClassIdentifier: \n";
                string assetGuid = Guid.NewGuid().ToString("N");
                string meta = $"fileFormatVersion: 2\nguid: {assetGuid}\nNativeFormatImporter:\n  externalObjects: {{}}\n  mainObjectFileID: 11400000\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n";
                File.WriteAllText(path, yaml);
                File.WriteAllText(path + ".meta", meta);
                m_CreatedAssetPaths.Add(path);
                AssetDatabase.Refresh();
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

                var loaded = AssetDatabase.LoadAssetAtPath<T>(path);
                Assert.IsNotNull(loaded, $"Expected canonical Unity script GUID '{scriptGuid}' to deserialize as {typeof(T).Name}");
            }

            AssertYamlLoads<AddressableAssetSettingsDefaultObject>("DefaultObj.asset", "3a189bb168d8d90478a09ea08c2f3d72");
            AssertYamlLoads<AddressableAssetSettings>("Settings.asset", "468a46d0ae32c3544b7d98094e6448a9");
            AssertYamlLoads<BuildScriptPackedMode>("PackedBuilder.asset", "3e2e0ffa088c91d41a086d0b8cb16bdc");
            AssertYamlLoads<AddressableAssetGroup>("Group.asset", "bbb281ee3bf0b054c82ac2347e9e782c");
            AssertYamlLoads<BundledAssetGroupSchema>("Schema.asset", "e5d17a21594effb4e9591490b009e7aa");
        }

        [Test]
        public void ProfileSettings_EvaluateString_ExpandsNestedBracketsAndPreservesRuntimeBraces()
        {
            var ps = new AddressableAssetProfileSettings();
            string profId = ps.Reset();
            ps.CreateValue("BuildTarget", "[UnityEditor.EditorUserBuildSettings.activeBuildTarget]");
            ps.CreateValue("Local.BuildPath", "[UnityEngine.AddressableAssets.Addressables.BuildPath]/[BuildTarget]");
            ps.CreateValue("Local.LoadPath", "{UnityEngine.AddressableAssets.Addressables.RuntimePath}/[BuildTarget]");

            string expectedTarget = EditorUserBuildSettings.activeBuildTarget.ToString();
            string buildPath = ps.EvaluateString(profId, ps.GetValueByName(profId, "Local.BuildPath"));
            string loadPath = ps.EvaluateString(profId, ps.GetValueByName(profId, "Local.LoadPath"));

            Assert.AreEqual($"{Addressables.BuildPath}/{expectedTarget}", buildPath);
            Assert.IsFalse(buildPath.Contains("["), $"Nested brackets were not expanded: {buildPath}");
            Assert.AreEqual($"{{UnityEngine.AddressableAssets.Addressables.RuntimePath}}/{expectedTarget}", loadPath);
            Assert.IsTrue(loadPath.StartsWith("{UnityEngine.AddressableAssets.Addressables.RuntimePath}/", StringComparison.Ordinal),
                $"Runtime {{...}} token must remain intact at build time, got: {loadPath}");
        }

        [Test]
        public void SbpBuildAssetBundles_ValidFileName_EmitsRealLoadableBundle()
        {
            string assetPath = m_TempFolder + "/SbpSample.mat";
            var mat = new Material(Shader.Find("Standard") ?? Shader.Find("Unlit/Color"));
            mat.name = "SbpSample";
            mat.color = new Color(0.25f, 0.5f, 0.75f, 1f);
            AssetDatabase.CreateAsset(mat, assetPath);
            m_CreatedAssetPaths.Add(assetPath);

            string outDir = Path.Combine("Library", "SbpRegOut_" + Guid.NewGuid().ToString("N").Substring(0, 8));
            m_TempDiskDirs.Add(outDir);
            Directory.CreateDirectory(outDir);

            var builds = new List<AssetBundleBuild>
            {
                new AssetBundleBuild
                {
                    assetBundleName = "sbp_reg.bundle",
                    assetNames = new[] { assetPath },
                    addressableNames = new[] { assetPath }
                }
            };

            var content = new BundleBuildContent(builds);
            var buildParams = new BundleBuildParameters(
                EditorUserBuildSettings.activeBuildTarget,
                EditorUserBuildSettings.selectedBuildTargetGroup,
                outDir)
            {
                UseCache = false
            };

            ReturnCode rc = ContentPipeline.BuildAssetBundles(buildParams, content, out IBundleBuildResults results);
            Assert.GreaterOrEqual((int)rc, (int)ReturnCode.Success, $"SBP BuildAssetBundles failed: {rc}");
            Assert.IsNotNull(results);
            Assert.IsTrue(results.BundleInfos.TryGetValue("sbp_reg.bundle", out var info), "Expected sbp_reg.bundle in BundleInfos");
            Assert.IsTrue(File.Exists(info.FileName), $"Bundle file missing: {info.FileName}");
            Assert.Greater(new FileInfo(info.FileName).Length, 0L);

            // Also directly test AssetBundleWriteOperation.Write when given an archive:/ path in Command.fileName
            string directOutDir = Path.Combine(outDir, "direct_op");
            Directory.CreateDirectory(directOutDir);
            var directOp = new AssetBundleWriteOperation
            {
                Command = new WriteCommand
                {
                    fileName = "archive:/CAB-directtest/CAB-directtest",
                    internalName = "archive:/CAB-directtest/CAB-directtest",
                    serializeObjects = new List<SerializationInfo>()
                },
                UsageSet = new BuildUsageTagSet(),
                ReferenceMap = new BuildReferenceMap(),
                Info = new AssetBundleInfo { bundleName = "direct.bundle", bundleAssets = new List<AssetLoadInfo>() }
            };
            var directRes = directOp.Write(directOutDir, buildParams.GetContentBuildSettings(), default);
            Assert.IsNotNull(directRes.resourceFiles);
            Assert.Greater(directRes.resourceFiles.Count, 0);
            Assert.IsTrue(File.Exists(directRes.resourceFiles[0].fileName));

            // Load built bundle back and verify contents
            var ab = AssetBundle.LoadFromFile(info.FileName);
            Assert.IsNotNull(ab, "Failed to load built AssetBundle");
            try
            {
                var loaded = ab.LoadAsset<Material>(assetPath);
                Assert.IsNotNull(loaded, "Failed to load Material from built bundle");
                Assert.AreEqual("SbpSample", loaded.name);
                Assert.AreEqual(0.25f, loaded.color.r, 0.01f);
                Assert.AreEqual(0.5f, loaded.color.g, 0.01f);
                Assert.AreEqual(0.75f, loaded.color.b, 0.01f);
            }
            finally
            {
                ab.Unload(true);
            }
        }

        [Test]
        public void BuildPlayerContent_EmitsRealBundlesCatalogAndSettings_LoadsAssetsAtRuntime()
        {
            // Shared texture asset in Group A
            string sharedPath = m_TempFolder + "/SharedTex_en.asset";
            var sharedTex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            sharedTex.name = "SharedTex_en";
            sharedTex.SetPixel(0, 0, Color.green);
            sharedTex.Apply();
            AssetDatabase.CreateAsset(sharedTex, sharedPath);
            m_CreatedAssetPaths.Add(sharedPath);

            // Dependent material asset in Group B referencing SharedTex_en across bundles
            string depPath = m_TempFolder + "/HolderMat_en.mat";
            var holderMat = new Material(Shader.Find("Standard") ?? Shader.Find("Unlit/Color"));
            holderMat.name = "HolderMat_en";
            holderMat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(sharedPath);
            holderMat.color = new Color(0.8f, 0.2f, 0.4f, 1f);
            AssetDatabase.CreateAsset(holderMat, depPath);
            m_CreatedAssetPaths.Add(depPath);

            string sharedGuid = AssetDatabase.AssetPathToGUID(sharedPath);
            string depGuid = AssetDatabase.AssetPathToGUID(depPath);

            m_Settings = AddressableAssetSettings.Create("Assets/AddressableAssetsData", "PackedRegSettings", false, false);
            string profId = m_Settings.profileSettings.Reset();
            m_Settings.activeProfileId = profId;
            m_Settings.profileSettings.CreateValue("BuildTarget", "[UnityEditor.EditorUserBuildSettings.activeBuildTarget]");
            string buildPathVarId = m_Settings.profileSettings.CreateValue("Local.BuildPath", "[UnityEngine.AddressableAssets.Addressables.BuildPath]/[BuildTarget]");
            string loadPathVarId = m_Settings.profileSettings.CreateValue("Local.LoadPath", "{UnityEngine.AddressableAssets.Addressables.RuntimePath}/[BuildTarget]");

            m_PackedBuilder = ScriptableObject.CreateInstance<BuildScriptPackedMode>();
            m_PackedPlayModeBuilder = ScriptableObject.CreateInstance<BuildScriptPackedPlayMode>();
            m_Settings.AddDataBuilder(m_PackedBuilder, false);
            m_Settings.AddDataBuilder(m_PackedPlayModeBuilder, false);
            m_Settings.ActivePlayerDataBuilderIndex = 0;
            m_Settings.ActivePlayModeDataBuilderIndex = 1;

            var groupA = m_Settings.CreateGroup("Localization-Shared", true, false, false, null, typeof(BundledAssetGroupSchema));
            var schemaA = groupA.GetSchema<BundledAssetGroupSchema>();
            schemaA.BuildPath.SetVariableById(m_Settings, buildPathVarId);
            schemaA.LoadPath.SetVariableById(m_Settings, loadPathVarId);
            var eA = m_Settings.CreateOrMoveEntry(sharedGuid, groupA, false, false);
            eA.SetAddress("SharedTex_en", false);
            eA.SetLabel("Locale-en", true, true, false);

            var groupB = m_Settings.CreateGroup("Localization-Holders", false, false, false, null, typeof(BundledAssetGroupSchema));
            var schemaB = groupB.GetSchema<BundledAssetGroupSchema>();
            schemaB.BuildPath.SetVariableById(m_Settings, buildPathVarId);
            schemaB.LoadPath.SetVariableById(m_Settings, loadPathVarId);
            var eB = m_Settings.CreateOrMoveEntry(depGuid, groupB, false, false);
            eB.SetAddress("HolderMat_en", false);
            eB.SetLabel("Locale-en", true, true, false);

            AddressableAssetSettingsDefaultObject.Settings = m_Settings;

            AddressableAssetSettings.BuildPlayerContent(out AddressablesPlayerBuildResult buildResult);
            Assert.IsNotNull(buildResult, "BuildPlayerContent returned null");
            Assert.IsTrue(string.IsNullOrEmpty(buildResult.Error), $"BuildPlayerContent error: {buildResult.Error}");
            Assert.GreaterOrEqual(buildResult.AssetBundleBuildResults.Count, 2, "Expected >= 2 built AssetBundles");
            Assert.IsTrue(File.Exists(buildResult.OutputPath), $"settings.json missing: {buildResult.OutputPath}");

            string catalogPath = Path.Combine(Addressables.BuildPath, "catalog.bin");
            Assert.IsTrue(File.Exists(catalogPath), $"catalog.bin missing: {catalogPath}");
            Assert.Greater(new FileInfo(catalogPath).Length, 0L);

            // Verify catalog.bin providers: SceneProvider belongs in SceneProviderData, NEVER in ResourceProviderData (IResourceProvider only)
            var deserializedCatalog = ContentCatalogData.DeserializeFromByteArray(File.ReadAllBytes(catalogPath));
            Assert.IsNotNull(deserializedCatalog, "Failed to deserialize built catalog.bin");
            Assert.AreEqual(typeof(SceneProvider), deserializedCatalog.SceneProviderData.ObjectType.Value,
                "Expected SceneProvider in SceneProviderData");
            Assert.IsNotNull(deserializedCatalog.ResourceProviderData);
            Assert.Greater(deserializedCatalog.ResourceProviderData.Count, 0, "Expected at least one ResourceProviderData entry");
            for (int i = 0; i < deserializedCatalog.ResourceProviderData.Count; i++)
            {
                var pt = deserializedCatalog.ResourceProviderData[i].ObjectType.Value;
                Assert.IsNotNull(pt, $"ResourceProviderData[{i}] has null ObjectType");
                Assert.IsTrue(typeof(IResourceProvider).IsAssignableFrom(pt),
                    $"ResourceProviderData[{i}] type '{pt.FullName}' does not implement IResourceProvider");
                Assert.AreNotEqual(typeof(SceneProvider), pt,
                    "SceneProvider must not be registered in ResourceProviderData");
            }

            for (int i = 0; i < buildResult.AssetBundleBuildResults.Count; i++)
            {
                var b = buildResult.AssetBundleBuildResults[i];
                Assert.IsTrue(File.Exists(b.FilePath), $"Built bundle missing: {b.FilePath}");
                Assert.Greater(new FileInfo(b.FilePath).Length, 0L);
            }

            // Plant a stale StreamingAssets/aa/settings.json (backed up and restored in finally)
            // to prove Editor Packed Play Mode prefers Addressables.BuildPath/settings.json over stale RuntimePath.
            string runtimeDir = Addressables.RuntimePath;
            string staleSettingsPath = Path.Combine(runtimeDir, "settings.json");
            bool runtimeDirExisted = Directory.Exists(runtimeDir);
            bool staleSettingsExisted = File.Exists(staleSettingsPath);
            byte[] prevStaleBytes = staleSettingsExisted ? File.ReadAllBytes(staleSettingsPath) : null;

            var loggedErrors = new List<string>();
            Application.LogCallback logHandler = (condition, stackTrace, type) =>
            {
                if (type == LogType.Error || type == LogType.Exception)
                    loggedErrors.Add($"{type}: {condition}");
            };

            try
            {
                Directory.CreateDirectory(runtimeDir);
                File.WriteAllText(staleSettingsPath,
                    "{\"m_buildTarget\":\"StandaloneLinux64\",\"m_SettingsHash\":\"stale_test\",\"m_CatalogLocations\":[{\"m_Keys\":[\"AddressablesMainContentCatalog\"],\"m_InternalId\":\"/nonexistent/stale/catalog.bin\",\"m_Provider\":\"UnityEngine.AddressableAssets.ResourceProviders.ContentCatalogProvider\",\"m_Dependencies\":[],\"m_ResourceType\":{\"m_AssemblyName\":\"Unity.Addressables\",\"m_ClassName\":\"UnityEngine.AddressableAssets.ResourceLocators.ContentCatalogData\"},\"SerializedData\":[]}]}");

                // Verify control behavior of TryGetEditorPackedPlayModeSettingsPath
                string packedPath = Addressables.TryGetEditorPackedPlayModeSettingsPath();
                Assert.AreEqual(Path.Combine(Addressables.BuildPath, "settings.json"), packedPath,
                    "Packed Play Mode must resolve settings path from Addressables.BuildPath");

                // Runtime load test using the built settings.json + catalog.bin + .bundle files (Packed Play Mode)
                Addressables.ResetRuntimeInstance();
                Application.logMessageReceived += logHandler;
                AsyncOperationHandle<IResourceLocator> initHandle = default;
                try
                {
                    initHandle = Addressables.InitializeAsync();
                    var locator = initHandle.WaitForCompletion();
                    Assert.AreEqual(AsyncOperationStatus.Succeeded, initHandle.Status, $"InitializeAsync failed: {initHandle.OperationException}");
                    Assert.IsNotNull(locator);
                }
                finally
                {
                    Application.logMessageReceived -= logHandler;
                }
                Assert.AreEqual(0, loggedErrors.Count,
                    "InitializeAsync logged unexpected errors/exceptions:\n" + string.Join("\n", loggedErrors));

                var loadShared = Addressables.LoadAssetAsync<Texture2D>("SharedTex_en");
                var loadedShared = loadShared.WaitForCompletion();
                Assert.AreEqual(AsyncOperationStatus.Succeeded, loadShared.Status, $"LoadAssetAsync shared failed: {loadShared.OperationException}");
                Assert.IsNotNull(loadedShared);
                Assert.AreEqual(4, loadedShared.width);
                Assert.AreEqual(4, loadedShared.height);

                var loadHolder = Addressables.LoadAssetAsync<Material>("HolderMat_en");
                var loadedHolder = loadHolder.WaitForCompletion();
                Assert.AreEqual(AsyncOperationStatus.Succeeded, loadHolder.Status, $"LoadAssetAsync holder failed: {loadHolder.OperationException}");
                Assert.IsNotNull(loadedHolder);
                Assert.AreEqual(0.8f, loadedHolder.color.r, 0.01f);
                Assert.IsNotNull(loadedHolder.mainTexture, "Cross-bundle asset reference must resolve from dependent bundle");
                Assert.AreEqual(4, loadedHolder.mainTexture.width);

                var loadByLabel = Addressables.LoadAssetsAsync<Texture2D>("Locale-en", null);
                var byLabelList = loadByLabel.WaitForCompletion();
                Assert.AreEqual(AsyncOperationStatus.Succeeded, loadByLabel.Status);
                Assert.IsNotNull(byLabelList);
                Assert.AreEqual(1, byLabelList.Count);
                Assert.AreEqual(4, byLabelList[0].width);

                Addressables.Release(loadByLabel);
                Addressables.Release(loadHolder);
                Addressables.Release(loadShared);
                Addressables.Release(initHandle);

                // Control checks: Fast Mode and null Settings must NOT override RuntimePath with BuildPath
                var fastModeBuilder = ScriptableObject.CreateInstance<BuildScriptFastMode>();
                try
                {
                    m_Settings.AddDataBuilder(fastModeBuilder, false);
                    m_Settings.ActivePlayModeDataBuilderIndex = m_Settings.DataBuilders.Count - 1;
                    Assert.IsNull(Addressables.TryGetEditorPackedPlayModeSettingsPath(),
                        "BuildScriptFastMode must not return a Packed Play Mode settings path");
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(fastModeBuilder);
                }

                AddressableAssetSettingsDefaultObject.Settings = null;
                Assert.IsNull(Addressables.TryGetEditorPackedPlayModeSettingsPath(),
                    "Null AddressableAssetSettings must not return a Packed Play Mode settings path");
            }
            finally
            {
                if (staleSettingsExisted)
                    File.WriteAllBytes(staleSettingsPath, prevStaleBytes);
                else if (File.Exists(staleSettingsPath))
                    File.Delete(staleSettingsPath);
                if (!runtimeDirExisted && Directory.Exists(runtimeDir) && Directory.GetFileSystemEntries(runtimeDir).Length == 0)
                    Directory.Delete(runtimeDir, false);
            }
        }

        [Test]
        public void ExtractDataTask_RunsCleanlyThroughBuildTasksRunner_WithIBuildContextInjection()
        {
            var buildContext = new BuildContext();
            var depData = new BuildDependencyData();
            var writeData = new BundleWriteData();
            buildContext.SetContextObject<IDependencyData>(depData);
            buildContext.SetContextObject<IBundleWriteData>(writeData);

            var extractTask = new ExtractDataTask();
            var rc = BuildTasksRunner.Run(new IBuildTask[] { extractTask }, buildContext);

            Assert.AreEqual(ReturnCode.Success, rc);
            Assert.IsNotNull(extractTask.BuildContext);
            Assert.AreSame(buildContext, extractTask.BuildContext);
            Assert.AreSame(depData, extractTask.DependencyData);
            Assert.AreSame(writeData, extractTask.WriteData);
        }

        [Test]
        public void Sbp_CreateMonoScriptAndBuiltInBundles_CollectsSceneInfoReferences()
        {
            // Verify CreateMonoScriptBundle and CreateBuiltInBundle extract MonoScript and built-in
            // resource ObjectIdentifiers referenced by SceneInfo (not only AssetInfo).
            string buttonPath = AssetDatabase.GUIDToAssetPath("4e29b1a8efbd4b44bb3f3716e73f07ff");
            Assert.IsFalse(string.IsNullOrEmpty(buttonPath), "Expected UnityEngine.UI.Button canonical GUID to resolve.");
            var buttonMs = AssetDatabase.LoadMainAssetAtPath(buttonPath);
            Assert.IsNotNull(buttonMs, "Expected Button MonoScript asset.");
            Assert.IsTrue(ObjectIdentifier.TryGetObjectIdentifier(buttonMs, out var buttonOid));

            // Create a built-in extra ObjectIdentifier via reflection-free ContentBuildInterface on a Standard material
            var builtinMat = new Material(Shader.Find("Standard") ?? Shader.Find("Unlit/Color"));
            string matPath = m_TempFolder + "/SceneDepMat.mat";
            AssetDatabase.CreateAsset(builtinMat, matPath);
            m_CreatedAssetPaths.Add(matPath);
            var matRefs = ContentBuildInterface.GetPlayerDependenciesForObject(
                ContentBuildInterface.GetPlayerObjectIdentifiersInAsset(new GUID(AssetDatabase.AssetPathToGUID(matPath)), EditorUserBuildSettings.activeBuildTarget)[0],
                EditorUserBuildSettings.activeBuildTarget,
                null);
            ObjectIdentifier builtinShaderOid = default;
            bool foundBuiltin = false;
            for (int i = 0; i < matRefs.Length; i++)
            {
                if (string.Equals(matRefs[i].filePath, UnityEditor.Build.Utilities.CommonStrings.UnityBuiltInExtraPath, StringComparison.OrdinalIgnoreCase))
                {
                    builtinShaderOid = matRefs[i];
                    foundBuiltin = true;
                    break;
                }
            }
            Assert.IsTrue(foundBuiltin, "Expected built-in shader ObjectIdentifier dependency.");

            var sceneGuid = new GUID(Guid.NewGuid().ToString("N"));
            var depData = new BuildDependencyData();
            object boxedSceneInfo = default(SceneDependencyInfo);
            var siType = typeof(SceneDependencyInfo);
            siType.GetField("m_Scene", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)?.SetValue(boxedSceneInfo, "Assets/FakeScene.unity");
            siType.GetField("m_ReferencedObjects", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)?.SetValue(boxedSceneInfo, new ObjectIdentifier[] { buttonOid, builtinShaderOid });
            depData.SceneInfo[sceneGuid] = (SceneDependencyInfo)boxedSceneInfo;

            var layout = new BundleExplictObjectLayout();
            var ctx = new BuildContext();
            ctx.SetContextObject<IDependencyData>(depData);
            ctx.SetContextObject<IBundleExplictObjectLayout>(layout);

            var tasks = new IBuildTask[]
            {
                new UnityEditor.Build.Pipeline.Tasks.CreateMonoScriptBundle("UnityMonoScripts"),
                new UnityEditor.Build.Pipeline.Tasks.CreateBuiltInBundle("UnityBuiltInShaders"),
            };
            var rc = BuildTasksRunner.Run(tasks, ctx);
            Assert.AreEqual(ReturnCode.Success, rc);
            Assert.IsTrue(layout.ExplicitObjectLocation.TryGetValue(buttonOid, out var msBundle),
                "CreateMonoScriptBundle must collect MonoScripts referenced by SceneInfo.");
            Assert.AreEqual("UnityMonoScripts", msBundle);
            Assert.IsTrue(layout.ExplicitObjectLocation.TryGetValue(builtinShaderOid, out var biBundle),
                "CreateBuiltInBundle must collect built-in resources referenced by SceneInfo.");
            Assert.AreEqual("UnityBuiltInShaders", biBundle);

            // Also verify the legacy CreateBuiltInShadersBundle task collects SceneInfo built-in shaders
            var legacyLayout = new BundleExplictObjectLayout();
            var legacyCtx = new BuildContext();
            legacyCtx.SetContextObject<IDependencyData>(depData);
            legacyCtx.SetContextObject<IBundleExplictObjectLayout>(legacyLayout);
            #pragma warning disable CS0618
            var legacyRc = BuildTasksRunner.Run(
                new IBuildTask[] { new UnityEditor.Build.Pipeline.Tasks.CreateBuiltInShadersBundle("UnityBuiltInShadersLegacy") },
                legacyCtx);
            #pragma warning restore CS0618
            Assert.AreEqual(ReturnCode.Success, legacyRc);
            Assert.IsTrue(legacyLayout.ExplicitObjectLocation.TryGetValue(builtinShaderOid, out var legacyBiBundle),
                "CreateBuiltInShadersBundle must also collect built-in shaders referenced by SceneInfo.");
            Assert.AreEqual("UnityBuiltInShadersLegacy", legacyBiBundle);
        }

        [Test]
        public void Sbp_GenerateBundleCommandsAndMaps_CanonicalizesAliasedMonoScriptGuids()
        {
            // Canonical Unity alias GUID for UnityEngine.UI.Button vs com.unbound.ugui primary .meta GUID
            const string buttonAliasGuid = "4e29b1a8efbd4b44bb3f3716e73f07ff";
            string buttonPath = AssetDatabase.GUIDToAssetPath(buttonAliasGuid);
            Assert.IsFalse(string.IsNullOrEmpty(buttonPath), "Expected Button canonical alias GUID to resolve.");
            string buttonPrimaryGuid = AssetDatabase.AssetPathToGUID(buttonPath);
            Assert.IsFalse(string.IsNullOrEmpty(buttonPrimaryGuid));
            if (string.Equals(buttonAliasGuid, buttonPrimaryGuid, StringComparison.OrdinalIgnoreCase))
                Assert.Ignore("Current package store does not alias Button GUID.");

            var buttonMs = AssetDatabase.LoadMainAssetAtPath(buttonPath);
            Assert.IsNotNull(buttonMs);
            Assert.IsTrue(ObjectIdentifier.TryGetObjectIdentifier(buttonMs, out var primaryOid));
            Assert.AreEqual(buttonPrimaryGuid, primaryOid.guid.ToString());

            // Construct the aliased ObjectIdentifier as CalculateAssetDependencyData produces from YAML prefabs
            object boxedAlias = primaryOid;
            typeof(ObjectIdentifier).GetField("m_GUID", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .SetValue(boxedAlias, new GUID(buttonAliasGuid));
            var aliasOid = (ObjectIdentifier)boxedAlias;

            var content = new BundleBuildContent(new List<AssetBundleBuild>());
            var depData = new BuildDependencyData();
            var writeData = new BundleWriteData();
            const string internalFile = "CAB-monoscript-alias-test";
            writeData.FileToBundle[internalFile] = "UnityMonoScripts";
            // Include BOTH aliasOid and primaryOid to verify deduplication in serializeObjects
            writeData.FileToObjects[internalFile] = new List<ObjectIdentifier> { aliasOid, primaryOid };
            writeData.FileToUsageSet[internalFile] = new BuildUsageTagSet();

            var ctx = new BuildContext();
            ctx.SetContextObject<IBundleBuildContent>(content);
            ctx.SetContextObject<IDependencyData>(depData);
            ctx.SetContextObject<IDeterministicIdentifiers>(new PrefabPackedIdentifiers());
            ctx.SetContextObject<IBundleWriteData>(writeData);

            var tasks = new IBuildTask[]
            {
                new UnityEditor.Build.Pipeline.Tasks.GenerateBundleCommands(),
                new UnityEditor.Build.Pipeline.Tasks.GenerateBundleMaps(),
            };
            var rc = BuildTasksRunner.Run(tasks, ctx);
            Assert.AreEqual(ReturnCode.Success, rc);
            Assert.AreEqual(1, writeData.WriteOperations.Count);

            var cmd = writeData.WriteOperations[0].Command;
            Assert.AreEqual(1, cmd.serializeObjects.Count,
                "Aliased and primary ObjectIdentifiers for the same MonoScript must deduplicate to a single serialized entry.");
            Assert.AreEqual(primaryOid.guid, cmd.serializeObjects[0].serializationObject.guid,
                "WriteCommand.serializeObjects must emit the primary .meta MonoScript GUID so WriteSerializedFile resolves MonoScript metadata.");

            var refMap = writeData.WriteOperations[0].ReferenceMap;
            Assert.IsNotNull(refMap);
            var expectedIndex = cmd.serializeObjects[0].serializationIndex;
            var expectedInternal = cmd.internalName;

            // Verify BOTH aliasOid and primaryOid resolve to the exact same (internalName, serializationIndex) in ReferenceMap
            var entriesProp = typeof(BuildReferenceMap).GetProperty("Entries", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            Assert.IsNotNull(entriesProp, "Expected BuildReferenceMap.Entries property.");
            var entriesObj = entriesProp.GetValue(refMap) as System.Collections.IDictionary;
            Assert.IsNotNull(entriesObj);
            Assert.IsTrue(entriesObj.Contains(primaryOid), "ReferenceMap must contain primaryOid.");
            Assert.IsTrue(entriesObj.Contains(aliasOid), "ReferenceMap must also map aliasOid to the canonical MonoScript serializationIndex.");
            var primaryEntry = ((string InternalFileName, long SerializationIndex))entriesObj[primaryOid];
            var aliasEntry = ((string InternalFileName, long SerializationIndex))entriesObj[aliasOid];
            Assert.AreEqual(expectedInternal, primaryEntry.InternalFileName,
                "primaryOid must map to WriteCommand.internalName in BuildReferenceMap.");
            Assert.AreEqual(expectedIndex, primaryEntry.SerializationIndex,
                "primaryOid must map to WriteCommand's serializationIndex in BuildReferenceMap.");
            Assert.AreEqual(primaryEntry, aliasEntry,
                "aliasOid and primaryOid must map to the identical (internalName, serializationIndex) in BuildReferenceMap.");
        }

        private static UnityEditor.Build.BuildPlayerContext CreateBuildPlayerContext(BuildTarget target = BuildTarget.Android)
        {
            var ctor = typeof(UnityEditor.Build.BuildPlayerContext).GetConstructor(
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public,
                null,
                new[] { typeof(BuildPlayerOptions) },
                null);
            Assert.IsNotNull(ctor, "Expected BuildPlayerContext(BuildPlayerOptions) constructor.");
            return (UnityEditor.Build.BuildPlayerContext)ctor.Invoke(new object[]
            {
                new BuildPlayerOptions { target = target, locationPathName = "Temp/TestPlayer.apk" }
            });
        }

        [Test]
        public void PlayerBuildProcessor_PreferencesValueWithNoDataBuilder_SkipsCleanlyWithoutThrowing()
        {
            const string prefKey = "Addressables.BuildAddressablesWithPlayerBuild";
            bool hadPref = EditorPrefs.HasKey(prefKey);
            bool prevPref = hadPref && EditorPrefs.GetBool(prefKey, true);
            var prevOverride = AddressablesPlayerBuildProcessor.BuildAddressablesOverride;

            try
            {
                EditorPrefs.SetBool(prefKey, true);
                AddressablesPlayerBuildProcessor.BuildAddressablesOverride = null;

                // Legacy/unused AddressableAssetSettings (e.g. 0.x asset with empty DataBuilders and default PreferencesValue=0)
                m_Settings = ScriptableObject.CreateInstance<AddressableAssetSettings>();
                m_Settings.BuildAddressablesWithPlayerBuild = AddressableAssetSettings.PlayerBuildOption.PreferencesValue;
                m_Settings.DataBuilders.Clear();
                AddressableAssetSettingsDefaultObject.Settings = m_Settings;

                var processor = new AddressablesPlayerBuildProcessor();
                var ctx = CreateBuildPlayerContext();

                Assert.DoesNotThrow(() => processor.PrepareForBuild(ctx),
                    "PrepareForBuild must skip cleanly when BuildAddressablesWithPlayerBuild is PreferencesValue and no player data builder is configured.");
            }
            finally
            {
                AddressablesPlayerBuildProcessor.BuildAddressablesOverride = prevOverride;
                if (hadPref) EditorPrefs.SetBool(prefKey, prevPref);
                else EditorPrefs.DeleteKey(prefKey);
            }
        }

        [Test]
        public void PlayerBuildProcessor_PreferencesValueDisabledInEditorPrefs_SkipsEvenWithBuilder()
        {
            const string prefKey = "Addressables.BuildAddressablesWithPlayerBuild";
            bool hadPref = EditorPrefs.HasKey(prefKey);
            bool prevPref = hadPref && EditorPrefs.GetBool(prefKey, true);
            var prevOverride = AddressablesPlayerBuildProcessor.BuildAddressablesOverride;
            bool overrideCalled = false;

            try
            {
                EditorPrefs.SetBool(prefKey, false);
                AddressablesPlayerBuildProcessor.BuildAddressablesOverride = _ =>
                {
                    overrideCalled = true;
                    return new AddressablesPlayerBuildResult();
                };

                m_Settings = ScriptableObject.CreateInstance<AddressableAssetSettings>();
                m_Settings.BuildAddressablesWithPlayerBuild = AddressableAssetSettings.PlayerBuildOption.PreferencesValue;
                m_PackedBuilder = ScriptableObject.CreateInstance<BuildScriptPackedMode>();
                m_Settings.DataBuilders.Add(m_PackedBuilder);
                m_Settings.ActivePlayerDataBuilderIndex = 0;
                AddressableAssetSettingsDefaultObject.Settings = m_Settings;

                var processor = new AddressablesPlayerBuildProcessor();
                processor.PrepareForBuild(CreateBuildPlayerContext());

                Assert.IsFalse(overrideCalled,
                    "PrepareForBuild must honor EditorPrefs=false when BuildAddressablesWithPlayerBuild is PreferencesValue.");
            }
            finally
            {
                AddressablesPlayerBuildProcessor.BuildAddressablesOverride = prevOverride;
                if (hadPref) EditorPrefs.SetBool(prefKey, prevPref);
                else EditorPrefs.DeleteKey(prefKey);
            }
        }

        [Test]
        public void PlayerBuildProcessor_ExplicitBuildWithPlayerAndNoBuilder_ThrowsBuildFailedException()
        {
            var prevOverride = AddressablesPlayerBuildProcessor.BuildAddressablesOverride;
            try
            {
                AddressablesPlayerBuildProcessor.BuildAddressablesOverride = null;
                m_Settings = ScriptableObject.CreateInstance<AddressableAssetSettings>();
                m_Settings.BuildAddressablesWithPlayerBuild = AddressableAssetSettings.PlayerBuildOption.BuildWithPlayer;
                m_Settings.DataBuilders.Clear();
                AddressableAssetSettingsDefaultObject.Settings = m_Settings;

                var processor = new AddressablesPlayerBuildProcessor();
                UnityEngine.TestTools.LogAssert.Expect(LogType.Error, "No active Addressables player data builder found.");
                Assert.Throws<UnityEditor.Build.BuildFailedException>(() => processor.PrepareForBuild(CreateBuildPlayerContext()),
                    "Explicit BuildWithPlayer must still fail loudly when no player data builder is configured.");
            }
            finally
            {
                AddressablesPlayerBuildProcessor.BuildAddressablesOverride = prevOverride;
            }
        }

        [Test]
        public void PlayerBuildProcessor_DoNotBuildWithPlayer_AndPreferencesWithBuilder_RespectOption()
        {
            const string prefKey = "Addressables.BuildAddressablesWithPlayerBuild";
            bool hadPref = EditorPrefs.HasKey(prefKey);
            bool prevPref = hadPref && EditorPrefs.GetBool(prefKey, true);
            var prevOverride = AddressablesPlayerBuildProcessor.BuildAddressablesOverride;
            int callCount = 0;

            try
            {
                EditorPrefs.SetBool(prefKey, true);
                AddressablesPlayerBuildProcessor.BuildAddressablesOverride = _ =>
                {
                    callCount++;
                    return new AddressablesPlayerBuildResult();
                };

                m_Settings = ScriptableObject.CreateInstance<AddressableAssetSettings>();
                m_PackedBuilder = ScriptableObject.CreateInstance<BuildScriptPackedMode>();
                m_Settings.DataBuilders.Add(m_PackedBuilder);
                m_Settings.ActivePlayerDataBuilderIndex = 0;
                AddressableAssetSettingsDefaultObject.Settings = m_Settings;

                var processor = new AddressablesPlayerBuildProcessor();

                m_Settings.BuildAddressablesWithPlayerBuild = AddressableAssetSettings.PlayerBuildOption.DoNotBuildWithPlayer;
                processor.PrepareForBuild(CreateBuildPlayerContext());
                Assert.AreEqual(0, callCount, "DoNotBuildWithPlayer must not invoke Addressables build.");

                m_Settings.BuildAddressablesWithPlayerBuild = AddressableAssetSettings.PlayerBuildOption.PreferencesValue;
                processor.PrepareForBuild(CreateBuildPlayerContext());
                Assert.AreEqual(1, callCount, "PreferencesValue with EditorPrefs=true and a valid builder must invoke Addressables build.");
            }
            finally
            {
                AddressablesPlayerBuildProcessor.BuildAddressablesOverride = prevOverride;
                if (hadPref) EditorPrefs.SetBool(prefKey, prevPref);
                else EditorPrefs.DeleteKey(prefKey);
            }
        }

        [Test]
        public void MainAssetType_AndPackedCatalog_ResolveAliasedTmpFontAssetScriptGuidAndNestedFolderLabels()
        {
            // Canonical Unity alias GUID for TMPro.TMP_FontAsset
            const string tmpFontAliasGuid = "71c1514a6bd24e1e882cebbe1904ce04";
            string tmpFontScriptPath = AssetDatabase.GUIDToAssetPath(tmpFontAliasGuid);
            var tmpFontType = Type.GetType("TMPro.TMP_FontAsset, Unity.TextMeshPro");
            if (string.IsNullOrEmpty(tmpFontScriptPath) || tmpFontType == null)
                Assert.Ignore("com.unity.ugui / Unity.TextMeshPro not present in test project.");

            // Create nested folders mimicking TextMeshPro group layout: parent folder (no labels) + child folder ("tmp_fonts" label)
            string parentDir = m_TempFolder + "/TmpParent";
            string childDir = parentDir + "/FontsAndMaterials";
            AssetDatabase.CreateFolder(m_TempFolder, "TmpParent");
            AssetDatabase.CreateFolder(parentDir, "FontsAndMaterials");

            // Create a multi-object YAML .asset where a Material sub-asset precedes the main MonoBehaviour (fileID 11400000)
            string fontAssetPath = childDir + "/SyntheticBoldSDF.asset";
            string fontYaml =
                "%YAML 1.1\n" +
                "%TAG !u! tag:unity3d.com,2011:\n" +
                "--- !u!21 &-6565756284399665595\n" +
                "Material:\n" +
                "  serializedVersion: 8\n" +
                "  m_ObjectHideFlags: 0\n" +
                "  m_Name: SyntheticBoldSDF Material\n" +
                "--- !u!114 &11400000\n" +
                "MonoBehaviour:\n" +
                "  m_ObjectHideFlags: 0\n" +
                "  m_GameObject: {fileID: 0}\n" +
                "  m_Enabled: 1\n" +
                "  m_EditorHideFlags: 0\n" +
                "  m_Script: {fileID: 11500000, guid: " + tmpFontAliasGuid + ", type: 3}\n" +
                "  m_Name: SyntheticBoldSDF\n" +
                "  m_EditorClassIdentifier: \n";
            File.WriteAllText(fontAssetPath, fontYaml);
            string fontGuid = Guid.NewGuid().ToString("N");
            File.WriteAllText(fontAssetPath + ".meta",
                "fileFormatVersion: 2\n" +
                "guid: " + fontGuid + "\n" +
                "NativeFormatImporter:\n" +
                "  externalObjects: {}\n" +
                "  mainObjectFileID: 11400000\n" +
                "  userData: \n" +
                "  assetBundleName: \n" +
                "  assetBundleVariant: \n");
            m_CreatedAssetPaths.Add(fontAssetPath);
            AssetDatabase.Refresh();

            m_Settings = ScriptableObject.CreateInstance<AddressableAssetSettings>();
            m_Settings.EnableJsonCatalog = false;
            m_Settings.AddLabel("tmp_fonts", false);
            m_PackedBuilder = ScriptableObject.CreateInstance<BuildScriptPackedMode>();
            m_Settings.DataBuilders.Add(m_PackedBuilder);
            m_Settings.ActivePlayerDataBuilderIndex = 0;

            var group = m_Settings.CreateGroup("TextMeshProRegGroup", true, false, false, null, typeof(BundledAssetGroupSchema));
            var schema = group.GetSchema<BundledAssetGroupSchema>();
            schema.IncludeInBuild = true;
            schema.IncludeAddressInCatalog = true;
            schema.IncludeGUIDInCatalog = true;
            schema.IncludeLabelsInCatalog = true;
            schema.BundleMode = BundledAssetGroupSchema.BundlePackingMode.PackTogether;

            string parentGuid = AssetDatabase.AssetPathToGUID(parentDir);
            string childGuid = AssetDatabase.AssetPathToGUID(childDir);
            Assert.IsFalse(string.IsNullOrEmpty(parentGuid));
            Assert.IsFalse(string.IsNullOrEmpty(childGuid));

            // Add parent folder FIRST (no labels), then nested child folder SECOND (with "tmp_fonts" label)
            m_Settings.CreateOrMoveEntry(parentGuid, group, false, false);
            var childEntry = m_Settings.CreateOrMoveEntry(childGuid, group, false, false);
            childEntry.SetLabel("tmp_fonts", true, true, false);

            // Direct check: YAML alias-GUID resolution and AddressableAssetEntry.MainAssetType must resolve TMPro.TMP_FontAsset
            Assert.AreEqual(tmpFontType, AddressableAssetEntry.TryResolveYamlMonoBehaviourMainType(fontAssetPath),
                "TryResolveYamlMonoBehaviourMainType must resolve aliased canonical TMP_FontAsset script GUID even when AssetDatabase.GetMainAssetTypeAtPath fails.");
            var directEntry = new AddressableAssetEntry(fontGuid, fontAssetPath, group, false);
            Assert.AreEqual(tmpFontType, directEntry.MainAssetType,
                "AddressableAssetEntry.MainAssetType must resolve aliased canonical TMP_FontAsset script GUID on multi-object YAML .asset.");

            // Packed build + catalog.bin reload check
            AddressableAssetSettingsDefaultObject.Settings = m_Settings;
            AddressableAssetSettings.BuildPlayerContent(out var buildResult);
            Assert.IsNotNull(buildResult);
            Assert.IsTrue(string.IsNullOrEmpty(buildResult.Error), $"Packed build failed: {buildResult.Error}");

            string catalogPath = Path.Combine(Addressables.BuildPath, "catalog.bin");
            Assert.IsTrue(File.Exists(catalogPath), $"Expected catalog.bin at {catalogPath}");
            var catalog = ContentCatalogData.DeserializeFromByteArray(File.ReadAllBytes(catalogPath));
            var locator = catalog.CreateLocator();

            // Untyped lookup pattern: LoadResourceLocationsAsync(guid) (type=null) then targetType.IsAssignableFrom(loc.ResourceType)
            Assert.IsTrue(locator.Locate(fontGuid, null, out var untypedLocs),
                "Catalog must contain location for font GUID expanded from folder entry.");
            bool matchedFontType = false;
            for (int i = 0; i < untypedLocs.Count; i++)
            {
                if (untypedLocs[i].ResourceType != null && tmpFontType.IsAssignableFrom(untypedLocs[i].ResourceType))
                {
                    matchedFontType = true;
                    break;
                }
            }
            Assert.IsTrue(matchedFontType,
                $"Catalog location for {fontGuid} must have ResourceType assignable to TMPro.TMP_FontAsset (got: {(untypedLocs.Count > 0 ? untypedLocs[0].ResourceType?.FullName : "none")}).");

            Assert.IsTrue(locator.Locate(fontGuid, tmpFontType, out var typedLocs) && typedLocs.Count > 0,
                "Typed catalog lookup Locate(guid, typeof(TMP_FontAsset)) must succeed.");

            Assert.IsTrue(locator.Locate("tmp_fonts", tmpFontType, out var labelLocs) && labelLocs.Count > 0,
                "Nested folder label 'tmp_fonts' must be preserved on expanded child assets even when parent folder is also in the group.");
        }

        private sealed class DeferredInitOp : AsyncOperationBase<bool>
        {
            private int m_WaitCalls;
            public bool Pending { get; private set; }

            protected override void Execute()
            {
                Pending = true;
            }

            protected override bool InvokeWaitForCompletion()
            {
                m_WaitCalls++;
                if (m_WaitCalls >= 2)
                    throw new AssertionException("Deadlock detected: InitializeAsync synchronously spun WaitForCompletion on a pending async IInitializableObject.");
                return IsDone;
            }

            public void CompleteNow()
            {
                Pending = false;
                Complete(true, true, string.Empty);
            }
        }

        private sealed class DeferredInitObject : UnityEngine.ResourceManagement.Util.IInitializableObject
        {
            public static DeferredInitOp LastOp;
            public bool Initialize(string id, string data) => true;
            public AsyncOperationHandle<bool> InitializeAsync(UnityEngine.ResourceManagement.ResourceManager rm, string id, string data)
            {
                LastOp = new DeferredInitOp();
                return rm.StartOperation(LastOp, default);
            }
        }

        [Test]
        public void InitializeAsync_WithPendingAsyncInitializationObject_CompletesAsynchronouslyWithoutDeadlock()
        {
            DeferredInitObject.LastOp = null;

            string rtDir = Path.Combine(Addressables.LibraryPath, "deferred_init_rt").Replace('\\', '/');
            Directory.CreateDirectory(rtDir);
            var catalogData = new ContentCatalogData(ResourceManagerRuntimeData.kCatalogAddress);
            catalogData.SetData(new List<ContentCatalogDataEntry>
            {
                new ContentCatalogDataEntry(typeof(TextAsset), "Assets/Fake.txt", typeof(BundledAssetProvider).FullName, new object[] { "deferred_key" })
            });
            File.WriteAllBytes(Path.Combine(rtDir, "catalog.bin"), catalogData.SerializeToByteArray());

            var rtd = new ResourceManagerRuntimeData
            {
                BuildTarget = "Android",
                AddressablesVersion = Addressables.Version
            };
            rtd.InitializationObjects.Add(UnityEngine.ResourceManagement.Util.ObjectInitializationData.CreateSerializedInitializationData<DeferredInitObject>("DeferredInit"));
            rtd.CatalogLocations.Add(new ResourceLocationData(
                new[] { ResourceManagerRuntimeData.kCatalogAddress },
                Path.Combine(rtDir, "catalog.bin").Replace('\\', '/'),
                typeof(UnityEngine.AddressableAssets.ResourceProviders.ContentCatalogProvider),
                typeof(ContentCatalogData)));
            File.WriteAllText(Path.Combine(rtDir, "settings.json"), JsonUtility.ToJson(rtd));

            try
            {
                // Force Addressables.InitializeAsync to use our packed settings.json path by pointing BuildPath & disabling Editor PlayMode fast locator
                Addressables.ResetRuntimeInstance();
                var prevPlayModeIdx = ProjectConfigData.ActivePlayModeIndex;
                try
                {
                    m_Settings = ScriptableObject.CreateInstance<AddressableAssetSettings>();
                    m_PackedPlayModeBuilder = ScriptableObject.CreateInstance<BuildScriptPackedPlayMode>();
                    m_Settings.DataBuilders.Add(m_PackedPlayModeBuilder);
                    m_Settings.ActivePlayModeDataBuilderIndex = 0;
                    AddressableAssetSettingsDefaultObject.Settings = m_Settings;
                    Directory.CreateDirectory(Addressables.BuildPath);
                    File.Copy(Path.Combine(rtDir, "settings.json"), Path.Combine(Addressables.BuildPath, "settings.json"), true);

                    var initHandle = Addressables.InitializeAsync(false);
                    Assert.IsNotNull(DeferredInitObject.LastOp, "Expected DeferredInitObject.InitializeAsync to be invoked.");
                    Assert.IsTrue(DeferredInitObject.LastOp.Pending, "Expected DeferredInitOp to remain pending asynchronously without blocking.");
                    Assert.IsFalse(initHandle.IsDone, "InitializeAsync must remain pending until async IInitializableObject completes.");

                    DeferredInitObject.LastOp.CompleteNow();

                    Assert.IsTrue(initHandle.IsDone, "InitializeAsync must complete once pending IInitializableObject finishes.");
                    Assert.AreEqual(AsyncOperationStatus.Succeeded, initHandle.Status);
                    Assert.IsNotNull(initHandle.Result);
                    Assert.IsTrue(initHandle.Result.Locate("deferred_key", typeof(TextAsset), out var locs) && locs.Count == 1,
                        "Catalog must be loaded after async IInitializableObject completes.");
                    initHandle.Release();
                }
                finally
                {
                    ProjectConfigData.ActivePlayModeIndex = prevPlayModeIdx;
                }
            }
            finally
            {
                AddressablesRuntimeProperties.ClearCachedPropertyValues();
            }
        }

        private sealed class NonSyncWaitingInitOp : AsyncOperationBase<bool>
        {
            public bool Pending { get; private set; }

            protected override void Execute()
            {
                Pending = true;
            }

            // Uses base AsyncOperationBase.InvokeWaitForCompletion() => true while !IsDone
            public void CompleteNow()
            {
                Pending = false;
                Complete(true, true, string.Empty);
            }
        }

        private sealed class NonSyncWaitingInitObject : UnityEngine.ResourceManagement.Util.IInitializableObject
        {
            public static readonly List<NonSyncWaitingInitOp> CreatedOps = new List<NonSyncWaitingInitOp>();
            public bool Initialize(string id, string data) => true;
            public AsyncOperationHandle<bool> InitializeAsync(UnityEngine.ResourceManagement.ResourceManager rm, string id, string data)
            {
                var op = new NonSyncWaitingInitOp();
                CreatedOps.Add(op);
                return rm.StartOperation(op, default);
            }
        }

        [Test]
        public void PrepGroupBundlePacking_MergingFolderLabels_DoesNotMutatePersistentGroupEntryLabels()
        {
            string root = m_TempFolder + "/DirectMergeReg";
            string folder = root + "/SubFolder";
            AssetDatabase.CreateFolder(m_TempFolder, "DirectMergeReg");
            AssetDatabase.CreateFolder(root, "SubFolder");

            string txtPath = folder + "/sample.txt";
            File.WriteAllText(txtPath, "hello");
            m_CreatedAssetPaths.Add(txtPath);
            AssetDatabase.Refresh();

            string txtGuid = AssetDatabase.AssetPathToGUID(txtPath);
            string folderGuid = AssetDatabase.AssetPathToGUID(folder);
            Assert.IsFalse(string.IsNullOrEmpty(txtGuid));
            Assert.IsFalse(string.IsNullOrEmpty(folderGuid));

            m_Settings = ScriptableObject.CreateInstance<AddressableAssetSettings>();
            m_Settings.AddLabel("direct_label", false);
            m_Settings.AddLabel("folder_only_label", false);
            var group = m_Settings.CreateGroup("DirectMergeGroup", true, false, false, null, typeof(BundledAssetGroupSchema));
            var schema = group.GetSchema<BundledAssetGroupSchema>();
            schema.IncludeInBuild = true;
            schema.BundleMode = BundledAssetGroupSchema.BundlePackingMode.PackTogether;

            // Direct entry FIRST with only "direct_label", overlapping folder SECOND with "folder_only_label"
            var directEntry = m_Settings.CreateOrMoveEntry(txtGuid, group, false, false);
            directEntry.SetLabel("direct_label", true, true, false);
            var folderEntry = m_Settings.CreateOrMoveEntry(folderGuid, group, false, false);
            folderEntry.SetLabel("folder_only_label", true, true, false);

            var bundleDefs = new List<AssetBundleBuild>();
            var packed = BuildScriptPackedMode.PrepGroupBundlePacking(group, bundleDefs, schema);

            Assert.AreEqual(1, packed.Count, "Duplicate GUID across direct and folder entries should emit one packed entry.");
            Assert.IsTrue(packed[0].labels.Contains("direct_label"), "Packed entry must keep direct label.");
            Assert.IsTrue(packed[0].labels.Contains("folder_only_label"), "Packed entry must receive merged folder label.");
            Assert.AreNotSame(directEntry, packed[0], "Packed entry with merged labels must be a build-local clone, not the persistent group entry.");
            Assert.IsTrue(directEntry.labels.Contains("direct_label"), "Persistent group entry must retain its original label.");
            Assert.IsFalse(directEntry.labels.Contains("folder_only_label"),
                "PrepGroupBundlePacking must NOT mutate labels on the persistent group entry.");
        }

        [Test]
        public void TryResolveYamlMonoBehaviourMainType_NegativeControls_RejectNonMonoBehaviourAssets()
        {
            string root = m_TempFolder + "/YamlNegReg";
            AssetDatabase.CreateFolder(m_TempFolder, "YamlNegReg");

            const string tmpFontAliasGuid = "71c1514a6bd24e1e882cebbe1904ce04";

            // (a) Multi-object .asset whose mainObjectFileID points to Material (!u!21) with a !u!114 sub-object
            string matAssetPath = root + "/MaterialWithSubMono.asset";
            File.WriteAllText(matAssetPath,
                "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n" +
                "--- !u!114 &11400000\nMonoBehaviour:\n  m_Script: {fileID: 11500000, guid: " + tmpFontAliasGuid + ", type: 3}\n" +
                "--- !u!21 &2100000\nMaterial:\n  m_Name: MainMat\n");
            File.WriteAllText(matAssetPath + ".meta",
                "fileFormatVersion: 2\nguid: " + Guid.NewGuid().ToString("N") + "\nNativeFormatImporter:\n  mainObjectFileID: 2100000\n");
            m_CreatedAssetPaths.Add(matAssetPath);

            // (b) Prefab containing a MonoBehaviour component (!u!114)
            string prefabPath = root + "/CompHolder.prefab";
            File.WriteAllText(prefabPath,
                "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n" +
                "--- !u!1 &100000\nGameObject:\n  m_Name: Holder\n" +
                "--- !u!114 &11400000\nMonoBehaviour:\n  m_Script: {fileID: 11500000, guid: " + tmpFontAliasGuid + ", type: 3}\n");
            File.WriteAllText(prefabPath + ".meta",
                "fileFormatVersion: 2\nguid: " + Guid.NewGuid().ToString("N") + "\nPrefabImporter:\n  mainObjectFileID: 0\n");
            m_CreatedAssetPaths.Add(prefabPath);

            // (c) Binary .asset file
            string binAssetPath = root + "/BinaryAsset.asset";
            File.WriteAllBytes(binAssetPath, new byte[] { 0x00, 0x01, 0x02, 0x03, 0xFF, 0xFE, 0xFD, 0xFC });
            File.WriteAllText(binAssetPath + ".meta",
                "fileFormatVersion: 2\nguid: " + Guid.NewGuid().ToString("N") + "\nNativeFormatImporter:\n  mainObjectFileID: 11400000\n");
            m_CreatedAssetPaths.Add(binAssetPath);

            Assert.IsNull(AddressableAssetEntry.TryResolveYamlMonoBehaviourMainType(matAssetPath),
                "Multi-object .asset with mainObjectFileID pointing to Material (!u!21) must not be misclassified as sub-object MonoBehaviour.");
            Assert.IsNull(AddressableAssetEntry.TryResolveYamlMonoBehaviourMainType(prefabPath),
                "Prefab containing MonoBehaviour components must not be misclassified by YAML ScriptableObject resolver.");
            Assert.IsNull(AddressableAssetEntry.TryResolveYamlMonoBehaviourMainType(binAssetPath),
                "Binary .asset must return null cleanly without throwing.");
        }

        [Test]
        public void InitializeAsync_WaitForCompletionAndSequentialAsyncInitObjects_DoNotHang()
        {
            NonSyncWaitingInitObject.CreatedOps.Clear();

            string rtDir = Path.Combine(Addressables.LibraryPath, "deferred_wait_rt").Replace('\\', '/');
            Directory.CreateDirectory(rtDir);
            var catalogData = new ContentCatalogData(ResourceManagerRuntimeData.kCatalogAddress);
            catalogData.SetData(new List<ContentCatalogDataEntry>
            {
                new ContentCatalogDataEntry(typeof(TextAsset), "Assets/Seq.txt", typeof(BundledAssetProvider).FullName, new object[] { "seq_key" })
            });
            File.WriteAllBytes(Path.Combine(rtDir, "catalog.bin"), catalogData.SerializeToByteArray());

            var rtd = new ResourceManagerRuntimeData
            {
                BuildTarget = "Android",
                AddressablesVersion = Addressables.Version
            };
            rtd.InitializationObjects.Add(UnityEngine.ResourceManagement.Util.ObjectInitializationData.CreateSerializedInitializationData<NonSyncWaitingInitObject>("SeqInit1"));
            rtd.InitializationObjects.Add(UnityEngine.ResourceManagement.Util.ObjectInitializationData.CreateSerializedInitializationData<NonSyncWaitingInitObject>("SeqInit2"));
            rtd.CatalogLocations.Add(new ResourceLocationData(
                new[] { ResourceManagerRuntimeData.kCatalogAddress },
                Path.Combine(rtDir, "catalog.bin").Replace('\\', '/'),
                typeof(UnityEngine.AddressableAssets.ResourceProviders.ContentCatalogProvider),
                typeof(ContentCatalogData)));
            File.WriteAllText(Path.Combine(rtDir, "settings.json"), JsonUtility.ToJson(rtd));

            try
            {
                Addressables.ResetRuntimeInstance();
                var prevPlayModeIdx = ProjectConfigData.ActivePlayModeIndex;
                try
                {
                    m_Settings = ScriptableObject.CreateInstance<AddressableAssetSettings>();
                    m_PackedPlayModeBuilder = ScriptableObject.CreateInstance<BuildScriptPackedPlayMode>();
                    m_Settings.DataBuilders.Add(m_PackedPlayModeBuilder);
                    m_Settings.ActivePlayModeDataBuilderIndex = 0;
                    AddressableAssetSettingsDefaultObject.Settings = m_Settings;
                    Directory.CreateDirectory(Addressables.BuildPath);
                    File.Copy(Path.Combine(rtDir, "settings.json"), Path.Combine(Addressables.BuildPath, "settings.json"), true);

                    var initHandle = Addressables.InitializeAsync(false);
                    Assert.AreEqual(1, NonSyncWaitingInitObject.CreatedOps.Count, "First async init op should start immediately.");
                    Assert.IsFalse(initHandle.IsDone);

                    // Calling WaitForCompletion() on a non-synchronously-completing async op must return immediately instead of spinning forever
                    initHandle.WaitForCompletion();
                    Assert.IsFalse(initHandle.IsDone, "Pending non-sync init op should still be in flight after non-blocking WaitForCompletion.");

                    // Complete first op -> second op starts
                    NonSyncWaitingInitObject.CreatedOps[0].CompleteNow();
                    Assert.AreEqual(2, NonSyncWaitingInitObject.CreatedOps.Count, "Second sequential async init op must start after first completes.");
                    Assert.IsFalse(initHandle.IsDone, "InitializeAsync must remain pending until second async init op finishes.");

                    // Complete second op -> catalog loads and init completes
                    NonSyncWaitingInitObject.CreatedOps[1].CompleteNow();
                    Assert.IsTrue(initHandle.IsDone);
                    Assert.AreEqual(AsyncOperationStatus.Succeeded, initHandle.Status);
                    Assert.IsNotNull(initHandle.Result);
                    Assert.IsTrue(initHandle.Result.Locate("seq_key", typeof(TextAsset), out var locs) && locs.Count == 1,
                        "Catalog must be loaded after all sequential async IInitializableObjects finish.");
                    initHandle.Release();
                }
                finally
                {
                    ProjectConfigData.ActivePlayModeIndex = prevPlayModeIdx;
                }
            }
            finally
            {
                AddressablesRuntimeProperties.ClearCachedPropertyValues();
            }
        }

        private string CreateUncompressiblePngAsset(string relPath, int width, int height, int seed)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color32[width * height];
            uint state = (uint)seed;
            for (int i = 0; i < pixels.Length; i++)
            {
                state = state * 1664525u + 1013904223u;
                byte r = (byte)(state >> 24);
                state = state * 1664525u + 1013904223u;
                byte g = (byte)(state >> 24);
                state = state * 1664525u + 1013904223u;
                byte b = (byte)(state >> 24);
                pixels[i] = new Color32(r, g, b, 255);
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            byte[] png = ImageConversion.EncodeToPNG(tex);
            Object.DestroyImmediate(tex);

            File.WriteAllBytes(relPath, png);
            m_CreatedAssetPaths.Add(relPath);
            AssetDatabase.Refresh();
            AssetDatabase.ImportAsset(relPath, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.AssetPathToGUID(relPath);
        }

        private string CreateTexturedMaterialYaml(string relPath, string matName, string texGuid)
        {
            string matGuid = Guid.NewGuid().ToString("N");
            string yaml =
                "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n" +
                "--- !u!21 &2100000\nMaterial:\n" +
                "  serializedVersion: 8\n" +
                $"  m_Name: {matName}\n" +
                "  m_Shader: {fileID: 10752, guid: 0000000000000000f000000000000000, type: 0}\n" +
                "  m_SavedProperties:\n" +
                "    serializedVersion: 3\n" +
                "    m_TexEnvs:\n" +
                "    - _MainTex:\n" +
                $"        m_Texture: {{fileID: 2800000, guid: {texGuid}, type: 3}}\n" +
                "        m_Scale: {x: 1, y: 1}\n" +
                "        m_Offset: {x: 0, y: 0}\n" +
                "    m_Floats: []\n" +
                "    m_Colors:\n" +
                "    - _Color: {r: 1, g: 1, b: 1, a: 1}\n";
            File.WriteAllText(relPath, yaml);
            File.WriteAllText(relPath + ".meta",
                $"fileFormatVersion: 2\nguid: {matGuid}\nNativeFormatImporter:\n  externalObjects: {{}}\n  mainObjectFileID: 2100000\n");
            m_CreatedAssetPaths.Add(relPath);
            AssetDatabase.Refresh();
            AssetDatabase.ImportAsset(relPath, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.AssetPathToGUID(relPath);
        }

        private string CreateRendererPrefabYaml(string relPath, string goName, string matGuid)
        {
            string prefabGuid = Guid.NewGuid().ToString("N");
            string yaml =
                "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n" +
                "--- !u!1 &100000\nGameObject:\n" +
                "  m_ObjectHideFlags: 0\n" +
                "  m_Component:\n" +
                "  - component: {fileID: 400000}\n" +
                "  - component: {fileID: 2300000}\n" +
                $"  m_Name: {goName}\n" +
                "  m_IsActive: 1\n" +
                "--- !u!4 &400000\nTransform:\n" +
                "  m_GameObject: {fileID: 100000}\n" +
                "  m_LocalRotation: {x: 0, y: 0, z: 0, w: 1}\n" +
                "  m_LocalPosition: {x: 0, y: 0, z: 0}\n" +
                "  m_LocalScale: {x: 1, y: 1, z: 1}\n" +
                "  m_Children: []\n" +
                "--- !u!23 &2300000\nMeshRenderer:\n" +
                "  m_GameObject: {fileID: 100000}\n" +
                "  m_Enabled: 1\n" +
                "  m_Materials:\n" +
                $"  - {{fileID: 2100000, guid: {matGuid}, type: 2}}\n";
            File.WriteAllText(relPath, yaml);
            File.WriteAllText(relPath + ".meta",
                $"fileFormatVersion: 2\nguid: {prefabGuid}\nPrefabImporter:\n  externalObjects: {{}}\n  userData: \n");
            m_CreatedAssetPaths.Add(relPath);
            AssetDatabase.Refresh();
            AssetDatabase.ImportAsset(relPath, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.AssetPathToGUID(relPath);
        }

        private AddressableAssetSettings CreateTestPackedSettings(out string buildPathVarId, out string loadPathVarId)
        {
            m_Settings = AddressableAssetSettings.Create("Assets/AddressableAssetsData", "SizeRegSettings", false, false);
            string profId = m_Settings.profileSettings.Reset();
            m_Settings.activeProfileId = profId;
            m_Settings.profileSettings.CreateValue("BuildTarget", "[UnityEditor.EditorUserBuildSettings.activeBuildTarget]");
            buildPathVarId = m_Settings.profileSettings.CreateValue("Local.BuildPath", "[UnityEngine.AddressableAssets.Addressables.BuildPath]/[BuildTarget]");
            loadPathVarId = m_Settings.profileSettings.CreateValue("Local.LoadPath", "{UnityEngine.AddressableAssets.Addressables.RuntimePath}/[BuildTarget]");

            m_PackedBuilder = ScriptableObject.CreateInstance<BuildScriptPackedMode>();
            m_PackedPlayModeBuilder = ScriptableObject.CreateInstance<BuildScriptPackedPlayMode>();
            m_Settings.AddDataBuilder(m_PackedBuilder, false);
            m_Settings.AddDataBuilder(m_PackedPlayModeBuilder, false);
            m_Settings.ActivePlayerDataBuilderIndex = 0;
            m_Settings.ActivePlayModeDataBuilderIndex = 1;
            AddressableAssetSettingsDefaultObject.Settings = m_Settings;
            return m_Settings;
        }

        [Test]
        public void BuildPlayerContent_CrossBundleTransitiveImplicitDependency_Recursive_IsNotDuplicatedAndLoadsAtRuntime()
        {
            RunCrossBundleTransitiveImplicitDependencyTest(nonRecursiveBuilding: false);
        }

        [Test]
        public void BuildPlayerContent_CrossBundleTransitiveImplicitDependency_NonRecursive_IsNotDuplicatedAndLoadsAtRuntime()
        {
            RunCrossBundleTransitiveImplicitDependencyTest(nonRecursiveBuilding: true);
        }

        private void RunCrossBundleTransitiveImplicitDependencyTest(bool nonRecursiveBuilding)
        {
            string dir = m_TempFolder + "/CrossBundleImplicit";
            AssetDatabase.CreateFolder(m_TempFolder, "CrossBundleImplicit");

            // Large uncompressible implicit texture (256x256, ~45 KB BC1/DXT1 compressed) not assigned to any Addressables group
            string texGuid = CreateUncompressiblePngAsset(dir + "/LargeImplicitTex.png", 256, 256, 1337);
            Assert.IsFalse(string.IsNullOrEmpty(texGuid));

            // GroupBase owns ExplicitBaseMat, which directly references LargeImplicitTex
            string baseMatGuid = CreateTexturedMaterialYaml(dir + "/ExplicitBaseMat.mat", "ExplicitBaseMat", texGuid);
            // GroupConsumer owns ExplicitConsumer prefab, which references ExplicitBaseMat (explicit in GroupBase)
            string consumerGuid = CreateRendererPrefabYaml(dir + "/ExplicitConsumer.prefab", "ExplicitConsumer", baseMatGuid);
            // GroupOther independently owns OtherMat, which ALSO directly references LargeImplicitTex
            // (verifies duplicated implicit objects do not cause GroupConsumer to spuriously depend on GroupOther)
            string otherMatGuid = CreateTexturedMaterialYaml(dir + "/OtherMat.mat", "OtherMat", texGuid);

            CreateTestPackedSettings(out string buildPathVarId, out string loadPathVarId);
            m_Settings.NonRecursiveBuilding = nonRecursiveBuilding;

            AddressableAssetGroup MakeGroup(string name, bool isDefault)
            {
                var g = m_Settings.CreateGroup(name, isDefault, false, false, null, typeof(BundledAssetGroupSchema));
                var s = g.GetSchema<BundledAssetGroupSchema>();
                s.BuildPath.SetVariableById(m_Settings, buildPathVarId);
                s.LoadPath.SetVariableById(m_Settings, loadPathVarId);
                s.IncludeInBuild = true;
                return g;
            }

            var groupBase = MakeGroup("SizeBase", true);
            var groupConsumer = MakeGroup("SizeConsumer", false);
            var groupOther = MakeGroup("SizeOther", false);

            m_Settings.CreateOrMoveEntry(baseMatGuid, groupBase, false, false).SetAddress("ExplicitBaseMat", false);
            m_Settings.CreateOrMoveEntry(consumerGuid, groupConsumer, false, false).SetAddress("ExplicitConsumer", false);
            m_Settings.CreateOrMoveEntry(otherMatGuid, groupOther, false, false).SetAddress("OtherMat", false);

            AddressableAssetSettings.BuildPlayerContent(out AddressablesPlayerBuildResult buildResult);
            Assert.IsNotNull(buildResult);
            Assert.IsTrue(string.IsNullOrEmpty(buildResult.Error), $"BuildPlayerContent error: {buildResult.Error}");

            AddressablesPlayerBuildResult.BundleBuildResult baseBundle = null;
            AddressablesPlayerBuildResult.BundleBuildResult consumerBundle = null;
            AddressablesPlayerBuildResult.BundleBuildResult otherBundle = null;
            for (int i = 0; i < buildResult.AssetBundleBuildResults.Count; i++)
            {
                var b = buildResult.AssetBundleBuildResults[i];
                if (b.InternalBundleName.StartsWith("sizebase_", StringComparison.OrdinalIgnoreCase)) baseBundle = b;
                else if (b.InternalBundleName.StartsWith("sizeconsumer_", StringComparison.OrdinalIgnoreCase)) consumerBundle = b;
                else if (b.InternalBundleName.StartsWith("sizeother_", StringComparison.OrdinalIgnoreCase)) otherBundle = b;
            }

            Assert.IsNotNull(baseBundle, "Expected sizebase bundle.");
            Assert.IsNotNull(consumerBundle, "Expected sizeconsumer bundle.");
            Assert.IsNotNull(otherBundle, "Expected sizeother bundle.");

            long baseSize = new FileInfo(baseBundle.FilePath).Length;
            long consumerSize = new FileInfo(consumerBundle.FilePath).Length;
            long otherSize = new FileInfo(otherBundle.FilePath).Length;

            Assert.Greater(baseSize, 20 * 1024, $"Expected GroupBase bundle to contain the 256x256 texture, got {baseSize} bytes.");
            Assert.Greater(otherSize, 20 * 1024, $"Expected GroupOther bundle to contain the 256x256 texture, got {otherSize} bytes.");
            Assert.Less(consumerSize, baseSize / 2,
                $"GroupConsumer ({consumerSize} B) must NOT duplicate GroupBase's ({baseSize} B) implicit texture across explicit bundle boundary.");

            // Verify catalog dependencies: ExplicitConsumer must depend on GroupBase and NOT spuriously on GroupOther
            string catalogPath = Path.Combine(Addressables.BuildPath, "catalog.bin");
            var catalog = ContentCatalogData.DeserializeFromByteArray(File.ReadAllBytes(catalogPath));
            ContentCatalogDataEntry consumerEntry = null;
            for (int i = 0; i < catalog.Entries.Count; i++)
            {
                if (catalog.Entries[i].Keys.Contains("ExplicitConsumer"))
                {
                    consumerEntry = catalog.Entries[i];
                    break;
                }
            }
            Assert.IsNotNull(consumerEntry, "ExplicitConsumer entry missing from catalog.");
            Assert.IsTrue(consumerEntry.Dependencies.Contains(consumerBundle.InternalBundleName), "Expected self bundle dependency.");
            Assert.IsTrue(consumerEntry.Dependencies.Contains(baseBundle.InternalBundleName), "Expected dependency on GroupBase bundle.");
            Assert.IsFalse(consumerEntry.Dependencies.Contains(otherBundle.InternalBundleName),
                "GroupConsumer must NOT spuriously depend on GroupOther solely because both GroupBase and GroupOther pack the same implicit texture.");

            // Verify runtime loading via Addressables resolves cross-bundle Material and its implicit Texture2D
            Addressables.ResetRuntimeInstance();
            var initOp = Addressables.InitializeAsync(false);
            initOp.WaitForCompletion();
            Assert.AreEqual(AsyncOperationStatus.Succeeded, initOp.Status, "Addressables.InitializeAsync failed.");
            try
            {
                var loadOp = Addressables.LoadAssetAsync<GameObject>("ExplicitConsumer");
                var prefab = loadOp.WaitForCompletion();
                Assert.AreEqual(AsyncOperationStatus.Succeeded, loadOp.Status, "LoadAssetAsync<GameObject> failed.");
                Assert.IsNotNull(prefab, "Loaded prefab was null.");
                var mr = prefab.GetComponent<MeshRenderer>();
                Assert.IsNotNull(mr, "Loaded prefab missing MeshRenderer.");
                Assert.IsNotNull(mr.sharedMaterial, "Cross-bundle sharedMaterial failed to resolve.");
                Assert.AreEqual("ExplicitBaseMat", mr.sharedMaterial.name);
                Assert.IsNotNull(mr.sharedMaterial.mainTexture, "Implicit Texture2D on cross-bundle material failed to resolve.");
                Assert.AreEqual(256, mr.sharedMaterial.mainTexture.width);
                Assert.AreEqual(256, mr.sharedMaterial.mainTexture.height);
                Addressables.Release(loadOp);
            }
            finally
            {
                Addressables.Release(initOp);
                Addressables.ResetRuntimeInstance();
            }
        }

        [Test]
        public void BuildPlayerContent_PrefabVariantReferencingExplicitBasePrefab_DoesNotDuplicateBaseImplicitTexture()
        {
            string dir = m_TempFolder + "/PrefabVariantDedup";
            AssetDatabase.CreateFolder(m_TempFolder, "PrefabVariantDedup");

            string texGuid = CreateUncompressiblePngAsset(dir + "/VariantBaseTex.png", 256, 256, 4242);
            string matGuid = CreateTexturedMaterialYaml(dir + "/VariantBaseMat.mat", "VariantBaseMat", texGuid);
            string basePrefabGuid = CreateRendererPrefabYaml(dir + "/BasePrefab.prefab", "BasePrefab", matGuid);

            // Create a Prefab Variant referencing BasePrefab via both editor-only PrefabAsset (100100000)
            // and valid player object (100000) without directly referencing VariantBaseTex.
            string variantPath = dir + "/VariantPrefab.prefab";
            string variantGuid = Guid.NewGuid().ToString("N");
            string variantYaml =
                "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n" +
                "--- !u!1 &100000\nGameObject:\n" +
                "  m_ObjectHideFlags: 0\n" +
                $"  m_CorrespondingSourceObject: {{fileID: 100000, guid: {basePrefabGuid}, type: 3}}\n" +
                "  m_PrefabInstance: {fileID: 0}\n" +
                $"  m_PrefabAsset: {{fileID: 100100000, guid: {basePrefabGuid}, type: 3}}\n" +
                "  m_Component:\n" +
                "  - component: {fileID: 400000}\n" +
                "  m_Name: VariantPrefab\n" +
                "  m_IsActive: 1\n" +
                "--- !u!4 &400000\nTransform:\n" +
                "  m_GameObject: {fileID: 100000}\n" +
                "  m_LocalRotation: {x: 0, y: 0, z: 0, w: 1}\n" +
                "  m_LocalPosition: {x: 0, y: 0, z: 0}\n" +
                "  m_LocalScale: {x: 1, y: 1, z: 1}\n" +
                "  m_Children: []\n";
            File.WriteAllText(variantPath, variantYaml);
            File.WriteAllText(variantPath + ".meta",
                $"fileFormatVersion: 2\nguid: {variantGuid}\nPrefabImporter:\n  externalObjects: {{}}\n  userData: \n");
            m_CreatedAssetPaths.Add(variantPath);
            AssetDatabase.Refresh();
            AssetDatabase.ImportAsset(variantPath, ImportAssetOptions.ForceUpdate);
            variantGuid = AssetDatabase.AssetPathToGUID(variantPath);

            CreateTestPackedSettings(out string buildPathVarId, out string loadPathVarId);
            m_Settings.NonRecursiveBuilding = false;

            var groupBase = m_Settings.CreateGroup("VarBase", true, false, false, null, typeof(BundledAssetGroupSchema));
            var schemaBase = groupBase.GetSchema<BundledAssetGroupSchema>();
            schemaBase.BuildPath.SetVariableById(m_Settings, buildPathVarId);
            schemaBase.LoadPath.SetVariableById(m_Settings, loadPathVarId);

            var groupVar = m_Settings.CreateGroup("VarChild", false, false, false, null, typeof(BundledAssetGroupSchema));
            var schemaVar = groupVar.GetSchema<BundledAssetGroupSchema>();
            schemaVar.BuildPath.SetVariableById(m_Settings, buildPathVarId);
            schemaVar.LoadPath.SetVariableById(m_Settings, loadPathVarId);

            m_Settings.CreateOrMoveEntry(basePrefabGuid, groupBase, false, false).SetAddress("BasePrefab", false);
            m_Settings.CreateOrMoveEntry(variantGuid, groupVar, false, false).SetAddress("VariantPrefab", false);

            AddressableAssetSettings.BuildPlayerContent(out AddressablesPlayerBuildResult buildResult);
            Assert.IsNotNull(buildResult);
            Assert.IsTrue(string.IsNullOrEmpty(buildResult.Error), $"BuildPlayerContent error: {buildResult.Error}");

            AddressablesPlayerBuildResult.BundleBuildResult baseBundle = null;
            AddressablesPlayerBuildResult.BundleBuildResult varBundle = null;
            for (int i = 0; i < buildResult.AssetBundleBuildResults.Count; i++)
            {
                var b = buildResult.AssetBundleBuildResults[i];
                if (b.InternalBundleName.StartsWith("varbase_", StringComparison.OrdinalIgnoreCase)) baseBundle = b;
                else if (b.InternalBundleName.StartsWith("varchild_", StringComparison.OrdinalIgnoreCase)) varBundle = b;
            }
            Assert.IsNotNull(baseBundle);
            Assert.IsNotNull(varBundle);

            long baseSize = new FileInfo(baseBundle.FilePath).Length;
            long varSize = new FileInfo(varBundle.FilePath).Length;
            Assert.Greater(baseSize, 20 * 1024, $"Expected BasePrefab bundle to hold implicit texture, got {baseSize} B.");
            Assert.Less(varSize, baseSize / 2,
                $"Variant bundle ({varSize} B) must NOT pack non-player PrefabAsset or duplicate BasePrefab's ({baseSize} B) implicit texture.");

            var abBase = AssetBundle.LoadFromFile(baseBundle.FilePath);
            var abVar = AssetBundle.LoadFromFile(varBundle.FilePath);
            Assert.IsNotNull(abBase);
            Assert.IsNotNull(abVar);
            try
            {
                var loadedVar = abVar.LoadAsset<GameObject>(variantPath);
                Assert.IsNotNull(loadedVar, "VariantPrefab failed to load from built bundle.");
                Assert.AreEqual("VariantPrefab", loadedVar.name);
            }
            finally
            {
                abVar.Unload(true);
                abBase.Unload(true);
            }
        }

        [Test]
        public void FolderEntry_GatherAllAssets_ExcludesChildrenOwnedByOtherGroupsAndCloserExplicitSubfolders()
        {
            string root = m_TempFolder + "/FolderOwnerReg";
            string subOther = root + "/SubOther";
            string deepOther = subOther + "/Deep";
            AssetDatabase.CreateFolder(m_TempFolder, "FolderOwnerReg");
            AssetDatabase.CreateFolder(root, "SubOther");
            AssetDatabase.CreateFolder(subOther, "Deep");

            string rootOnlyPath = root + "/root_only.txt";
            string directOtherPath = root + "/direct_other.txt";
            string subFilePath = subOther + "/sub_file.txt";
            string deepFilePath = deepOther + "/deep_file.txt";
            File.WriteAllText(rootOnlyPath, "root");
            File.WriteAllText(directOtherPath, "direct");
            File.WriteAllText(subFilePath, "sub");
            File.WriteAllText(deepFilePath, "deep");
            m_CreatedAssetPaths.Add(rootOnlyPath);
            m_CreatedAssetPaths.Add(directOtherPath);
            m_CreatedAssetPaths.Add(subFilePath);
            m_CreatedAssetPaths.Add(deepFilePath);
            AssetDatabase.Refresh();

            string rootGuid = AssetDatabase.AssetPathToGUID(root);
            string subOtherGuid = AssetDatabase.AssetPathToGUID(subOther);
            string rootOnlyGuid = AssetDatabase.AssetPathToGUID(rootOnlyPath);
            string directOtherGuid = AssetDatabase.AssetPathToGUID(directOtherPath);
            string subFileGuid = AssetDatabase.AssetPathToGUID(subFilePath);
            string deepFileGuid = AssetDatabase.AssetPathToGUID(deepFilePath);

            m_Settings = ScriptableObject.CreateInstance<AddressableAssetSettings>();
            var groupRoot = m_Settings.CreateGroup("GroupRoot", true, false, false, null, typeof(BundledAssetGroupSchema));
            var groupDirect = m_Settings.CreateGroup("GroupDirect", false, false, false, null, typeof(BundledAssetGroupSchema));
            var groupSub = m_Settings.CreateGroup("GroupSub", false, false, false, null, typeof(BundledAssetGroupSchema));

            m_Settings.CreateOrMoveEntry(rootGuid, groupRoot, false, false);
            m_Settings.CreateOrMoveEntry(directOtherGuid, groupDirect, false, false);
            m_Settings.CreateOrMoveEntry(subOtherGuid, groupSub, false, false);

            var rootPacked = BuildScriptPackedMode.PrepGroupBundlePacking(groupRoot, new List<AssetBundleBuild>(), groupRoot.GetSchema<BundledAssetGroupSchema>());
            var directPacked = BuildScriptPackedMode.PrepGroupBundlePacking(groupDirect, new List<AssetBundleBuild>(), groupDirect.GetSchema<BundledAssetGroupSchema>());
            var subPacked = BuildScriptPackedMode.PrepGroupBundlePacking(groupSub, new List<AssetBundleBuild>(), groupSub.GetSchema<BundledAssetGroupSchema>());

            Assert.AreEqual(1, rootPacked.Count, "Root folder group must exclude children explicitly owned by other groups or closer explicit subfolders.");
            Assert.AreEqual(rootOnlyGuid, rootPacked[0].guid);

            Assert.AreEqual(1, directPacked.Count);
            Assert.AreEqual(directOtherGuid, directPacked[0].guid);

            var subGuids = new HashSet<string>();
            for (int i = 0; i < subPacked.Count; i++)
                subGuids.Add(subPacked[i].guid);
            Assert.AreEqual(2, subGuids.Count);
            Assert.IsTrue(subGuids.Contains(subFileGuid));
            Assert.IsTrue(subGuids.Contains(deepFileGuid));
        }

        [Test]
        public void ContentCatalogData_BinaryV2_DeduplicatesStringsAndDependencyBuckets_RoundTripsAndReadsLegacyV1()
        {
            var depListA = new List<object>();
            var depListB = new List<object>();
            for (int i = 0; i < 8; i++)
            {
                depListA.Add($"shared_dependency_bundle_alpha_{i}_assets_all.bundle");
                depListB.Add($"shared_dependency_bundle_beta_{i}_assets_all.bundle");
            }

            var catalog = new ContentCatalogData("AddressablesMainContentCatalog")
            {
                BuildResultHash = "0123456789abcdef0123456789abcdef",
                InstanceProviderData = UnityEngine.ResourceManagement.Util.ObjectInitializationData.CreateSerializedInitializationData<InstanceProvider>(),
                SceneProviderData = UnityEngine.ResourceManagement.Util.ObjectInitializationData.CreateSerializedInitializationData<SceneProvider>()
            };
            catalog.ResourceProviderData.Add(UnityEngine.ResourceManagement.Util.ObjectInitializationData.CreateSerializedInitializationData<AssetBundleProvider>());
            catalog.ResourceProviderData.Add(UnityEngine.ResourceManagement.Util.ObjectInitializationData.CreateSerializedInitializationData<BundledAssetProvider>());

            var entries = new List<ContentCatalogDataEntry>();
            var hashKey = Hash128.Compute("catalog_v2_hash_key");
            entries.Add(new ContentCatalogDataEntry(
                typeof(IAssetBundleResource),
                "{UnityEngine.AddressableAssets.Addressables.RuntimePath}/Android/shared_bundle.bundle",
                typeof(AssetBundleProvider).FullName,
                new object[] { "shared_bundle.bundle", 42, 1234567890123L, hashKey },
                null,
                new AssetBundleRequestOptions { BundleName = "shared_bundle.bundle", BundleSize = 12345, Crc = 999u, Hash = "abcd" }));

            // Include string extraData, empty string vs null distinction, and a null entry (skipped cleanly)
            entries.Add(new ContentCatalogDataEntry(
                typeof(string),
                string.Empty,
                null,
                new object[] { string.Empty, null },
                depListA,
                "raw_string_extra_data"));
            entries.Add(null);

            for (int i = 0; i < 400; i++)
            {
                var deps = (i % 2 == 0) ? depListA : depListB;
                entries.Add(new ContentCatalogDataEntry(
                    typeof(GameObject),
                    $"Assets/Content/Items/Item_{i:D4}.prefab",
                    typeof(BundledAssetProvider).FullName,
                    new object[] { $"item_{i:D4}", "common_label" },
                    deps,
                    null));
            }
            catalog.SetData(entries);

            byte[] v2Bytes = catalog.SerializeToByteArray();
            Assert.IsTrue(ContentCatalogData.IsBinaryCatalog(v2Bytes));
            Assert.AreEqual(2, BitConverter.ToInt32(v2Bytes, 4), "Expected binary catalog format version 2.");

            // Build equivalent V1 payload to verify V2 size win AND V1 backward compatibility
            byte[] v1Bytes = BuildLegacyV1BinaryCatalog(catalog);
            Assert.Less(v2Bytes.Length, v1Bytes.Length / 3,
                $"Expected V2 binary catalog ({v2Bytes.Length} B) to be < 33% of V1 ({v1Bytes.Length} B) via string interning and dependency bucket dedup.");

            // Round-trip V2
            var rtV2 = ContentCatalogData.DeserializeFromByteArray(v2Bytes);
            Assert.IsNotNull(rtV2);
            Assert.AreEqual(catalog.ProviderId, rtV2.ProviderId);
            Assert.AreEqual(catalog.BuildResultHash, rtV2.BuildResultHash);
            Assert.AreEqual(typeof(InstanceProvider), rtV2.InstanceProviderData.ObjectType.Value);
            Assert.AreEqual(typeof(SceneProvider), rtV2.SceneProviderData.ObjectType.Value);
            Assert.AreEqual(2, rtV2.ResourceProviderData.Count);
            Assert.AreEqual(typeof(AssetBundleProvider), rtV2.ResourceProviderData[0].ObjectType.Value);
            Assert.AreEqual(typeof(BundledAssetProvider), rtV2.ResourceProviderData[1].ObjectType.Value);
            // 1 bundle entry + 1 string-extraData entry + 400 item entries (null entry skipped)
            Assert.AreEqual(402, rtV2.Entries.Count);
            Assert.AreEqual(typeof(IAssetBundleResource), rtV2.Entries[0].ResourceType);
            Assert.AreEqual(4, rtV2.Entries[0].Keys.Count);
            Assert.AreEqual("shared_bundle.bundle", rtV2.Entries[0].Keys[0]);
            Assert.AreEqual(42, rtV2.Entries[0].Keys[1]);
            Assert.AreEqual(1234567890123L, rtV2.Entries[0].Keys[2]);
            Assert.AreEqual(hashKey, rtV2.Entries[0].Keys[3]);
            Assert.IsInstanceOf<AssetBundleRequestOptions>(rtV2.Entries[0].Data);
            Assert.AreEqual(12345L, ((AssetBundleRequestOptions)rtV2.Entries[0].Data).BundleSize);
            Assert.AreEqual(0, rtV2.Entries[0].Dependencies.Count);

            // Empty string vs null preservation & string extraData round-trip
            Assert.AreEqual(string.Empty, rtV2.Entries[1].InternalId);
            Assert.IsNull(rtV2.Entries[1].Provider);
            Assert.AreEqual(string.Empty, rtV2.Entries[1].Keys[0]);
            Assert.IsNull(rtV2.Entries[1].Keys[1]);
            Assert.AreEqual("raw_string_extra_data", rtV2.Entries[1].Data);

            Assert.AreEqual(depListA.Count, rtV2.Entries[2].Dependencies.Count);
            Assert.AreEqual(depListA[0], rtV2.Entries[2].Dependencies[0]);
            // Verify entries sharing a dependency bucket do not alias the same mutable List<object>
            Assert.AreNotSame(rtV2.Entries[2].Dependencies, rtV2.Entries[4].Dependencies,
                "Entries sharing a V2 dependency bucket must receive independent List<object> instances.");

            // Verify legacy V1 deserialization still works
            var rtV1 = ContentCatalogData.DeserializeFromByteArray(v1Bytes);
            Assert.IsNotNull(rtV1);
            Assert.AreEqual(402, rtV1.Entries.Count);
            Assert.AreEqual(rtV2.Entries[2].InternalId, rtV1.Entries[2].InternalId);
            Assert.AreEqual(rtV2.Entries[2].Dependencies.Count, rtV1.Entries[2].Dependencies.Count);

            // Verify corrupted V2 payloads fail loudly with InvalidDataException (no OOM or silent garbage)
            byte[] overflowVarInt = { (byte)'U', (byte)'B', (byte)'C', (byte)'C', 2, 0, 0, 0, 0xFF, 0xFF, 0xFF, 0xFF, 0x0F };
            Assert.Throws<InvalidDataException>(() => ContentCatalogData.DeserializeFromByteArray(overflowVarInt));
            byte[] hugeCountOomGuard = { (byte)'U', (byte)'B', (byte)'C', (byte)'C', 2, 0, 0, 0, 0x80, 0x80, 0x80, 0x40 };
            Assert.Throws<InvalidDataException>(() => ContentCatalogData.DeserializeFromByteArray(hugeCountOomGuard));
            byte[] truncatedStr = { (byte)'U', (byte)'B', (byte)'C', (byte)'C', 2, 0, 0, 0, 1, 10, (byte)'a', (byte)'b' };
            Assert.Throws<InvalidDataException>(() => ContentCatalogData.DeserializeFromByteArray(truncatedStr));
            // Out-of-range string index in LocatorId (strCount=0, bucketCount=0, locatorIdIdx=5)
            byte[] badStrIdx = { (byte)'U', (byte)'B', (byte)'C', (byte)'C', 2, 0, 0, 0, 0, 0, 5 };
            Assert.Throws<InvalidDataException>(() => ContentCatalogData.DeserializeFromByteArray(badStrIdx));
            // Unknown key tag (99) inside bucket 0 (strCount=0, bucketCount=1, dCount=1, tag=99)
            byte[] unknownKeyTag = { (byte)'U', (byte)'B', (byte)'C', (byte)'C', 2, 0, 0, 0, 0, 1, 1, 99 };
            Assert.Throws<InvalidDataException>(() => ContentCatalogData.DeserializeFromByteArray(unknownKeyTag));
            // Null Hash128 string inside bucket 0 (strCount=0, bucketCount=1, dCount=1, tag=4, strIdx=0)
            byte[] nullHashKey = { (byte)'U', (byte)'B', (byte)'C', (byte)'C', 2, 0, 0, 0, 0, 1, 1, 4, 0 };
            Assert.Throws<InvalidDataException>(() => ContentCatalogData.DeserializeFromByteArray(nullHashKey));
            // Out-of-range dependency bucket index in entry 0 (strCount=0, bucketCount=0, header fields=0, provCount=0, entryCount=1, entry fields=0, kCount=0, depBucketIdx=1)
            byte[] badDepBucketIdx = {
                (byte)'U', (byte)'B', (byte)'C', (byte)'C', 2, 0, 0, 0,
                0, 0,
                0, 0,
                0, 0, 0, 0,
                0, 0, 0, 0,
                0,
                1,
                0, 0, 0, 0, 0, 1
            };
            Assert.Throws<InvalidDataException>(() => ContentCatalogData.DeserializeFromByteArray(badDepBucketIdx));
        }

        private static byte[] BuildLegacyV1BinaryCatalog(ContentCatalogData cat)
        {
            using (var ms = new MemoryStream())
            using (var bw = new BinaryWriter(ms, System.Text.Encoding.UTF8, true))
            {
                void WriteStr(string s)
                {
                    if (s == null) { bw.Write(-1); return; }
                    byte[] b = System.Text.Encoding.UTF8.GetBytes(s);
                    bw.Write(b.Length);
                    bw.Write(b);
                }
                void WriteInit(UnityEngine.ResourceManagement.Util.ObjectInitializationData d)
                {
                    WriteStr(d.Id);
                    WriteStr(d.ObjectType.AssemblyName);
                    WriteStr(d.ObjectType.ClassName);
                    WriteStr(d.Data);
                }
                void WriteKey(object key)
                {
                    if (key == null) bw.Write((byte)0);
                    else if (key is string s) { bw.Write((byte)1); WriteStr(s); }
                    else if (key is int iv) { bw.Write((byte)2); bw.Write(iv); }
                    else if (key is long lv) { bw.Write((byte)3); bw.Write(lv); }
                    else if (key is Hash128 h) { bw.Write((byte)4); WriteStr(h.ToString()); }
                    else { bw.Write((byte)1); WriteStr(key.ToString()); }
                }

                bw.Write(new byte[] { (byte)'U', (byte)'B', (byte)'C', (byte)'C' });
                bw.Write(1); // V1
                WriteStr(cat.ProviderId);
                WriteStr(cat.BuildResultHash);
                WriteInit(cat.InstanceProviderData);
                WriteInit(cat.SceneProviderData);
                bw.Write(cat.ResourceProviderData.Count);
                for (int i = 0; i < cat.ResourceProviderData.Count; i++)
                    WriteInit(cat.ResourceProviderData[i]);
                int validEntries = 0;
                for (int i = 0; i < cat.Entries.Count; i++)
                    if (cat.Entries[i] != null) validEntries++;
                bw.Write(validEntries);
                for (int i = 0; i < cat.Entries.Count; i++)
                {
                    var e = cat.Entries[i];
                    if (e == null) continue;
                    WriteStr(e.InternalId);
                    WriteStr(e.Provider);
                    WriteStr(e.ResourceType?.Assembly.FullName);
                    WriteStr(e.ResourceType?.FullName);
                    bw.Write(e.Keys.Count);
                    for (int k = 0; k < e.Keys.Count; k++) WriteKey(e.Keys[k]);
                    bw.Write(e.Dependencies.Count);
                    for (int d = 0; d < e.Dependencies.Count; d++) WriteKey(e.Dependencies[d]);
                    if (e.Data == null) bw.Write((byte)0);
                    else
                    {
                        bw.Write((byte)1);
                        var dt = e.Data.GetType();
                        WriteStr(dt.Assembly.FullName);
                        WriteStr(dt.FullName);
                        WriteStr(e.Data is string ds ? ds : JsonUtility.ToJson(e.Data));
                    }
                }
                bw.Flush();
                return ms.ToArray();
            }
        }

        [Test]
        public void Sbp_SceneBundle_CrossBundleExplicitPrefab_Recursive_DoesNotDuplicateImplicitTextureIntoSceneBundle()
        {
            RunSceneBundleCrossBundleExplicitPrefabDedupTest(nonRecursiveDependencies: false);
        }

        [Test]
        public void Sbp_SceneBundle_CrossBundleExplicitPrefab_NonRecursive_DoesNotDuplicateImplicitTextureIntoSceneBundle()
        {
            RunSceneBundleCrossBundleExplicitPrefabDedupTest(nonRecursiveDependencies: true);
        }

        private void RunSceneBundleCrossBundleExplicitPrefabDedupTest(bool nonRecursiveDependencies)
        {
            string dir = m_TempFolder + "/SceneDedupReg";
            AssetDatabase.CreateFolder(m_TempFolder, "SceneDedupReg");

            // Large 512x512 (~170 KB BC1) texture owned implicitly by explicit SceneExtPrefab in prefab_bundle
            string extTexGuid = CreateUncompressiblePngAsset(dir + "/SceneExtTex.png", 512, 512, 9001);
            string extMatGuid = CreateTexturedMaterialYaml(dir + "/SceneExtMat.mat", "SceneExtMat", extTexGuid);
            string prefabPath = dir + "/SceneExtPrefab.prefab";
            string prefabGuid = CreateRendererPrefabYaml(prefabPath, "SceneExtPrefab", extMatGuid);

            // Positive control: 2-hop local unbundled chain (RefScene -> SceneLocalMat -> SceneLocalTex 256x256 ~45 KB BC1 + built-in shader)
            // MUST still be packed into scene_bundle AND its built-in shader must be visible in SceneInfo.referencedObjects.
            string localTexGuid = CreateUncompressiblePngAsset(dir + "/SceneLocalTex.png", 256, 256, 7777);
            string localMatGuid = CreateTexturedMaterialYaml(dir + "/SceneLocalMat.mat", "SceneLocalMat", localTexGuid);

            string scenePath = dir + "/RefScene.unity";
            string sceneGuid = Guid.NewGuid().ToString("N");
            string sceneYaml =
                "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n" +
                "--- !u!1 &100001\nGameObject:\n" +
                "  m_ObjectHideFlags: 0\n" +
                $"  m_CorrespondingSourceObject: {{fileID: 100000, guid: {prefabGuid}, type: 3}}\n" +
                "  m_Component:\n" +
                "  - component: {fileID: 400001}\n" +
                "  - component: {fileID: 2300001}\n" +
                "  m_Name: SceneRoot\n" +
                "  m_IsActive: 1\n" +
                "--- !u!4 &400001\nTransform:\n" +
                "  m_GameObject: {fileID: 100001}\n" +
                "  m_LocalRotation: {x: 0, y: 0, z: 0, w: 1}\n" +
                "  m_LocalPosition: {x: 0, y: 0, z: 0}\n" +
                "  m_LocalScale: {x: 1, y: 1, z: 1}\n" +
                "  m_Children: []\n" +
                "--- !u!23 &2300001\nMeshRenderer:\n" +
                "  m_GameObject: {fileID: 100001}\n" +
                "  m_Enabled: 1\n" +
                "  m_Materials:\n" +
                $"  - {{fileID: 2100000, guid: {localMatGuid}, type: 2}}\n";
            File.WriteAllText(scenePath, sceneYaml);
            File.WriteAllText(scenePath + ".meta",
                $"fileFormatVersion: 2\nguid: {sceneGuid}\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n");
            m_CreatedAssetPaths.Add(scenePath);
            AssetDatabase.Refresh();
            AssetDatabase.ImportAsset(scenePath, ImportAssetOptions.ForceUpdate);

            string outDir = Path.Combine("Library", "SbpSceneDedupOut_" + Guid.NewGuid().ToString("N").Substring(0, 8));
            m_TempDiskDirs.Add(outDir);
            Directory.CreateDirectory(outDir);

            var builds = new List<AssetBundleBuild>
            {
                new AssetBundleBuild
                {
                    assetBundleName = "prefab_bundle.bundle",
                    assetNames = new[] { prefabPath },
                    addressableNames = new[] { prefabPath }
                },
                new AssetBundleBuild
                {
                    assetBundleName = "scene_bundle.bundle",
                    assetNames = new[] { scenePath },
                    addressableNames = new[] { scenePath }
                }
            };

            var content = new BundleBuildContent(builds);
            var buildParams = new BundleBuildParameters(
                EditorUserBuildSettings.activeBuildTarget,
                EditorUserBuildSettings.selectedBuildTargetGroup,
                outDir)
            {
                UseCache = false,
                NonRecursiveDependencies = nonRecursiveDependencies
            };

            // Verify public SceneInfo.referencedObjects contains 2-hop unbundled texture + built-in shader
            // and CreateBuiltInBundle collects the built-in shader from the scene's 2-hop material.
            var checkCtx = new BuildContext();
            var checkDepData = new BuildDependencyData();
            var checkLayout = new BundleExplictObjectLayout();
            checkCtx.SetContextObject<IBuildParameters>(buildParams);
            checkCtx.SetContextObject<IBuildContent>(content);
            checkCtx.SetContextObject<IDependencyData>(checkDepData);
            checkCtx.SetContextObject<IBundleExplictObjectLayout>(checkLayout);
            var checkTasks = new IBuildTask[]
            {
                new UnityEditor.Build.Pipeline.Tasks.CalculateSceneDependencyData(),
                new UnityEditor.Build.Pipeline.Tasks.CreateBuiltInBundle("UnityBuiltInShaders"),
            };
            Assert.AreEqual(ReturnCode.Success, BuildTasksRunner.Run(checkTasks, checkCtx));
            var sceneG = new GUID(AssetDatabase.AssetPathToGUID(scenePath));
            Assert.IsTrue(checkDepData.SceneInfo.TryGetValue(sceneG, out var sceneDepInfo));
            bool foundLocalTexInSceneInfo = false;
            bool foundBuiltinInSceneInfo = false;
            var localTexG = new GUID(localTexGuid);
            for (int i = 0; i < sceneDepInfo.referencedObjects.Count; i++)
            {
                var r = sceneDepInfo.referencedObjects[i];
                if (r.guid == localTexG) foundLocalTexInSceneInfo = true;
                if (string.Equals(r.filePath, UnityEditor.Build.Utilities.CommonStrings.UnityBuiltInExtraPath, StringComparison.OrdinalIgnoreCase))
                    foundBuiltinInSceneInfo = true;
            }
            Assert.IsTrue(foundLocalTexInSceneInfo, "SceneInfo.referencedObjects must include 2-hop unbundled SceneLocalTex.");
            Assert.IsTrue(foundBuiltinInSceneInfo, "SceneInfo.referencedObjects must include 2-hop built-in shader from SceneLocalMat.");
            Assert.Greater(checkLayout.ExplicitObjectLocation.Count, 0,
                "CreateBuiltInBundle must collect the built-in shader referenced 2-hop by the scene.");

            ReturnCode rc = ContentPipeline.BuildAssetBundles(buildParams, content, out IBundleBuildResults results);
            Assert.GreaterOrEqual((int)rc, (int)ReturnCode.Success, $"SBP BuildAssetBundles failed: {rc}");
            Assert.IsTrue(results.BundleInfos.TryGetValue("prefab_bundle.bundle", out var prefabInfo));
            Assert.IsTrue(results.BundleInfos.TryGetValue("scene_bundle.bundle", out var sceneInfo));

            long prefabSize = new FileInfo(prefabInfo.FileName).Length;
            long sceneSize = new FileInfo(sceneInfo.FileName).Length;
            Assert.Greater(prefabSize, 100 * 1024, $"Expected prefab_bundle to hold 512x512 implicit texture, got {prefabSize} B.");
            Assert.Greater(sceneSize, 20 * 1024,
                $"Positive control failed: scene_bundle ({sceneSize} B) must still pack its 2-hop local unbundled SceneLocalMat -> SceneLocalTex.");
            Assert.Less(sceneSize, prefabSize / 2,
                $"scene_bundle ({sceneSize} B) must NOT duplicate prefab_bundle's ({prefabSize} B) 512x512 implicit texture.");
            Assert.IsNotNull(sceneInfo.Dependencies);
            Assert.Contains("prefab_bundle.bundle", sceneInfo.Dependencies,
                "scene_bundle must declare a dependency on prefab_bundle.");

            var sceneAb = AssetBundle.LoadFromFile(sceneInfo.FileName);
            Assert.IsNotNull(sceneAb, "Failed to load built scene AssetBundle.");
            try
            {
                Assert.IsTrue(sceneAb.isStreamedSceneAssetBundle, "Expected streamed scene AssetBundle.");
                string[] scenePaths = sceneAb.GetAllScenePaths();
                Assert.IsNotNull(scenePaths);
                Assert.AreEqual(1, scenePaths.Length, "Expected 1 scene path in scene bundle.");
            }
            finally
            {
                sceneAb.Unload(true);
            }
        }

        private string CreateMinimalSceneAsset(string scenePath, string explicitGuid = null)
        {
            string sceneGuid = string.IsNullOrEmpty(explicitGuid) ? Guid.NewGuid().ToString("N") : explicitGuid;
            string sceneYaml =
                "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n" +
                "--- !u!1 &100001\nGameObject:\n" +
                "  m_ObjectHideFlags: 0\n" +
                "  m_Component:\n" +
                "  - component: {fileID: 400001}\n" +
                "  m_Name: NamingModeRoot\n" +
                "  m_IsActive: 1\n" +
                "--- !u!4 &400001\nTransform:\n" +
                "  m_GameObject: {fileID: 100001}\n" +
                "  m_LocalRotation: {x: 0, y: 0, z: 0, w: 1}\n" +
                "  m_LocalPosition: {x: 0, y: 0, z: 0}\n" +
                "  m_LocalScale: {x: 1, y: 1, z: 1}\n" +
                "  m_Children: []\n";
            File.WriteAllText(scenePath, sceneYaml);
            File.WriteAllText(scenePath + ".meta",
                $"fileFormatVersion: 2\nguid: {sceneGuid}\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n");
            m_CreatedAssetPaths.Add(scenePath);
            AssetDatabase.Refresh();
            AssetDatabase.ImportAsset(scenePath, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.AssetPathToGUID(scenePath);
        }

        private string CreateColoredMaterialAsset(string matPath, string matName, Color color, string explicitGuid = null)
        {
            var shader = Shader.Find("Unlit/Color") ?? Shader.Find("Standard");
            var mat = new Material(shader) { name = matName, color = color };
            AssetDatabase.CreateAsset(mat, matPath);
            m_CreatedAssetPaths.Add(matPath);
            if (!string.IsNullOrEmpty(explicitGuid))
            {
                string metaPath = matPath + ".meta";
                if (File.Exists(metaPath))
                {
                    string meta = File.ReadAllText(metaPath);
                    string oldGuid = AssetDatabase.AssetPathToGUID(matPath);
                    if (!string.IsNullOrEmpty(oldGuid))
                    {
                        File.WriteAllText(metaPath, meta.Replace("guid: " + oldGuid, "guid: " + explicitGuid));
                        AssetDatabase.Refresh();
                        AssetDatabase.ImportAsset(matPath, ImportAssetOptions.ForceUpdate);
                    }
                }
            }
            return AssetDatabase.AssetPathToGUID(matPath);
        }

        [Test]
        public void InternalIdNamingMode_Guid_PacksAndLoadsSceneAndRegularAssetByGuid()
        {
            string dir = m_TempFolder + "/NamingModeGuid";
            AssetDatabase.CreateFolder(m_TempFolder, "NamingModeGuid");

            string scenePath = dir + "/LevelAlpha.unity";
            string sceneGuid = CreateMinimalSceneAsset(scenePath);
            string matPath = dir + "/HeroMat.mat";
            string matGuid = CreateColoredMaterialAsset(matPath, "HeroMat", new Color(0.2f, 0.8f, 0.4f, 1f));

            m_Settings = ScriptableObject.CreateInstance<AddressableAssetSettings>();
            m_PackedBuilder = ScriptableObject.CreateInstance<BuildScriptPackedMode>();
            m_PackedPlayModeBuilder = ScriptableObject.CreateInstance<BuildScriptPackedPlayMode>();
            m_Settings.DataBuilders.Add(m_PackedBuilder);
            m_Settings.DataBuilders.Add(m_PackedPlayModeBuilder);
            m_Settings.ActivePlayerDataBuilderIndex = 0;
            m_Settings.ActivePlayModeDataBuilderIndex = 1;

            var group = m_Settings.CreateGroup("GuidNamedGroup", setAsDefaultGroup: true, readOnly: false, postEvent: false, schemasToCopy: null);
            var schema = group.AddSchema<BundledAssetGroupSchema>(false);
            schema.BundleMode = BundledAssetGroupSchema.BundlePackingMode.PackTogether;
            schema.InternalIdNamingMode = BundledAssetGroupSchema.AssetNamingMode.GUID;

            var sceneEntry = m_Settings.CreateOrMoveEntry(sceneGuid, group, readOnly: false, postEvent: false);
            sceneEntry.SetAddress("levels/alpha", false);
            var matEntry = m_Settings.CreateOrMoveEntry(matGuid, group, readOnly: false, postEvent: false);
            matEntry.SetAddress("mats/hero", false);

            AddressableAssetSettingsDefaultObject.Settings = m_Settings;
            AddressableAssetSettings.BuildPlayerContent(out AddressablesPlayerBuildResult buildResult);
            Assert.IsTrue(string.IsNullOrEmpty(buildResult.Error), $"BuildPlayerContent failed: {buildResult.Error}");

            // 1. Verify built AssetBundle internal names / scene paths use GUIDs
            string sceneBundlePath = null;
            string assetBundlePath = null;
            for (int i = 0; i < buildResult.AssetBundleBuildResults.Count; i++)
            {
                var br = buildResult.AssetBundleBuildResults[i];
                if (br.InternalBundleName.Contains("_scenes"))
                    sceneBundlePath = br.FilePath;
                else if (br.InternalBundleName.Contains("_assets"))
                    assetBundlePath = br.FilePath;
            }
            Assert.IsNotNull(sceneBundlePath, "Expected scene bundle in build output.");
            Assert.IsNotNull(assetBundlePath, "Expected regular asset bundle in build output.");

            var sceneAb = AssetBundle.LoadFromFile(sceneBundlePath);
            Assert.IsNotNull(sceneAb);
            try
            {
                string[] scenePaths = sceneAb.GetAllScenePaths();
                Assert.AreEqual(1, scenePaths.Length);
                Assert.AreEqual(sceneGuid, scenePaths[0],
                    $"Scene bundle must expose GUID '{sceneGuid}' as scene path under AssetNamingMode.GUID, not '{scenePaths[0]}'.");
            }
            finally
            {
                sceneAb.Unload(true);
            }

            // 2. Verify catalog InternalIds match GUIDs
            string catalogPath = Path.Combine(Addressables.BuildPath, "catalog.bin");
            Assert.IsTrue(File.Exists(catalogPath), $"Catalog missing at {catalogPath}");
            var catalog = ContentCatalogData.DeserializeFromByteArray(File.ReadAllBytes(catalogPath));
            var locator = catalog.CreateLocator();

            Assert.IsTrue(locator.Locate("levels/alpha", typeof(SceneInstance), out var sceneLocs) && sceneLocs.Count > 0);
            Assert.AreEqual(sceneGuid, sceneLocs[0].InternalId,
                $"Scene catalog InternalId must equal scene GUID '{sceneGuid}'.");

            Assert.IsTrue(locator.Locate("mats/hero", typeof(Material), out var matLocs) && matLocs.Count > 0);
            Assert.AreEqual(matGuid, matLocs[0].InternalId,
                $"Material catalog InternalId must equal asset GUID '{matGuid}'.");

            // 3. Verify runtime Addressables loads BOTH the GUID-named Material and GUID-named Scene
            var initOp = Addressables.InitializeAsync();
            initOp.WaitForCompletion();
            Assert.AreEqual(AsyncOperationStatus.Succeeded, initOp.Status);

            var matOp = Addressables.LoadAssetAsync<Material>("mats/hero");
            var loadedMat = matOp.WaitForCompletion();
            Assert.AreEqual(AsyncOperationStatus.Succeeded, matOp.Status, $"LoadAssetAsync failed: {matOp.OperationException}");
            Assert.IsNotNull(loadedMat);
            Assert.AreEqual("HeroMat", loadedMat.name);
            Addressables.Release(matOp);

            var sceneOp = Addressables.LoadSceneAsync("levels/alpha", UnityEngine.SceneManagement.LoadSceneMode.Additive, activateOnLoad: true);
            var loadedSceneInst = sceneOp.WaitForCompletion();
            Assert.AreEqual(AsyncOperationStatus.Succeeded, sceneOp.Status, $"LoadSceneAsync failed: {sceneOp.OperationException}");
            try
            {
                Assert.IsTrue(loadedSceneInst.Scene.IsValid(), "Loaded GUID-named scene must be valid.");
                Assert.AreEqual(sceneGuid, loadedSceneInst.Scene.name,
                    $"Loaded scene.name must equal GUID '{sceneGuid}' under AssetNamingMode.GUID, not '{loadedSceneInst.Scene.name}'.");
            }
            finally
            {
                var unloadOp = Addressables.UnloadSceneAsync(sceneOp);
                unloadOp.WaitForCompletion();
            }
        }

        [Test]
        public void InternalIdNamingMode_AllModesAndCollisionControls_RespectSchemaAndIsBundled()
        {
            string dir = m_TempFolder + "/NamingModeAll";
            string subA = dir + "/SubA";
            string subB = dir + "/SubB";
            AssetDatabase.CreateFolder(m_TempFolder, "NamingModeAll");
            AssetDatabase.CreateFolder(dir, "SubA");
            AssetDatabase.CreateFolder(dir, "SubB");

            string fullPathMat = dir + "/FullPathMat.mat";
            string fullPathGuid = CreateColoredMaterialAsset(fullPathMat, "FullPathMat", Color.red);

            // Same filename in two different folders to exercise Filename collision disambiguation
            string dupA = subA + "/SharedName.mat";
            string dupAGuid = CreateColoredMaterialAsset(dupA, "SharedA", Color.green);
            string dupB = subB + "/SharedName.mat";
            string dupBGuid = CreateColoredMaterialAsset(dupB, "SharedB", Color.blue);

            // Two scenes with a shared 4-char GUID prefix in PackSeparately to exercise cross-bundle Dynamic disambiguation
            string dynScene1Path = subA + "/DynScene1.unity";
            string dynScene1Guid = CreateMinimalSceneAsset(dynScene1Path, "dead1111000000000000000000000001");
            string dynScene2Path = subB + "/DynScene2.unity";
            string dynScene2Guid = CreateMinimalSceneAsset(dynScene2Path, "dead2222000000000000000000000002");

            m_Settings = ScriptableObject.CreateInstance<AddressableAssetSettings>();
            m_PackedBuilder = ScriptableObject.CreateInstance<BuildScriptPackedMode>();
            m_PackedPlayModeBuilder = ScriptableObject.CreateInstance<BuildScriptPackedPlayMode>();
            m_Settings.DataBuilders.Add(m_PackedBuilder);
            m_Settings.DataBuilders.Add(m_PackedPlayModeBuilder);
            m_Settings.ActivePlayerDataBuilderIndex = 0;
            m_Settings.ActivePlayModeDataBuilderIndex = 1;

            var fullGroup = m_Settings.CreateGroup("FullPathGroup", setAsDefaultGroup: true, readOnly: false, postEvent: false, schemasToCopy: null);
            var fullSchema = fullGroup.AddSchema<BundledAssetGroupSchema>(false);
            fullSchema.InternalIdNamingMode = BundledAssetGroupSchema.AssetNamingMode.FullPath;
            var fullEntry = m_Settings.CreateOrMoveEntry(fullPathGuid, fullGroup, false, false);
            fullEntry.SetAddress("full/mat", false);

            var fileGroup = m_Settings.CreateGroup("FilenameGroup", setAsDefaultGroup: false, readOnly: false, postEvent: false, schemasToCopy: null);
            var fileSchema = fileGroup.AddSchema<BundledAssetGroupSchema>(false);
            fileSchema.BundleMode = BundledAssetGroupSchema.BundlePackingMode.PackTogether;
            fileSchema.InternalIdNamingMode = BundledAssetGroupSchema.AssetNamingMode.Filename;
            var dupAEntry = m_Settings.CreateOrMoveEntry(dupAGuid, fileGroup, false, false);
            dupAEntry.SetAddress("file/a", false);
            var dupBEntry = m_Settings.CreateOrMoveEntry(dupBGuid, fileGroup, false, false);
            dupBEntry.SetAddress("file/b", false);

            var dynGroup = m_Settings.CreateGroup("DynamicSceneGroup", setAsDefaultGroup: false, readOnly: false, postEvent: false, schemasToCopy: null);
            var dynSchema = dynGroup.AddSchema<BundledAssetGroupSchema>(false);
            dynSchema.BundleMode = BundledAssetGroupSchema.BundlePackingMode.PackSeparately;
            dynSchema.InternalIdNamingMode = BundledAssetGroupSchema.AssetNamingMode.Dynamic;
            var dyn1Entry = m_Settings.CreateOrMoveEntry(dynScene1Guid, dynGroup, false, false);
            dyn1Entry.SetAddress("dyn/s1", false);
            var dyn2Entry = m_Settings.CreateOrMoveEntry(dynScene2Guid, dynGroup, false, false);
            dyn2Entry.SetAddress("dyn/s2", false);

            // Control: isBundled == false (Fast Mode / AssetDatabase) MUST still return AssetPath regardless of schema mode
            Assert.AreEqual(dynScene1Path, dyn1Entry.GetAssetLoadPath(isBundled: false),
                "Unbundled (AssetDatabase) load path must always return AssetPath even when schema uses Dynamic/GUID.");

            AddressableAssetSettingsDefaultObject.Settings = m_Settings;
            AddressableAssetSettings.BuildPlayerContent(out AddressablesPlayerBuildResult buildResult);
            Assert.IsTrue(string.IsNullOrEmpty(buildResult.Error), $"BuildPlayerContent failed: {buildResult.Error}");

            string catalogPath = Path.Combine(Addressables.BuildPath, "catalog.bin");
            var catalog = ContentCatalogData.DeserializeFromByteArray(File.ReadAllBytes(catalogPath));
            var locator = catalog.CreateLocator();

            // 1. FullPath
            Assert.IsTrue(locator.Locate("full/mat", typeof(Material), out var fullLocs) && fullLocs.Count > 0);
            Assert.AreEqual(fullPathMat, fullLocs[0].InternalId);

            // 2. Filename + collision disambiguation
            Assert.IsTrue(locator.Locate("file/a", typeof(Material), out var fileALocs) && fileALocs.Count > 0);
            Assert.IsTrue(locator.Locate("file/b", typeof(Material), out var fileBLocs) && fileBLocs.Count > 0);
            Assert.AreEqual("SharedName.mat", fileALocs[0].InternalId);
            Assert.AreNotEqual(fileALocs[0].InternalId, fileBLocs[0].InternalId,
                "Colliding Filename entries in the same bundle must be disambiguated.");

            // 3. Dynamic across PackSeparately scene bundles
            Assert.IsTrue(locator.Locate("dyn/s1", typeof(SceneInstance), out var dyn1Locs) && dyn1Locs.Count > 0);
            Assert.IsTrue(locator.Locate("dyn/s2", typeof(SceneInstance), out var dyn2Locs) && dyn2Locs.Count > 0);
            Assert.AreEqual("d", dyn1Locs[0].InternalId, "First Dynamic scene should get shortest 1-char GUID prefix.");
            Assert.AreEqual("de", dyn2Locs[0].InternalId, "Second Dynamic scene with shared prefix should get shortest non-colliding prefix.");
            Assert.AreNotEqual(dyn1Locs[0].InternalId, dyn2Locs[0].InternalId);

            // Verify runtime loading of both colliding Filename materials (proves bundle container == catalog InternalId)
            var initOp = Addressables.InitializeAsync();
            initOp.WaitForCompletion();
            Assert.AreEqual(AsyncOperationStatus.Succeeded, initOp.Status);

            var opA = Addressables.LoadAssetAsync<Material>("file/a");
            var loadedA = opA.WaitForCompletion();
            Assert.AreEqual(AsyncOperationStatus.Succeeded, opA.Status, $"LoadAssetAsync(file/a) failed: {opA.OperationException}");
            Assert.IsNotNull(loadedA);
            Assert.AreEqual("SharedName", loadedA.name);
            Assert.AreEqual(1f, loadedA.color.g, 0.02f);
            Assert.Less(loadedA.color.b, 0.05f);

            var opB = Addressables.LoadAssetAsync<Material>("file/b");
            var loadedB = opB.WaitForCompletion();
            Assert.AreEqual(AsyncOperationStatus.Succeeded, opB.Status, $"LoadAssetAsync(file/b) failed: {opB.OperationException}");
            Assert.IsNotNull(loadedB);
            Assert.AreEqual("SharedName", loadedB.name);
            Assert.AreEqual(1f, loadedB.color.b, 0.02f);
            Assert.Less(loadedB.color.g, 0.05f);

            Addressables.Release(opA);
            Addressables.Release(opB);

            // Also verify both Dynamic PackSeparately scenes load cleanly from their bundles with distinct short names
            var dynSceneOp1 = Addressables.LoadSceneAsync("dyn/s1", UnityEngine.SceneManagement.LoadSceneMode.Additive, activateOnLoad: true);
            var dynInst1 = dynSceneOp1.WaitForCompletion();
            Assert.AreEqual(AsyncOperationStatus.Succeeded, dynSceneOp1.Status, $"LoadSceneAsync(dyn/s1) failed: {dynSceneOp1.OperationException}");
            var dynSceneOp2 = Addressables.LoadSceneAsync("dyn/s2", UnityEngine.SceneManagement.LoadSceneMode.Additive, activateOnLoad: true);
            var dynInst2 = dynSceneOp2.WaitForCompletion();
            Assert.AreEqual(AsyncOperationStatus.Succeeded, dynSceneOp2.Status, $"LoadSceneAsync(dyn/s2) failed: {dynSceneOp2.OperationException}");
            try
            {
                Assert.AreEqual("d", dynInst1.Scene.name);
                Assert.AreEqual("de", dynInst2.Scene.name);
            }
            finally
            {
                Addressables.UnloadSceneAsync(dynSceneOp2).WaitForCompletion();
                Addressables.UnloadSceneAsync(dynSceneOp1).WaitForCompletion();
            }

            // Verify GenerateLocationListsTask also honors per-bundle / shared-scene disambiguation
            var taskInput = new GenerateLocationListsTask.Input
            {
                AddressableAssetEntries = new List<AddressableAssetEntry> { dupAEntry, dupBEntry, dyn1Entry, dyn2Entry },
                Settings = m_Settings,
                Target = EditorUserBuildSettings.activeBuildTarget
            };
            dupAEntry.BundleFileId = "file_bundle";
            dupBEntry.BundleFileId = "file_bundle";
            dyn1Entry.BundleFileId = "dyn_s1_bundle";
            dyn2Entry.BundleFileId = "dyn_s2_bundle";
            var taskOut = GenerateLocationListsTask.ProcessInput(taskInput);
            Assert.AreEqual(4, taskOut.Locations.Count);
            Assert.AreEqual("SharedName.mat", taskOut.Locations[0].InternalId);
            Assert.AreNotEqual(taskOut.Locations[0].InternalId, taskOut.Locations[1].InternalId);
            Assert.AreEqual("d", taskOut.Locations[2].InternalId);
            Assert.AreEqual("de", taskOut.Locations[3].InternalId);
        }

        private string CreateSpriteTgaAsset(string tgaPath, byte r, byte g, byte b)
        {
            byte[] tga = new byte[18 + 16 * 16 * 4];
            tga[2] = 2; // uncompressed true-color
            tga[12] = 16; // width
            tga[14] = 16; // height
            tga[16] = 32; // 32-bit BGRA
            tga[17] = 0x28;
            for (int i = 0; i < 16 * 16; i++)
            {
                int o = 18 + i * 4;
                tga[o + 0] = b;
                tga[o + 1] = g;
                tga[o + 2] = r;
                tga[o + 3] = 255;
            }
            string guid = Guid.NewGuid().ToString("N");
            File.WriteAllBytes(tgaPath, tga);
            File.WriteAllText(tgaPath + ".meta",
                "fileFormatVersion: 2\n" +
                $"guid: {guid}\n" +
                "TextureImporter:\n" +
                "  serializedVersion: 13\n" +
                "  textureType: 8\n" +
                "  textureShape: 1\n" +
                "  spriteMode: 1\n" +
                "  spriteMeshType: 0\n" +
                "  spritePixelsToUnits: 100\n" +
                "  mipmaps:\n" +
                "    enableMipMap: 0\n" +
                "    sRGBTexture: 1\n" +
                "  nPOTScale: 0\n" +
                "  isReadable: 1\n");
            m_CreatedAssetPaths.Add(tgaPath);
            AssetDatabase.Refresh();
            AssetDatabase.ImportAsset(tgaPath, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.AssetPathToGUID(tgaPath);
        }

        [Test]
        public void PackedSpriteAtlasV2_SubObjectSpriteAndArrayLoads_ResolveWithoutProviderException()
        {
            string dir = m_TempFolder + "/AtlasSubSprites";
            AssetDatabase.CreateFolder(m_TempFolder, "AtlasSubSprites");

            string iconAPath = dir + "/IconA.tga";
            string iconBPath = dir + "/IconB.tga";
            string iconAGuid = CreateSpriteTgaAsset(iconAPath, 240, 40, 40);
            string iconBGuid = CreateSpriteTgaAsset(iconBPath, 40, 220, 80);

            string atlasPath = dir + "/CommonIcons.spriteatlasv2";
            string atlasGuid = Guid.NewGuid().ToString("N");
            File.WriteAllText(atlasPath,
                "%YAML 1.1\n" +
                "%TAG !u! tag:unity3d.com,2011:\n" +
                "--- !u!612988286 &1\n" +
                "SpriteAtlasAsset:\n" +
                "  m_Name: \n" +
                "  serializedVersion: 2\n" +
                "  m_ImporterData:\n" +
                "    packables:\n" +
                $"    - {{fileID: 2800000, guid: {iconAGuid}, type: 3}}\n" +
                $"    - {{fileID: 2800000, guid: {iconBGuid}, type: 3}}\n" +
                "  m_IsVariant: 0\n");
            File.WriteAllText(atlasPath + ".meta",
                "fileFormatVersion: 2\n" +
                $"guid: {atlasGuid}\n" +
                "SpriteAtlasImporter:\n" +
                "  textureSettings:\n" +
                "    serializedVersion: 2\n" +
                "    maxTextureSize: 512\n" +
                "    textureCompression: 0\n" +
                "    filterMode: 1\n" +
                "    generateMipMaps: 0\n" +
                "    readable: 1\n" +
                "    sRGB: 1\n" +
                "  packingSettings:\n" +
                "    padding: 4\n" +
                "    enableRotation: 0\n" +
                "    enableTightPacking: 0\n" +
                "  bindAsDefault: 1\n");
            m_CreatedAssetPaths.Add(atlasPath);
            AssetDatabase.Refresh();
            AssetDatabase.ImportAsset(atlasPath, ImportAssetOptions.ForceUpdate);

            m_Settings = ScriptableObject.CreateInstance<AddressableAssetSettings>();
            m_PackedBuilder = ScriptableObject.CreateInstance<BuildScriptPackedMode>();
            m_PackedPlayModeBuilder = ScriptableObject.CreateInstance<BuildScriptPackedPlayMode>();
            m_Settings.DataBuilders.Add(m_PackedBuilder);
            m_Settings.DataBuilders.Add(m_PackedPlayModeBuilder);
            m_Settings.ActivePlayerDataBuilderIndex = 0;
            m_Settings.ActivePlayModeDataBuilderIndex = 1;

            var group = m_Settings.CreateGroup("AtlasGroup", setAsDefaultGroup: true, readOnly: false, postEvent: false, schemasToCopy: null);
            var schema = group.AddSchema<BundledAssetGroupSchema>(false);
            schema.BundleMode = BundledAssetGroupSchema.BundlePackingMode.PackTogether;
            schema.InternalIdNamingMode = BundledAssetGroupSchema.AssetNamingMode.GUID;

            var entry = m_Settings.CreateOrMoveEntry(atlasGuid, group, readOnly: false, postEvent: false);
            entry.SetAddress("atlases/common", false);

            // Control: a standalone Sprite-imported Texture2D must still locate typeof(Sprite) on its bare key.
            var spriteTexEntry = m_Settings.CreateOrMoveEntry(iconAGuid, group, readOnly: false, postEvent: false);
            spriteTexEntry.SetAddress("sprites/icon_a", false);

            AddressableAssetSettingsDefaultObject.Settings = m_Settings;
            AddressableAssetSettings.BuildPlayerContent(out AddressablesPlayerBuildResult buildResult);
            Assert.IsTrue(string.IsNullOrEmpty(buildResult.Error), $"BuildPlayerContent failed: {buildResult.Error}");

            string catalogPath = Path.Combine(Addressables.BuildPath, "catalog.bin");
            Assert.IsTrue(File.Exists(catalogPath), $"Catalog missing at {catalogPath}");
            var catalog = ContentCatalogData.DeserializeFromByteArray(File.ReadAllBytes(catalogPath));
            var locator = catalog.CreateLocator();

            // Bare SpriteAtlas keys must expose SpriteAtlas and Sprite[] ONLY (never UnityEngine.Sprite),
            // matching Unity's packed catalog so callers probing Locate(bareKey, typeof(Sprite)) before
            // falling back to atlased sub-object loading do not receive a bare SpriteAtlas location that
            // throws ProviderException.
            Assert.IsFalse(locator.Locate(atlasGuid, typeof(Sprite), out var bareGuidSpriteLocs),
                $"Bare SpriteAtlas GUID must not locate typeof(Sprite); got {bareGuidSpriteLocs?.Count ?? 0} location(s).");
            Assert.IsFalse(locator.Locate("atlases/common", typeof(Sprite), out var bareAddrSpriteLocs),
                $"Bare SpriteAtlas address must not locate typeof(Sprite); got {bareAddrSpriteLocs?.Count ?? 0} location(s).");
            Assert.IsTrue(locator.Locate(atlasGuid, typeof(UnityEngine.U2D.SpriteAtlas), out var bareAtlasLocs));
            Assert.AreEqual(1, bareAtlasLocs.Count);
            Assert.IsTrue(locator.Locate(atlasGuid, typeof(Sprite[]), out var bareSpriteArrayLocs));
            Assert.AreEqual(1, bareSpriteArrayLocs.Count);

            // Control: standalone Sprite-imported Texture2D still locates typeof(Sprite) on its bare key.
            Assert.IsTrue(locator.Locate(iconAGuid, typeof(Sprite), out var standaloneSpriteLocs),
                "Standalone Sprite-imported Texture2D must still locate typeof(Sprite) on its bare GUID.");
            Assert.AreEqual(1, standaloneSpriteLocs.Count);

            // Sub-object Locate(key[sub], typeof(Sprite)) synthesizes and deduplicates to a single location.
            Assert.IsTrue(locator.Locate($"{atlasGuid}[IconA]", typeof(Sprite), out var subByGuidLocs));
            Assert.AreEqual(1, subByGuidLocs.Count, "Sub-object Locate by GUID[sub] must return 1 deduplicated location.");
            Assert.AreEqual($"{atlasGuid}[IconA]", subByGuidLocs[0].InternalId);

            Assert.IsTrue(locator.Locate("atlases/common[IconB]", typeof(Sprite), out var subByAddrLocs));
            Assert.AreEqual(1, subByAddrLocs.Count, "Sub-object Locate by address[sub] must return 1 deduplicated location.");

            var initOp = Addressables.InitializeAsync();
            initOp.WaitForCompletion();
            Assert.AreEqual(AsyncOperationStatus.Succeeded, initOp.Status);

            var bareSpriteLocOp = Addressables.LoadResourceLocationsAsync(atlasGuid, typeof(Sprite));
            var bareSpriteRuntimeLocs = bareSpriteLocOp.WaitForCompletion();
            Assert.AreEqual(AsyncOperationStatus.Succeeded, bareSpriteLocOp.Status);
            Assert.AreEqual(0, bareSpriteRuntimeLocs?.Count ?? 0,
                "Runtime LoadResourceLocationsAsync(bareAtlasGuid, typeof(Sprite)) must return 0 locations.");
            Addressables.Release(bareSpriteLocOp);

            var atlasOp = Addressables.LoadAssetAsync<UnityEngine.U2D.SpriteAtlas>(atlasGuid);
            var atlas = atlasOp.WaitForCompletion();
            Assert.AreEqual(AsyncOperationStatus.Succeeded, atlasOp.Status, $"LoadAssetAsync<SpriteAtlas> failed: {atlasOp.OperationException}");
            Assert.IsNotNull(atlas, "Loaded SpriteAtlas was null.");
            Assert.AreEqual(2, atlas.spriteCount, $"Unexpected SpriteAtlas.spriteCount={atlas.spriteCount}, name={atlas.name}");

            var spriteAOp = Addressables.LoadAssetAsync<Sprite>($"{atlasGuid}[IconA]");
            var spriteA = spriteAOp.WaitForCompletion();
            Assert.AreEqual(AsyncOperationStatus.Succeeded, spriteAOp.Status, $"LoadAssetAsync<Sprite>(guid[IconA]) failed: {spriteAOp.OperationException}");
            Assert.IsNotNull(spriteA);
            Assert.IsNotNull(spriteA.texture, "Loaded atlased sprite must have a bound atlas page texture.");
            Assert.AreEqual(16f, spriteA.rect.width, 0.5f);
            Assert.AreEqual(16f, spriteA.rect.height, 0.5f);

            var spriteBOp = Addressables.LoadAssetAsync<Sprite>("atlases/common[IconB]");
            var spriteB = spriteBOp.WaitForCompletion();
            Assert.AreEqual(AsyncOperationStatus.Succeeded, spriteBOp.Status, $"LoadAssetAsync<Sprite>(addr[IconB]) failed: {spriteBOp.OperationException}");
            Assert.IsNotNull(spriteB);
            Assert.IsNotNull(spriteB.texture);

            var atlasRef = new AssetReferenceAtlasedSprite(atlasGuid) { SubObjectName = "IconA" };
            var refOp = atlasRef.LoadAssetAsync<Sprite>();
            var refSprite = refOp.WaitForCompletion();
            Assert.AreEqual(AsyncOperationStatus.Succeeded, refOp.Status, $"AssetReferenceAtlasedSprite failed: {refOp.OperationException}");
            Assert.IsNotNull(refSprite);
            Assert.IsNotNull(refSprite.texture);

            var allSpritesOp = Addressables.LoadAssetAsync<Sprite[]>(atlasGuid);
            var allSprites = allSpritesOp.WaitForCompletion();
            Assert.AreEqual(AsyncOperationStatus.Succeeded, allSpritesOp.Status, $"LoadAssetAsync<Sprite[]>(atlas) failed: {allSpritesOp.OperationException}");
            Assert.IsNotNull(allSprites);
            Assert.AreEqual(2, allSprites.Length);

            // Control: missing sub-sprite name must fail cleanly with ProviderException rather than returning null as success.
            var missingOp = Addressables.LoadAssetAsync<Sprite>($"{atlasGuid}[DoesNotExist]");
            missingOp.WaitForCompletion();
            Assert.AreEqual(AsyncOperationStatus.Failed, missingOp.Status, "Missing sub-sprite must report Failed status.");

            Addressables.Release(missingOp);
            Addressables.Release(allSpritesOp);
            atlasRef.ReleaseAsset();
            Addressables.Release(spriteBOp);
            Addressables.Release(spriteAOp);
            Addressables.Release(atlasOp);
        }
    }
}
