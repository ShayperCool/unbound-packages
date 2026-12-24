// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using UnityEngine.SpatialTracking;

namespace UnityEngine.Experimental.XR.Interaction
{
    /// <summary>
    /// Base component that supplies custom spatial pose data to a <see cref="TrackedPoseDriver"/>.
    /// </summary>
    [Serializable]
    public abstract class BasePoseProvider : MonoBehaviour
    {
        /// <summary>
        /// Retrieves the current pose from this provider along with flags indicating which fields are populated.
        /// </summary>
        public virtual PoseDataFlags GetPoseFromProvider(out Pose output)
        {
#pragma warning disable 618
            if (TryGetPoseFromProvider(out output))
            {
                return PoseDataFlags.Position | PoseDataFlags.Rotation;
            }
#pragma warning restore 618
            return PoseDataFlags.NoData;
        }

        /// <summary>
        /// Legacy v1.3.X pose query hook retained for backwards compatibility.
        /// </summary>
        [Obsolete("This function is provided for backwards compatibility with the BasePoseProvider found in com.unity.xr.legacyinputhelpers v1.3.X. Please do not implement this function, instead use the new API via GetPoseFromProvider", false)]
        public virtual bool TryGetPoseFromProvider(out Pose output)
        {
            output = Pose.identity;
            return false;
        }
    }
}
