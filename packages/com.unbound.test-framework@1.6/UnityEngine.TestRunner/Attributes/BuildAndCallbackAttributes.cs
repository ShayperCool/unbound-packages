// MIT License - Copyright (c) 2026 Unbound Contributors

using System;
using System.Collections.Generic;
using NUnit.Framework.Interfaces;

#if !NET5_0_OR_GREATER
namespace System.Runtime.CompilerServices
{
    internal static class IsExternalInit
    {
    }
}
#endif

namespace UnityEngine.TestTools
{
    [Flags]
    public enum TestMode
    {
        None = 0,
        EditMode = 1,
        PlayMode = 2,
        Player = 4
    }

    [Flags]
    [Serializable]
    public enum TestPlatform : byte
    {
        EditMode = 2,
        PlayMode = 4,
        All = 255
    }

    public record TestData(TestMode TestMode, RuntimePlatform TestPlatform, IEnumerable<ITest> TestList);

    public interface IPrebuildSetup
    {
        void Setup();
    }

    public interface IPostBuildCleanup
    {
        void Cleanup();
    }

    public interface IPrebuildSetupWithTestData
    {
        void Setup(TestData testData);
    }

    public interface IPostbuildCleanupWithTestData
    {
        void Cleanup(TestData testData);
    }

    [AttributeUsage(AttributeTargets.Assembly | AttributeTargets.Class | AttributeTargets.Method)]
    public class PrebuildSetupAttribute : Attribute
    {
        internal Type TargetClass { get; }
        internal string TargetClassName { get; }

        public PrebuildSetupAttribute(Type targetClass)
        {
            TargetClass = targetClass;
            TargetClassName = targetClass?.AssemblyQualifiedName;
        }

        public PrebuildSetupAttribute(string targetClassName)
        {
            TargetClassName = targetClassName;
        }
    }

    [AttributeUsage(AttributeTargets.Assembly | AttributeTargets.Class | AttributeTargets.Method)]
    public class PostBuildCleanupAttribute : Attribute
    {
        internal Type TargetClass { get; }
        internal string TargetClassName { get; }

        public PostBuildCleanupAttribute(Type targetClass)
        {
            TargetClass = targetClass;
            TargetClassName = targetClass?.AssemblyQualifiedName;
        }

        public PostBuildCleanupAttribute(string targetClassName)
        {
            TargetClassName = targetClassName;
        }
    }

    [AttributeUsage(AttributeTargets.Assembly | AttributeTargets.Class | AttributeTargets.Method)]
    public class PrebuildSetupWithTestDataAttribute : Attribute
    {
        internal Type TargetClass { get; }
        internal string TargetClassName { get; }

        public PrebuildSetupWithTestDataAttribute(Type targetClass)
        {
            TargetClass = targetClass;
            TargetClassName = targetClass?.AssemblyQualifiedName;
        }

        public PrebuildSetupWithTestDataAttribute(string targetClassName)
        {
            TargetClassName = targetClassName;
        }
    }

    [AttributeUsage(AttributeTargets.Assembly | AttributeTargets.Class | AttributeTargets.Method)]
    public class PostBuildCleanupWithTestDataAttribute : Attribute
    {
        internal Type TargetClass { get; }
        internal string TargetClassName { get; }

        public PostBuildCleanupWithTestDataAttribute(Type targetClass)
        {
            TargetClass = targetClass;
            TargetClassName = targetClass?.AssemblyQualifiedName;
        }

        public PostBuildCleanupWithTestDataAttribute(string targetClassName)
        {
            TargetClassName = targetClassName;
        }
    }
}

namespace UnityEngine.TestRunner
{
    public interface ITestRunCallback
    {
        void RunStarted(ITest testsToRun);
        void RunFinished(ITestResult testResults);
        void TestStarted(ITest test);
        void TestFinished(ITestResult result);
    }

    [AttributeUsage(AttributeTargets.Assembly)]
    public class TestRunCallbackAttribute : Attribute
    {
        private readonly Type m_Type;

        internal Type CallbackType => m_Type;

        public TestRunCallbackAttribute(Type type)
        {
            if (type == null || !typeof(ITestRunCallback).IsAssignableFrom(type))
            {
                throw new ArgumentException($"Type provided to {nameof(TestRunCallbackAttribute)} must implement {nameof(ITestRunCallback)}.", nameof(type));
            }
            m_Type = type;
        }

        internal ITestRunCallback ConstructCallback()
        {
            return (ITestRunCallback)Activator.CreateInstance(m_Type);
        }
    }
}
