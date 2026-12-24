using System;
using Unity.Jobs;

namespace Unity.Collections
{
    public interface INativeDisposable : IDisposable
    {
        JobHandle Dispose(JobHandle inputDeps);
    }

    public interface IIndexable<T> where T : unmanaged
    {
        int Length { get; set; }
        ref T ElementAt(int index);
    }

    public interface INativeList<T> : IIndexable<T> where T : unmanaged
    {
        int Capacity { get; set; }
        bool IsEmpty { get; }
        T this[int index] { get; set; }
        void Clear();
    }

    public unsafe interface IUTF8Bytes
    {
        bool IsEmpty { get; }
        byte* GetUnsafePtr();
        bool TryResize(int newLength, NativeArrayOptions clearOptions = NativeArrayOptions.ClearMemory);
    }

    public enum ConversionError
    {
        None = 0,
        Overflow = 1,
        Encoding = 2,
        CodePoint = 3,
    }

    public enum CopyError
    {
        None = 0,
        Truncation = 1,
    }

    public enum FormatError
    {
        None = 0,
        Overflow = 1,
        BadFormatSpecifier = 2,
    }

    public enum ParseError
    {
        None = 0,
        Syntax = 1,
        Overflow = 2,
        Underflow = 3,
    }

    [Obsolete("Use GenerateTestsForBurstCompatibility (UnityUpgradable) -> GenerateTestsForBurstCompatibilityAttribute", false)]
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Method | AttributeTargets.Property)]
    public class BurstCompatibleAttribute : Attribute
    {
        public BurstCompatibleAttribute() { }
    }

    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Property | AttributeTargets.Constructor)]
    public class ExcludeFromBurstCompatTestingAttribute : Attribute
    {
        public string Reason { get; set; }

        public ExcludeFromBurstCompatTestingAttribute(string _reason)
        {
            Reason = _reason;
        }
    }

    [AttributeUsage(AttributeTargets.Struct | AttributeTargets.Method | AttributeTargets.Property | AttributeTargets.Constructor, AllowMultiple = true)]
    public class GenerateTestsForBurstCompatibilityAttribute : Attribute
    {
        public enum BurstCompatibleCompileTarget
        {
            Player = 0,
            Editor = 1,
            PlayerAndEditor = 2,
        }

        public Type[] GenericTypeArguments { get; set; }
        public string RequiredUnityDefine;
        public BurstCompatibleCompileTarget CompileTarget;

        public GenerateTestsForBurstCompatibilityAttribute() { }
    }
}
