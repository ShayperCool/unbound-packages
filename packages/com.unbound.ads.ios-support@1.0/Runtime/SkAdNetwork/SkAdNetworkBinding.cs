// Copyright (c) Unbound Contributors. Licensed under the MIT License.

#if UNITY_IOS
using System.Runtime.InteropServices;
using UnityEngine;
#endif

namespace Unity.Advertisement.IosSupport
{
    /// <summary>
    /// Managed binding for iOS StoreKit SKAdNetwork registration and conversion value updates.
    /// </summary>
    public class SkAdNetworkBinding
    {
#if UNITY_IOS
        [DllImport("__Internal")]
        private static extern void InterfaceSkAdNetworkRegisterAppForNetworkAttribution();

        [DllImport("__Internal")]
        private static extern void InterfaceSkAdNetworkUpdateConversionValue(int conversionValue);
#endif

        /// <summary>
        /// Registers the application for SKAdNetwork attribution on iOS devices.
        /// Safe zero-allocation no-op in the Editor and on non-iOS platforms.
        /// </summary>
        public static void SkAdNetworkRegisterAppForNetworkAttribution()
        {
#if UNITY_IOS
            if (Application.platform == RuntimePlatform.IPhonePlayer)
            {
                InterfaceSkAdNetworkRegisterAppForNetworkAttribution();
            }
#endif
        }

        /// <summary>
        /// Updates the SKAdNetwork conversion value on iOS devices.
        /// Safe zero-allocation no-op in the Editor and on non-iOS platforms.
        /// </summary>
        public static void SkAdNetworkUpdateConversionValue(int conversionValue)
        {
#if UNITY_IOS
            if (Application.platform == RuntimePlatform.IPhonePlayer)
            {
                InterfaceSkAdNetworkUpdateConversionValue(conversionValue);
            }
#endif
        }
    }
}
