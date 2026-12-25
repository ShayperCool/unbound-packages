using System.Collections.Generic;
using UnityEditor.Build.Content;
using UnityEditor.Build.Pipeline.Injector;
using UnityEditor.Build.Pipeline.Interfaces;
using UnityEditor.Build.Pipeline.Utilities;

namespace UnityEditor.Build.Pipeline.Tasks
{
    public class CreateMonoScriptBundle : IBuildTask
    {
        public int Version => 1;
        public string MonoScriptBundleName { get; set; }

        [InjectContext(ContextUsage.In)]
        private IDependencyData m_DependencyData;

        [InjectContext(ContextUsage.InOut, true)]
        private IBundleExplictObjectLayout m_Layout;

        public CreateMonoScriptBundle(string bundleName)
        {
            MonoScriptBundleName = bundleName;
        }

        public ReturnCode Run()
        {
            if (string.IsNullOrEmpty(MonoScriptBundleName))
                return ReturnCode.SuccessNotRun;

            if (m_Layout == null)
                m_Layout = new BundleExplictObjectLayout();

            foreach (var kvp in m_DependencyData.AssetInfo)
                CollectMonoScripts(kvp.Value?.referencedObjects);

            foreach (var kvp in m_DependencyData.SceneInfo)
                CollectMonoScripts(PlayerDependencyHelper.GetSceneReferencedObjects(m_DependencyData, kvp.Key));

            return ReturnCode.Success;
        }

        private void CollectMonoScripts(IReadOnlyList<ObjectIdentifier> refs)
        {
            if (refs == null)
                return;

            for (int i = 0; i < refs.Count; i++)
            {
                var obj = refs[i];
                var type = ContentBuildInterface.GetTypeForObject(obj);
                if (type == typeof(MonoScript))
                    m_Layout.ExplicitObjectLocation[obj] = MonoScriptBundleName;
            }
        }
    }
}
