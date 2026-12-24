using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace Unity.Cinemachine
{
    [Serializable]
    public sealed partial class CinemachineBlenderSettings : ScriptableObject
    {
        public const string kBlendFromAnyCameraLabel = "**ANY CAMERA**";

        [Serializable]
        public partial struct CustomBlend
        {
            [FormerlySerializedAs("m_From")]
            public string From;
            [FormerlySerializedAs("m_To")]
            public string To;
            [FormerlySerializedAs("m_Blend")]
            public CinemachineBlendDefinition Blend;
        }

        [FormerlySerializedAs("m_CustomBlends")]
        public CustomBlend[] CustomBlends;

        public CinemachineBlenderSettings() { }

        public CinemachineBlendDefinition GetBlendForVirtualCameras(
            string fromCameraName, string toCameraName, CinemachineBlendDefinition defaultBlend)
        {
            bool gotAnyToMe = false;
            bool gotMeToAny = false;
            bool gotAnyToAny = false;
            CinemachineBlendDefinition anyToMe = defaultBlend;
            CinemachineBlendDefinition meToAny = defaultBlend;
            CinemachineBlendDefinition anyToAny = defaultBlend;

            if (CustomBlends != null)
            {
                for (int i = 0; i < CustomBlends.Length; i++)
                {
                    ref readonly CustomBlend cb = ref CustomBlends[i];
                    if (cb.From == fromCameraName && cb.To == toCameraName)
                        return cb.Blend;
                    if (cb.From == fromCameraName && cb.To == kBlendFromAnyCameraLabel && !gotMeToAny)
                    {
                        meToAny = cb.Blend;
                        gotMeToAny = true;
                    }
                    else if (cb.From == kBlendFromAnyCameraLabel && cb.To == toCameraName && !gotAnyToMe)
                    {
                        anyToMe = cb.Blend;
                        gotAnyToMe = true;
                    }
                    else if (cb.From == kBlendFromAnyCameraLabel && cb.To == kBlendFromAnyCameraLabel && !gotAnyToAny)
                    {
                        anyToAny = cb.Blend;
                        gotAnyToAny = true;
                    }
                }
            }

            if (gotMeToAny) return meToAny;
            if (gotAnyToMe) return anyToMe;
            if (gotAnyToAny) return anyToAny;
            return defaultBlend;
        }

        public static CinemachineBlendDefinition LookupBlend(
            ICinemachineCamera outgoing,
            ICinemachineCamera incoming,
            CinemachineBlendDefinition defaultBlend,
            CinemachineBlenderSettings customBlends,
            UnityEngine.Object owner)
        {
            CinemachineBlendDefinition blend = defaultBlend;
            if (customBlends != null)
            {
                string fromName = outgoing != null ? outgoing.Name : string.Empty;
                string toName = incoming != null ? incoming.Name : string.Empty;
                blend = customBlends.GetBlendForVirtualCameras(fromName, toName, defaultBlend);
            }
            if (CinemachineCore.GetBlendOverride != null)
                blend = CinemachineCore.GetBlendOverride(outgoing, incoming, blend, owner);
            return blend;
        }
    }
}
