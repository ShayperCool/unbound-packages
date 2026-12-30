// Clean-room Unbound TMP Domain Reload Reset (MIT License)
using UnityEngine;

namespace TMPro
{
    internal static class TMP_DomainReloadReset
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetTmpStatics()
        {
            TMP_UpdateManager.ResetStaticsForDomainReload();
            TMP_UpdateRegistry.ResetStaticsForDomainReload();
            TMP_MaterialManager.ResetStaticsForDomainReload();
            TMP_ResourceManager.ResetStaticsForDomainReload();
            TMP_Settings.ResetStaticsForDomainReload();
            MaterialReferenceManager.ResetStaticsForDomainReload();
            TMP_TextEngine.ResetStaticsForDomainReload();
        }
    }
}
