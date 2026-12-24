using System.Threading.Tasks;
using UnityEngine;

namespace Unity.Services.Core.Internal
{
    internal static class UnityServicesInitializer
    {
#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
        private static void InitializeOnEditorLoad()
        {
            UnityThreadUtils.CaptureUnityThreadInfo();
            CreateStaticInstance();
            EnableServicesInitializationAsync();
        }
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        internal static void CreateStaticInstance()
        {
            UnityServices.ResetStaticState();
            CorePackageRegistry.Instance = new CorePackageRegistry();
            CoreRegistry.Instance = new CoreRegistry(null);
            UnityServices.ServicesFactory = CreateCustomServicesInstance;
            UnityServices.Instance = new UnityServicesInternal(CoreRegistry.Instance);
            UnityServices.EnableServicesInitialization = new TaskCompletionSource<object>();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        internal static void EnableServicesInitializationAsync()
        {
            UnityServices.EnableServicesInitialization?.TrySetResult(null);
        }

        private static IUnityServices CreateCustomServicesInstance(string servicesId)
        {
            var customRegistry = new CoreRegistry(servicesId);
            return new UnityServicesInternal(customRegistry);
        }
    }
}
