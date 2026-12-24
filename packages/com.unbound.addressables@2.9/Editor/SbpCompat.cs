#if !UNBOUND_HAS_SBP
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build.Player;
using UnityEngine;

namespace UnityEngine.Build.Pipeline
{
    [Serializable]
    public struct BundleDetails
    {
        public string FileName { get; set; }
        public uint Crc { get; set; }
        public Hash128 Hash { get; set; }
        public string[] Dependencies { get; set; }
    }
}

namespace UnityEditor.Build.Pipeline
{
    public enum ReturnCode
    {
        SuccessCached = 1,
        SuccessNotRun = 2,
        Success = 0,
        Error = -1,
        Exception = -2,
        UnsavedChanges = -3,
        Canceled = -4,
        MissingRequiredObjects = -5
    }

    public class BundleBuildParameters : Interfaces.IContextObject
    {
        public BuildTarget Target { get; set; }
        public BuildTargetGroup Group { get; set; }
        public string OutputFolder { get; set; }
        public BuildCompression BundleCompression { get; set; } = BuildCompression.LZ4;
        public bool AppendHash { get; set; }
        public bool ContiguousBundles { get; set; }
        public bool NonRecursiveBuilding { get; set; }
        public bool WriteLinkXML { get; set; }

        public BundleBuildParameters(BuildTarget target, BuildTargetGroup group, string outputFolder)
        {
            Target = target;
            Group = group;
            OutputFolder = outputFolder;
        }

        public virtual BuildCompression GetCompressionForIdentifier(string identifier)
        {
            return BundleCompression;
        }

        public virtual ScriptCompilationSettings GetScriptCompilationSettings()
        {
            return new ScriptCompilationSettings { target = Target, group = Group };
        }
    }
}

namespace UnityEditor.Build.Pipeline.Interfaces
{
    public interface IContextObject { }

    public interface IBuildTask
    {
        int Version { get; }
        ReturnCode Run();
    }

    public interface IBuildContext
    {
        bool ContainsContextObject(Type type);
        bool ContainsContextObject<T>() where T : IContextObject;
        T GetContextObject<T>() where T : IContextObject;
        bool TryGetContextObject<T>(out T value) where T : IContextObject;
        void SetContextObject(IContextObject value);
        void SetContextObject(Type type, IContextObject value);
    }

    public interface IBuildCache : IContextObject, IDisposable { }
    public interface IBuildLogger : IContextObject { }
    public interface IDependencyData : IContextObject { }
    public interface IBundleWriteData : IContextObject { }
}
#endif
