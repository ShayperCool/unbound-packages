// Clean-room Unbound Addressables 1.x/2.x compat symbol regression tests (MIT License)
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.AddressableAssets.ResourceLocators;
using UnityEngine.ResourceManagement;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceLocations;
using UnityEngine.ResourceManagement.ResourceProviders;

namespace UnityEngine.AddressableAssets.RegressionTests
{
    public class AddressablesCompat1xSymbolsRegressionTests
    {
        private const string ConfigPath = "Library/AddressablesConfig.dat";
        private string m_SavedConfigBackup;
        private bool m_HadSavedConfig;

        private sealed class RecordingProvider : ResourceProviderBase
        {
            public readonly List<IResourceLocation> ProvidedLocations = new List<IResourceLocation>();
            public override string ProviderId => "RegressionTests.RecordingProvider";

            public override void Provide(ProvideHandle provideHandle)
            {
                ProvidedLocations.Add(provideHandle.Location);
                provideHandle.Complete<object>(provideHandle.Location is DownloadOnlyLocation ? "download_only_ok" : "full_load_ok", true, null);
            }
        }

        [SetUp]
        public void SetUp()
        {
            Addressables.ResetRuntimeInstance();
            m_HadSavedConfig = File.Exists(ConfigPath);
            m_SavedConfigBackup = m_HadSavedConfig ? File.ReadAllText(ConfigPath) : null;
        }

        [TearDown]
        public void TearDown()
        {
            Addressables.ResetRuntimeInstance();
            if (m_HadSavedConfig)
                File.WriteAllText(ConfigPath, m_SavedConfigBackup);
            else if (File.Exists(ConfigPath))
                File.Delete(ConfigPath);
            ProjectConfigData.ReloadFromDisk();
        }

