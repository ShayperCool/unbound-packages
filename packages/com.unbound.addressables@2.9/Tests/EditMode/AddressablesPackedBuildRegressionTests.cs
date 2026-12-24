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
    }
}
