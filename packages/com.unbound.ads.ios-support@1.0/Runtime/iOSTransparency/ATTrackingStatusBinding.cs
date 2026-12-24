// Copyright (c) Unbound Contributors. Licensed under the MIT License.

#if UNITY_IOS
using System.Runtime.InteropServices;
using UnityEngine;
#endif

namespace Unity.Advertisement.IosSupport
{
    /// <summary>
    /// Managed binding for iOS App Tracking Transparency (ATT) status queries and authorization requests.
    /// </summary>
    public class ATTrackingStatusBinding
    {
#if UNITY_IOS
        [DllImport("__Internal")]
        private static extern void InterfaceTrackingAuthorizationRequest();

        [DllImport("__Internal")]
        private static extern int InterfaceGetTrackingAuthorizationStatus();
#endif

        /// <summary>
        /// App Tracking Transparency authorization status values matching Apple's
        /// ATTrackingManagerAuthorizationStatus integer enumeration.
        /// </summary>
        public enum AuthorizationTrackingStatus
        {
            NOT_DETERMINED = 0,
            RESTRICTED = 1,
            DENIED = 2,
            AUTHORIZED = 3
        }

        /// <summary>
        /// Requests App Tracking Transparency authorization on iOS devices.
        /// Safe zero-allocation no-op in the Editor and on non-iOS platforms.
        /// </summary>
        public static void RequestAuthorizationTracking()
        {
#if UNITY_IOS
            if (Application.platform == RuntimePlatform.IPhonePlayer)
            {
                InterfaceTrackingAuthorizationRequest();
            }
#endif
        }

        /// <summary>
        /// Returns the current App Tracking Transparency authorization status on iOS devices,
        /// or <see cref="AuthorizationTrackingStatus.NOT_DETERMINED"/> in the Editor and on non-iOS platforms.
        /// </summary>
        public static AuthorizationTrackingStatus GetAuthorizationTrackingStatus()
        {
#if UNITY_IOS
            if (Application.platform == RuntimePlatform.IPhonePlayer)
            {
                return (AuthorizationTrackingStatus)InterfaceGetTrackingAuthorizationStatus();
            }
#endif
            return AuthorizationTrackingStatus.NOT_DETERMINED;
        }
    }
}
