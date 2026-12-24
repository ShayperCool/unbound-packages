// MIT License - Copyright (c) 2026 Unbound Contributors

using System;
using NUnit.Framework;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;

namespace UnityEditor.TestTools
{
    public interface ITestPlayerBuildModifier
    {
        BuildPlayerOptions ModifyOptions(BuildPlayerOptions playerOptions);
    }

    [AttributeUsage(AttributeTargets.Assembly)]
    public class TestPlayerBuildModifierAttribute : Attribute
    {
        private readonly Type m_Type;

        internal Type ModifierType => m_Type;

        public TestPlayerBuildModifierAttribute(Type type)
        {
            if (type == null || !typeof(ITestPlayerBuildModifier).IsAssignableFrom(type))
            {
                throw new ArgumentException($"Type provided to {nameof(TestPlayerBuildModifierAttribute)} must implement {nameof(ITestPlayerBuildModifier)}.", nameof(type));
            }
            m_Type = type;
        }

        internal ITestPlayerBuildModifier ConstructModifier()
        {
            return (ITestPlayerBuildModifier)Activator.CreateInstance(m_Type);
        }
    }

    [AttributeUsage(AttributeTargets.Assembly | AttributeTargets.Class | AttributeTargets.Method)]
    public class RequirePlatformSupportAttribute : NUnitAttribute, IApplyToTest
    {
        public BuildTarget[] platforms { get; }

        public RequirePlatformSupportAttribute(params BuildTarget[] platforms)
        {
            this.platforms = platforms ?? Array.Empty<BuildTarget>();
        }

        void IApplyToTest.ApplyToTest(Test test)
        {
            if (test == null || platforms == null || platforms.Length == 0)
                return;

            for (int i = 0; i < platforms.Length; i++)
            {
                var target = platforms[i];
                var group = BuildPipeline.GetBuildTargetGroup(target);
                if (!BuildPipeline.IsBuildTargetSupported(group, target))
                {
                    test.RunState = RunState.Skipped;
                    test.Properties.Set(PropertyNames.SkipReason, $"Required platform build support is not installed: {target}.");
                    return;
                }
            }
        }
    }
}
