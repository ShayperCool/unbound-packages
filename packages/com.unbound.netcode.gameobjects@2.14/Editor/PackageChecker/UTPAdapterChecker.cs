#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Unity.Netcode.PackageChecker.Editor
{
    [InitializeOnLoad]
    internal static class UTPAdapterChecker
    {
        static UTPAdapterChecker()
        {
#if COM_UNITY_NETCODE_ADAPTER_UTP
            Debug.LogWarning("The deprecated com.unity.netcode.adapter.utp package is installed alongside Netcode for GameObjects 2.x; please remove it.");
#endif
        }
    }
}
#endif
