using System;
using System.Collections.Generic;
using UnityEditor.Build.Content;
using UnityEditor.Build.Pipeline.Injector;
using UnityEditor.Build.Pipeline.Interfaces;
using UnityEditor.Build.Pipeline.Utilities;
using UnityEditor.Build.Utilities;
using UnityEngine;

namespace UnityEditor.Build.Pipeline.Tasks
{
    [Obsolete("CreateBuiltInShaders has been replaced with CreateBuiltInBundle.")]
    public class CreateBuiltInShadersBundle : IBuildTask
    {
        public int Version => 1;
        public string ShaderBundleName { get; set; }

        [InjectContext(ContextUsage.In)]
        private IDependencyData m_DependencyData;

        [InjectContext(ContextUsage.InOut, true)]
        private IBundleExplictObjectLayout m_Layout;

        public CreateBuiltInShadersBundle(string bundleName)
        {
            ShaderBundleName = bundleName;
        }

        public ReturnCode Run()
        {
            if (string.IsNullOrEmpty(ShaderBundleName))
                return ReturnCode.SuccessNotRun;

            if (m_Layout == null)
                m_Layout = new BundleExplictObjectLayout();

            foreach (var kvp in m_DependencyData.AssetInfo)
                CollectBuiltInShaders(kvp.Value?.referencedObjects);

            foreach (var kvp in m_DependencyData.SceneInfo)
                CollectBuiltInShaders(PlayerDependencyHelper.GetSceneReferencedObjects(m_DependencyData, kvp.Key));

            return ReturnCode.Success;
        }

        private void CollectBuiltInShaders(IReadOnlyList<ObjectIdentifier> refs)
        {
            if (refs == null)
                return;

            for (int i = 0; i < refs.Count; i++)
            {
                var obj = refs[i];
                if (string.Equals(obj.filePath, CommonStrings.UnityBuiltInExtraPath, StringComparison.OrdinalIgnoreCase))
                {
                    var type = ContentBuildInterface.GetTypeForObject(obj);
                    if (type == typeof(Shader))
                        m_Layout.ExplicitObjectLocation[obj] = ShaderBundleName;
                }
            }
        }
    }
}
