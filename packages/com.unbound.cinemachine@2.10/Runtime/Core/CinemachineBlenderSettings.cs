// MIT License - Copyright (c) 2026 Unbound Contributors
using System;
using UnityEngine;

namespace Cinemachine
{
    [Serializable]
    [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.cinemachine@2.10/manual/CinemachineBlending.html")]
    public sealed class CinemachineBlenderSettings : ScriptableObject
    {
        public const string kBlendFromAnyCameraLabel = "**ANY CAMERA**";

        [Serializable]
        [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
        public struct CustomBlend
        {
            [Tooltip("When blending from this camera")]
            public string m_From;

            [Tooltip("When blending to this camera")]
            public string m_To;

            [CinemachineBlendDefinitionProperty]
            [Tooltip("Blend curve definition")]
            public CinemachineBlendDefinition m_Blend;
        }

        [Tooltip("The array containing explicitly defined blends between two Virtual Cameras")]
        public CustomBlend[] m_CustomBlends;

        public CinemachineBlendDefinition GetBlendForVirtualCameras(
            string fromCameraName, string toCameraName, CinemachineBlendDefinition defaultBlend)
        {
            bool gotAnyToMe = false;
            bool gotMeToAny = false;
            bool gotAnyToAny = false;
            CinemachineBlendDefinition anyToMe = defaultBlend;
            CinemachineBlendDefinition meToAny = defaultBlend;
            CinemachineBlendDefinition anyToAny = defaultBlend;

            if (m_CustomBlends != null)
            {
                for (int i = 0; i < m_CustomBlends.Length; ++i)
                {
                    CustomBlend blendParams = m_CustomBlends[i];
                    if (blendParams.m_From == fromCameraName && blendParams.m_To == toCameraName)
                        return blendParams.m_Blend;

                    if (blendParams.m_From == kBlendFromAnyCameraLabel)
                    {
                        if (!string.IsNullOrEmpty(toCameraName) && blendParams.m_To == toCameraName)
                        {
                            anyToMe = blendParams.m_Blend;
                            gotAnyToMe = true;
                        }
                        else if (blendParams.m_To == kBlendFromAnyCameraLabel)
                        {
                            anyToAny = blendParams.m_Blend;
                            gotAnyToAny = true;
                        }
                    }
                    else if (blendParams.m_To == kBlendFromAnyCameraLabel
                             && !string.IsNullOrEmpty(fromCameraName)
                             && blendParams.m_From == fromCameraName)
                    {
                        meToAny = blendParams.m_Blend;
                        gotMeToAny = true;
                    }
                }
            }

            if (gotMeToAny)
                return meToAny;
            if (gotAnyToMe)
                return anyToMe;
            if (gotAnyToAny)
                return anyToAny;
            return defaultBlend;
        }
    }
}