        [Test]
        public void Addressables_Instance_And_AddressablesImpl_m_ResourceLocators_StaySynchronized()
        {
            // Eager initialization check: reflection on m_AddressablesInstance immediately after ResetRuntimeInstance (before accessing Instance) must be non-null
            var instanceField = typeof(Addressables).GetField("m_AddressablesInstance", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(instanceField);
            var eagerFieldVal = instanceField.GetValue(null);
            Assert.IsNotNull(eagerFieldVal, "m_AddressablesInstance must be eagerly initialized before Addressables.Instance is accessed.");

            var inst = Addressables.Instance;
            Assert.IsNotNull(inst);
            Assert.AreSame(eagerFieldVal, inst);
            Assert.AreSame(inst, Addressables.Instance, "Addressables.Instance must return the singleton AddressablesImpl.");
            Assert.AreSame(inst, Addressables.m_AddressablesInstance, "m_AddressablesInstance backing field must match Instance.");
            Assert.AreSame(Addressables.ResourceManager, inst.ResourceManager);

            // Reflection parity check (as accessed by third-party Addressables tools/wrappers)
            var prop = typeof(Addressables).GetProperty("Instance", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(prop);
            Assert.AreSame(inst, prop.GetValue(null));

            var locatorsField = inst.GetType().GetField("m_ResourceLocators", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(locatorsField);
            Assert.AreSame(inst.m_ResourceLocators, locatorsField.GetValue(inst));

            int initialCount = inst.m_ResourceLocators.Count;
            var customLocator = new ResourceLocationMap("compat_test_locator");
            Addressables.AddResourceLocator(customLocator, "hash_v1");

            Assert.AreEqual(initialCount + 1, inst.m_ResourceLocators.Count);
            bool foundInField = false;
            for (int i = 0; i < inst.m_ResourceLocators.Count; i++)
            {
                if (ReferenceEquals(inst.m_ResourceLocators[i].Locator, customLocator))
                {
                    foundInField = true;
                    Assert.AreEqual("hash_v1", inst.m_ResourceLocators[i].LocalHash);
                }
            }
            Assert.IsTrue(foundInField, "Added locator must appear in AddressablesImpl.m_ResourceLocators.");

            // Control: removing locator updates m_ResourceLocators and ResourceLocators
            Addressables.RemoveResourceLocator(customLocator);
            Assert.AreEqual(initialCount, inst.m_ResourceLocators.Count);
            foreach (var loc in Addressables.ResourceLocators)
                Assert.AreNotSame(customLocator, loc);
        }

        [Test]
        public void DownloadOnlyLocation_DelegatesAllProperties_And_IsUsedByDownloadDependenciesAsync()
        {
            var depLoc = new ResourceLocationBase("dep_bundle", "local://dep_bundle.bundle", "RegressionTests.RecordingProvider", typeof(object));
            depLoc.Data = "bundle_opts_payload";
            var wrapped = new DownloadOnlyLocation(depLoc);

            Assert.IsInstanceOf<LocationWrapper>(wrapped);
            Assert.IsInstanceOf<IResourceLocation>(wrapped);
            Assert.AreEqual(depLoc.InternalId, wrapped.InternalId);
            Assert.AreEqual(depLoc.ProviderId, wrapped.ProviderId);
            Assert.AreEqual(depLoc.PrimaryKey, wrapped.PrimaryKey);
            Assert.AreEqual(depLoc.ResourceType, wrapped.ResourceType);
            Assert.AreSame(depLoc.Data, wrapped.Data);
            Assert.AreEqual(depLoc.HasDependencies, wrapped.HasDependencies);
            Assert.AreEqual(depLoc.DependencyHashCode, wrapped.DependencyHashCode);
            Assert.AreEqual(depLoc.Hash(typeof(object)), wrapped.Hash(typeof(object)));
            Assert.Throws<ArgumentNullException>(() => new DownloadOnlyLocation(null));

            // Reflection discovery under UnityEngine.ResourceManagement.ResourceProviders
            var reflectedType = typeof(IResourceLocation).Assembly.GetType("UnityEngine.ResourceManagement.ResourceProviders.DownloadOnlyLocation");
            Assert.AreSame(typeof(DownloadOnlyLocation), reflectedType);

            // End-to-end: DownloadDependenciesAsync wraps dependencies in DownloadOnlyLocation and stays cache-isolated from LoadAssetAsync
            var provider = new RecordingProvider();
            Addressables.ResourceManager.ResourceProviders.Add(provider);

            var mainLoc = new ResourceLocationBase("hero_asset", "local://hero_asset", provider.ProviderId, typeof(object), depLoc);
            var map = new ResourceLocationMap("dl_test_map");
            map.Add("hero_asset", mainLoc);
            Addressables.AddResourceLocator(map);

            var dlHandle = Addressables.DownloadDependenciesAsync("hero_asset", false);
            dlHandle.WaitForCompletion();
            Assert.AreEqual(AsyncOperationStatus.Succeeded, dlHandle.Status);
            Assert.AreEqual(1, provider.ProvidedLocations.Count);
            Assert.IsInstanceOf<DownloadOnlyLocation>(provider.ProvidedLocations[0],
                "DownloadDependenciesAsync must pass dependencies wrapped in DownloadOnlyLocation.");

            // Control: providing the real depLoc while dlHandle is still alive must NOT hit the DownloadOnlyLocation cache entry
            var fullHandle = Addressables.ResourceManager.ProvideResource<object>(depLoc);
            var fullRes = fullHandle.WaitForCompletion();
            Assert.AreEqual(AsyncOperationStatus.Succeeded, fullHandle.Status);
            Assert.AreEqual("full_load_ok", fullRes);
            Assert.AreEqual(2, provider.ProvidedLocations.Count);
            Assert.IsNotInstanceOf<DownloadOnlyLocation>(provider.ProvidedLocations[1]);

            Addressables.Release(fullHandle);
            Addressables.Release(dlHandle);
        }

        [Test]
        public void AssetReference_And_AssetReferenceT_SubObjectType_ResolvesOrReturnsNull()
        {
            var subTypeField = typeof(AssetReference).GetField("m_SubObjectType", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(subTypeField);

            var ar = new AssetReference("0123456789abcdef0123456789abcdef");
            Assert.IsNull(ar.SubObjectType, "Empty AssetReference must return null SubObjectType.");

            // Type set without SubObjectName still returns null (matches Unity 6000.0.71f1)
            subTypeField.SetValue(ar, typeof(Sprite).AssemblyQualifiedName);
            Assert.IsNull(ar.SubObjectType, "SubObjectType must be null when SubObjectName is empty.");

            // Setting SubObjectName activates SubObjectType resolution
            ar.SubObjectName = "HeroIcon";
            Assert.AreEqual(typeof(Sprite), ar.SubObjectType);

            // Unknown or malformed type name safely returns null without throwing
            subTypeField.SetValue(ar, "NonExistent.MissingType, MissingAssembly");
            Assert.IsNull(ar.SubObjectType);
            subTypeField.SetValue(ar, "Invalid[Type");
            Assert.IsNull(ar.SubObjectType);

            // AssetReferenceT<T> inherits SubObjectType and resolves when set via SetEditorSubObject
            var art = new AssetReferenceT<Sprite>("0123456789abcdef0123456789abcdef");
            Assert.IsNull(art.SubObjectType);
            var tex = new Texture2D(4, 4);
            var sprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
            sprite.name = "AtlasFrame0";
            try
            {
                Assert.IsTrue(art.SetEditorSubObject(sprite));
                Assert.AreEqual("AtlasFrame0", art.SubObjectName);
                Assert.AreEqual(typeof(Sprite), art.SubObjectType);

                // Control: clearing sub-object resets SubObjectType to null
                Assert.IsTrue(art.SetEditorSubObject(null));
                Assert.IsNull(art.SubObjectType);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(sprite);
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }

        [Test]
        public void ProjectConfigData_PostProfilerEvents_And_BuildReportPaths_PersistAcrossReload()
        {
            if (File.Exists(ConfigPath))
                File.Delete(ConfigPath);
            ProjectConfigData.ReloadFromDisk();

            // Verify Unity 6000.0.71f1 defaults
            Assert.IsFalse(ProjectConfigData.PostProfilerEvents);
            Assert.AreEqual(10485760L, ProjectConfigData.LocalLoadSpeed);
            Assert.AreEqual(1048576L, ProjectConfigData.RemoteLoadSpeed);
            Assert.IsTrue(ProjectConfigData.HierarchicalSearch);
            Assert.IsTrue(ProjectConfigData.ShowSubObjectsInGroupView);
            Assert.AreEqual(ProjectConfigData.ReportFileFormat.JSON, ProjectConfigData.BuildLayoutReportFileFormat);

            // Mutate PostProfilerEvents and build reports, then force full reload from disk
            ProjectConfigData.PostProfilerEvents = true;
            ProjectConfigData.ShowSubObjectsInGroupView = false;
            ProjectConfigData.AddBuildReportFilePath("Library/com.unity.addressables/BuildReports/r1.json");
            ProjectConfigData.AddBuildReportFilePath("Library/com.unity.addressables/BuildReports/r2.json");
            ProjectConfigData.AddBuildReportFilePath("Library/com.unity.addressables/BuildReports/r1.json"); // dedup
            Assert.AreEqual(2, ProjectConfigData.BuildReportFilePaths.Count);
            Assert.IsTrue(File.Exists(ConfigPath), "ProjectConfigData mutations must persist to Library/AddressablesConfig.dat.");

            ProjectConfigData.ReloadFromDisk();
            Assert.IsTrue(ProjectConfigData.PostProfilerEvents, "PostProfilerEvents=true must survive disk reload.");
            Assert.IsFalse(ProjectConfigData.ShowSubObjectsInGroupView, "ShowSubObjectsInGroupView=false must survive disk reload.");
            Assert.AreEqual(2, ProjectConfigData.BuildReportFilePaths.Count);
            Assert.AreEqual("Library/com.unity.addressables/BuildReports/r1.json", ProjectConfigData.BuildReportFilePaths[0]);

            // Control: toggle back to false and remove/clear reports
            ProjectConfigData.PostProfilerEvents = false;
            ProjectConfigData.RemoveBuildReportFilePath("Library/com.unity.addressables/BuildReports/r1.json");
            Assert.AreEqual(1, ProjectConfigData.BuildReportFilePaths.Count);
            ProjectConfigData.RemoveBuildReportFilePathAtIndex(0);
            Assert.AreEqual(0, ProjectConfigData.BuildReportFilePaths.Count);

            ProjectConfigData.AddBuildReportFilePath("Library/com.unity.addressables/BuildReports/r3.json");
            ProjectConfigData.ClearBuildReportFilePaths();
            ProjectConfigData.ReloadFromDisk();
            Assert.IsFalse(ProjectConfigData.PostProfilerEvents);
            Assert.AreEqual(0, ProjectConfigData.BuildReportFilePaths.Count);
        }

        private sealed class DeferredOperation : AsyncOperationBase<string>
        {
            public void CompleteNow(string value) => Complete(value, true, (string)null);
            protected override void Execute() { }
        }

        [Test]
        public void AddressablesImpl_ShouldChainRequest_And_ChainOperation_MatchUnity6000Contract()
        {
            // Reflection visibility contract (measured on Unity 6000.0.71f1)
            const BindingFlags BF = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var implType = typeof(AddressablesImpl);
            var shouldProp = implType.GetProperty("ShouldChainRequest", BF);
            var chainProp = implType.GetProperty("ChainOperation", BF);
            Assert.IsNotNull(shouldProp);
            Assert.IsNotNull(chainProp);
            Assert.AreEqual(typeof(bool), shouldProp.PropertyType);
            Assert.IsTrue(shouldProp.GetMethod.IsAssembly, "ShouldChainRequest getter must be internal.");
            Assert.AreEqual(typeof(AsyncOperationHandle), chainProp.PropertyType);
            Assert.IsTrue(chainProp.GetMethod.IsPublic, "ChainOperation getter must be public.");

            // 1. Fresh uninitialized instance: ShouldChainRequest=true; 1st ChainOperation triggers init and returns valid handle; 2nd returns default
            var fresh = new AddressablesImpl();
            Assert.IsTrue(fresh.ShouldChainRequest, "Uninitialized AddressablesImpl must require chaining.");

            // Control: AddResourceLocator before initialization does NOT clear ShouldChainRequest
            fresh.AddResourceLocator(new ResourceLocationMap("pre_init_locator"));
            Assert.IsTrue(fresh.ShouldChainRequest, "AddResourceLocator alone must not satisfy initialization chaining.");

            AsyncOperationHandle firstChain = fresh.ChainOperation;
            Assert.IsTrue(firstChain.IsValid(), "1st ChainOperation read on uninitialized impl must return a valid init handle.");
            Assert.IsTrue(firstChain.IsDone);
            Assert.AreEqual(AsyncOperationStatus.Succeeded, firstChain.Status);
            Assert.IsFalse(fresh.ShouldChainRequest, "ShouldChainRequest must be false once initialization completed.");

            AsyncOperationHandle secondChain = fresh.ChainOperation;
            Assert.IsFalse(secondChain.IsValid(), "2nd ChainOperation read after completed init must return invalid/default handle.");

            // 2. Explicit InitializeAsync(false): after completion ShouldChainRequest=false and ChainOperation=default
            var explicitImpl = new AddressablesImpl();
            Assert.IsTrue(explicitImpl.ShouldChainRequest);
            var initH = explicitImpl.InitializeAsync(false);
            initH.WaitForCompletion();
            Assert.IsFalse(explicitImpl.ShouldChainRequest);
            Assert.IsFalse(explicitImpl.ChainOperation.IsValid());
            initH.Release();

            // 3. In-flight pending chain operation: ShouldChainRequest=true and ChainOperation returns active handle until completed
            var pendingOp = new DeferredOperation();
            var pendingHandle = explicitImpl.ResourceManager.StartOperation(pendingOp, default);
            explicitImpl.TrackChainOperation(pendingHandle);
            Assert.IsTrue(explicitImpl.ShouldChainRequest, "In-flight ChainOperation must set ShouldChainRequest=true.");
            Assert.IsTrue(explicitImpl.ChainOperation.IsValid());
            Assert.IsFalse(explicitImpl.ChainOperation.IsDone);
            Assert.AreEqual((AsyncOperationHandle)pendingHandle, explicitImpl.ChainOperation);

            // Chaining behind ChainOperation via ResourceManager.CreateChainOperation waits for completion
            bool callbackRan = false;
            var chained = explicitImpl.ResourceManager.CreateChainOperation(
                explicitImpl.ChainOperation,
                dep =>
                {
                    callbackRan = true;
                    return explicitImpl.ResourceManager.CreateCompletedOperation("chained_" + dep.Result, string.Empty);
                });
            Assert.IsFalse(callbackRan, "Chained callback must wait until pending ChainOperation completes.");

            pendingOp.CompleteNow("ready");
            Assert.IsTrue(callbackRan, "Chained callback must execute once ChainOperation completes.");
            Assert.AreEqual(AsyncOperationStatus.Succeeded, chained.Status);
            Assert.AreEqual("chained_ready", chained.Result);
            Assert.IsFalse(explicitImpl.ShouldChainRequest, "ShouldChainRequest must return false after pending op completes.");
            Assert.IsFalse(explicitImpl.ChainOperation.IsValid(), "ChainOperation must return default after pending op completes.");

            chained.Release();
            pendingHandle.Release();

            // 4. Steady-state 0 B GC check
            bool dummyBool = false;
            AsyncOperationHandle dummyHandle = default;
            // Warm up
            dummyBool = explicitImpl.ShouldChainRequest;
            dummyHandle = explicitImpl.ChainOperation;

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++)
            {
                dummyBool |= explicitImpl.ShouldChainRequest;
                dummyHandle = explicitImpl.ChainOperation;
            }
            long alloc = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.IsFalse(dummyBool);
            Assert.IsFalse(dummyHandle.IsValid());
            Assert.AreEqual(0L, alloc, $"ShouldChainRequest / ChainOperation steady-state allocated {alloc} B (must be 0 B).");

            fresh.ResourceManager.Dispose();
            explicitImpl.ResourceManager.Dispose();
        }

        private sealed class FixedSizeData : ILocationSizeData
        {
            private readonly long m_Size;
            public FixedSizeData(long size) => m_Size = size;
            public long ComputeSize(IResourceLocation location, ResourceManager resourceManager) => m_Size;
        }

        [Test]
        public void GetDownloadSizeAsync_UnknownOrInvalidKey_FailsWithInvalidKeyException_WhileValidKeysSucceed()
        {
            var depShared = new ResourceLocationBase("shared_bundle", "remote://shared.bundle", "TestProvider", typeof(object))
            {
                Data = new FixedSizeData(2048L)
            };
            var remoteA = new ResourceLocationBase("remote_a", "remote://a.asset", "TestProvider", typeof(object), depShared)
            {
                Data = new FixedSizeData(512L)
            };
            var remoteB = new ResourceLocationBase("remote_b", "remote://b.asset", "TestProvider", typeof(object), depShared)
            {
                Data = new FixedSizeData(1024L)
            };
            var localAsset = new ResourceLocationBase("local_asset", "local://cached.asset", "TestProvider", typeof(object));

            var map = new ResourceLocationMap("download_size_test_map");
            map.Add("remote_a", remoteA);
            map.Add("remote_b", remoteB);
            map.Add("local_asset", localAsset);
            Addressables.AddResourceLocator(map);

            // 1. Unknown string key -> Failed with InvalidKeyException (and faulted Task)
            var unknownStrHandle = Addressables.GetDownloadSizeAsync("does_not_exist");
            Assert.AreEqual(0L, unknownStrHandle.WaitForCompletion());
            Assert.AreEqual(AsyncOperationStatus.Failed, unknownStrHandle.Status,
                "GetDownloadSizeAsync(unknown string) must fail rather than returning Succeeded 0L.");
            Assert.IsInstanceOf<InvalidKeyException>(unknownStrHandle.OperationException);
            Assert.AreEqual("does_not_exist", ((InvalidKeyException)unknownStrHandle.OperationException).Key);
            Assert.IsTrue(unknownStrHandle.Task.IsFaulted, "Awaiting GetDownloadSizeAsync(unknown).Task must fault.");
            Assert.IsInstanceOf<InvalidKeyException>(unknownStrHandle.Task.Exception?.InnerException);
            Addressables.Release(unknownStrHandle);

            // 2. Unknown object key & null keys -> Failed with InvalidKeyException
            var unknownObjHandle = Addressables.GetDownloadSizeAsync((object)"missing_obj_key");
            unknownObjHandle.WaitForCompletion();
            Assert.AreEqual(AsyncOperationStatus.Failed, unknownObjHandle.Status);
            Assert.IsInstanceOf<InvalidKeyException>(unknownObjHandle.OperationException);
            Addressables.Release(unknownObjHandle);

            var nullStrHandle = Addressables.GetDownloadSizeAsync((string)null);
            nullStrHandle.WaitForCompletion();
            Assert.AreEqual(AsyncOperationStatus.Failed, nullStrHandle.Status);
            Assert.IsInstanceOf<InvalidKeyException>(nullStrHandle.OperationException);
            Addressables.Release(nullStrHandle);

            var nullEnumHandle = Addressables.GetDownloadSizeAsync((IEnumerable)null);
            nullEnumHandle.WaitForCompletion();
            Assert.AreEqual(AsyncOperationStatus.Failed, nullEnumHandle.Status);
            Assert.IsInstanceOf<InvalidKeyException>(nullEnumHandle.OperationException);
            Addressables.Release(nullEnumHandle);

            // 3. Unknown AssetReference (IKeyEvaluator) -> Failed with InvalidKeyException
            var missingRef = new AssetReference("0000000000000000000000000000dead");
            var missingRefHandle = Addressables.GetDownloadSizeAsync((object)missingRef);
            missingRefHandle.WaitForCompletion();
            Assert.AreEqual(AsyncOperationStatus.Failed, missingRefHandle.Status);
            Assert.IsInstanceOf<InvalidKeyException>(missingRefHandle.OperationException);
            Addressables.Release(missingRefHandle);

            // 4. IEnumerable containing both a valid key and an unknown key -> Failed with InvalidKeyException for the unknown key
            var mixedHandle = Addressables.GetDownloadSizeAsync((IEnumerable)new object[] { "local_asset", "missing_in_batch" });
            mixedHandle.WaitForCompletion();
            Assert.AreEqual(AsyncOperationStatus.Failed, mixedHandle.Status,
                "GetDownloadSizeAsync(IEnumerable) must fail if any element key cannot be resolved.");
            Assert.IsInstanceOf<InvalidKeyException>(mixedHandle.OperationException);
            Assert.AreEqual("missing_in_batch", ((InvalidKeyException)mixedHandle.OperationException).Key);
            Addressables.Release(mixedHandle);

            // 5. IEnumerable containing a string passed via object overload -> Failed with InvalidKeyException
            var boxedEnumUnknown = Addressables.GetDownloadSizeAsync((object)new List<string> { "missing_boxed" });
            boxedEnumUnknown.WaitForCompletion();
            Assert.AreEqual(AsyncOperationStatus.Failed, boxedEnumUnknown.Status);
            Assert.IsInstanceOf<InvalidKeyException>(boxedEnumUnknown.OperationException);
            Addressables.Release(boxedEnumUnknown);

            // 6. Control: valid local/already-cached key returns Succeeded with 0L
            var localHandle = Addressables.GetDownloadSizeAsync("local_asset");
            long localSize = localHandle.WaitForCompletion();
            Assert.AreEqual(AsyncOperationStatus.Succeeded, localHandle.Status);
            Assert.IsNull(localHandle.OperationException);
            Assert.AreEqual(0L, localSize);
            Addressables.Release(localHandle);

            // 7. Control: valid remote keys return Succeeded with deduplicated summed download size
            var singleRemoteHandle = Addressables.GetDownloadSizeAsync("remote_a");
            long singleRemoteSize = singleRemoteHandle.WaitForCompletion();
            Assert.AreEqual(AsyncOperationStatus.Succeeded, singleRemoteHandle.Status);
            Assert.AreEqual(2048L + 512L, singleRemoteSize);
            Addressables.Release(singleRemoteHandle);

            var batchRemoteHandle = Addressables.GetDownloadSizeAsync((IEnumerable)new[] { "remote_a", "remote_b" });
            long batchRemoteSize = batchRemoteHandle.WaitForCompletion();
            Assert.AreEqual(AsyncOperationStatus.Succeeded, batchRemoteHandle.Status);
            Assert.AreEqual(2048L + 512L + 1024L, batchRemoteSize, "Shared dependency size must be counted once.");
            Addressables.Release(batchRemoteHandle);

            // 8. Control: direct IResourceLocation and empty IEnumerable return Succeeded
            var directLocHandle = Addressables.GetDownloadSizeAsync((object)remoteA);
            Assert.AreEqual(2048L + 512L, directLocHandle.WaitForCompletion());
            Assert.AreEqual(AsyncOperationStatus.Succeeded, directLocHandle.Status);
            Addressables.Release(directLocHandle);

            var emptyListHandle = Addressables.GetDownloadSizeAsync((IEnumerable)Array.Empty<string>());
            Assert.AreEqual(0L, emptyListHandle.WaitForCompletion());
            Assert.AreEqual(AsyncOperationStatus.Succeeded, emptyListHandle.Status);
            Assert.IsNull(emptyListHandle.OperationException);
            Addressables.Release(emptyListHandle);
        }
    }
}
