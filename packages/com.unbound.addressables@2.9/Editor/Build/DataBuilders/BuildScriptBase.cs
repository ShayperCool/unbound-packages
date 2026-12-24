#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build.Pipeline.Interfaces;
using UnityEngine;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.ResourceManagement.Util;
using UnityEngine.Serialization;

namespace UnityEditor.AddressableAssets.Build.DataBuilders
{
    [Serializable]
    public partial class BuildScriptBase : ScriptableObject, IDataBuilder
    {
        public const string BuiltInBundleBaseName = "_unitybuiltinassets";

        [FormerlySerializedAs("m_InstanceProviderType")]
        public SerializedType instanceProviderType;

        [FormerlySerializedAs("m_SceneProviderType")]
        public SerializedType sceneProviderType;

        public IBuildLogger Log { get; internal set; }
        public virtual string Name => "Build Script Base";

        public BuildScriptBase()
        {
            instanceProviderType = new SerializedType { Value = typeof(InstanceProvider) };
            sceneProviderType = new SerializedType { Value = typeof(SceneProvider) };
        }

        public TResult BuildData<TResult>(AddressablesDataBuilderInput builderInput) where TResult : IDataBuilderResult
        {
            return BuildDataImplementation<TResult>(builderInput);
        }

        protected virtual TResult BuildDataImplementation<TResult>(AddressablesDataBuilderInput builderInput) where TResult : IDataBuilderResult
        {
            return default;
        }

        public virtual bool CanBuildData<T>() where T : IDataBuilderResult => false;
        public virtual void ClearCachedData() { }
        protected virtual void ClearContentUpdateNotifications(List<AddressableAssetGroup> groups) { }
        public virtual void CopyAndRegisterContentState(string tempPath, string contentStatePath, AddressablesDataBuilderInput builderInput, AddressablesPlayerBuildResult addrResult) { }
        protected static void DeleteFile(string path)
        {
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
                File.Delete(path);
        }
        protected virtual void DisplayBuildReport() { }
        public virtual bool IsDataBuilt() => false;
        protected virtual void NotifyUserAboutBuildReport() { }
        protected virtual string ProcessAllGroups(AddressableAssetsBuildContext aaContext) => string.Empty;
        protected virtual string ProcessGroup(AddressableAssetGroup assetGroup, AddressableAssetsBuildContext aaContext) => string.Empty;

        protected internal static bool WriteFile(string path, byte[] content, FileRegistry registry)
        {
            if (string.IsNullOrEmpty(path) || content == null)
                return false;
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);
            File.WriteAllBytes(path, content);
            registry?.AddFile(path);
            return true;
        }

        protected static bool WriteFile(string path, string content, FileRegistry registry)
        {
            if (string.IsNullOrEmpty(path))
                return false;
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);
            File.WriteAllText(path, content ?? string.Empty);
            registry?.AddFile(path);
            return true;
        }
    }
}
