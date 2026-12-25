using System;
using System.Collections.Generic;
using UnityEditor.Build.Content;
using UnityEditor.Build.Pipeline.Injector;
using UnityEditor.Build.Pipeline.Interfaces;
using UnityEditor.Build.Pipeline.Utilities;
using UnityEditor.Build.Utilities;

namespace UnityEditor.Build.Pipeline.Tasks
{
    public class CreateBuiltInBundle : IBuildTask
    {
        public int Version => 1;
        public string BuiltInBundleName { get; set; }

        [InjectContext(ContextUsage.In)]
        private IDependencyData m_DependencyData;

        [InjectContext(ContextUsage.InOut, true)]
        private IBundleExplictObjectLayout m_Layout;

        public CreateBuiltInBundle(string builtinBundleName)
        {
            BuiltInBundleName = builtinBundleName;
        }

        public ReturnCode Run()
        {
            if (string.IsNullOrEmpty(BuiltInBundleName))
                return ReturnCode.SuccessNotRun;

            if (m_Layout == null)
                m_Layout = new BundleExplictObjectLayout();

            foreach (var kvp in m_DependencyData.AssetInfo)
                CollectBuiltInResources(kvp.Value?.referencedObjects);

            foreach (var kvp in m_DependencyData.SceneInfo)
                CollectBuiltInResources(PlayerDependencyHelper.GetSceneReferencedObjects(m_DependencyData, kvp.Key));

            return ReturnCode.Success;
        }

        private void CollectBuiltInResources(IReadOnlyList<ObjectIdentifier> refs)
        {
            if (refs == null)
                return;

            for (int i = 0; i < refs.Count; i++)
            {
                var obj = refs[i];
                if (IsBuiltInResource(obj))
                    m_Layout.ExplicitObjectLocation[obj] = BuiltInBundleName;
            }
        }

        private static bool IsBuiltInResource(ObjectIdentifier obj)
        {
            if (string.IsNullOrEmpty(obj.filePath))
                return false;
            return string.Equals(obj.filePath, CommonStrings.UnityBuiltInExtraPath, StringComparison.OrdinalIgnoreCase)
                || string.Equals(obj.filePath, CommonStrings.UnityDefaultResourcePath, StringComparison.OrdinalIgnoreCase);
        }
    }
}
