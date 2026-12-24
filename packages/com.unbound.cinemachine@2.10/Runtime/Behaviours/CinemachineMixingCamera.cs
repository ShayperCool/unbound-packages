// MIT License - Copyright (c) 2026 Unbound Contributors
using System.Collections.Generic;
using UnityEngine;

namespace Cinemachine
{
    [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
    [DisallowMultipleComponent]
    [ExcludeFromPreset]
    [ExecuteAlways]
    [AddComponentMenu("Cinemachine/CinemachineMixingCamera")]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.cinemachine@2.10/manual/CinemachineMixingCamera.html")]
    public class CinemachineMixingCamera : CinemachineVirtualCameraBase
    {
        public const int MaxCameras = 8;

        [Tooltip("The weight of the first tracked camera")]
        public float m_Weight0 = 0.5f;
        [Tooltip("The weight of the second tracked camera")]
        public float m_Weight1 = 0.5f;
        [Tooltip("The weight of the third tracked camera")]
        public float m_Weight2 = 0.5f;
        [Tooltip("The weight of the fourth tracked camera")]
        public float m_Weight3 = 0.5f;
        [Tooltip("The weight of the fifth tracked camera")]
        public float m_Weight4 = 0.5f;
        [Tooltip("The weight of the sixth tracked camera")]
        public float m_Weight5 = 0.5f;
        [Tooltip("The weight of the seventh tracked camera")]
        public float m_Weight6 = 0.5f;
        [Tooltip("The weight of the eighth tracked camera")]
        public float m_Weight7 = 0.5f;

        private CameraState m_State = CameraState.Default;
        private CinemachineVirtualCameraBase[] m_ChildCameras;
        private Dictionary<CinemachineVirtualCameraBase, int> m_indexMap;

        public float GetWeight(int index)
        {
            switch (index)
            {
                case 0: return m_Weight0;
                case 1: return m_Weight1;
                case 2: return m_Weight2;
                case 3: return m_Weight3;
                case 4: return m_Weight4;
                case 5: return m_Weight5;
                case 6: return m_Weight6;
                case 7: return m_Weight7;
                default: return 0f;
            }
        }

        public void SetWeight(int index, float w)
        {
            switch (index)
            {
                case 0: m_Weight0 = w; break;
                case 1: m_Weight1 = w; break;
                case 2: m_Weight2 = w; break;
                case 3: m_Weight3 = w; break;
                case 4: m_Weight4 = w; break;
                case 5: m_Weight5 = w; break;
                case 6: m_Weight6 = w; break;
                case 7: m_Weight7 = w; break;
            }
        }

        public float GetWeight(CinemachineVirtualCameraBase vcam)
        {
            ValidateListOfChildren();
            if (vcam != null && m_indexMap != null && m_indexMap.TryGetValue(vcam, out int index))
                return GetWeight(index);
            return 0f;
        }

        public void SetWeight(CinemachineVirtualCameraBase vcam, float w)
        {
            ValidateListOfChildren();
            if (vcam != null && m_indexMap != null && m_indexMap.TryGetValue(vcam, out int index))
                SetWeight(index, w);
        }

        private ICinemachineCamera LiveChild { get; set; }

        public override CameraState State => m_State;

        public override Transform LookAt { get; set; }
        public override Transform Follow { get; set; }

        public override void OnTargetObjectWarped(Transform target, Vector3 positionDelta)
        {
            ValidateListOfChildren();
            for (int i = 0; i < m_ChildCameras.Length; ++i)
                m_ChildCameras[i].OnTargetObjectWarped(target, positionDelta);
            base.OnTargetObjectWarped(target, positionDelta);
        }

        public override void ForceCameraPosition(Vector3 pos, Quaternion rot)
        {
            ValidateListOfChildren();
            for (int i = 0; i < m_ChildCameras.Length; ++i)
                m_ChildCameras[i].ForceCameraPosition(pos, rot);
            base.ForceCameraPosition(pos, rot);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            InvalidateListOfChildren();
        }

        public void OnTransformChildrenChanged()
        {
            InvalidateListOfChildren();
        }

        protected override void OnValidate()
        {
            base.OnValidate();
            for (int i = 0; i < MaxCameras; ++i)
                SetWeight(i, Mathf.Max(0f, GetWeight(i)));
        }

        public override bool IsLiveChild(ICinemachineCamera vcam, bool dominantChildOnly = false)
        {
            CinemachineVirtualCameraBase[] children = ChildCameras;
            for (int i = 0; i < MaxCameras && i < children.Length; ++i)
            {
                if ((ICinemachineCamera)children[i] == vcam)
                    return GetWeight(i) > 0.0001f && children[i].isActiveAndEnabled;
            }
            return false;
        }

        public CinemachineVirtualCameraBase[] ChildCameras
        {
            get
            {
                ValidateListOfChildren();
                return m_ChildCameras;
            }
        }

        protected void InvalidateListOfChildren()
        {
            m_ChildCameras = null;
            m_indexMap = null;
            LiveChild = null;
        }

        protected void ValidateListOfChildren()
        {
            if (m_ChildCameras != null)
                return;

            m_indexMap = new Dictionary<CinemachineVirtualCameraBase, int>(MaxCameras);
            var list = new List<CinemachineVirtualCameraBase>(MaxCameras);
            var kids = GetComponentsInChildren<CinemachineVirtualCameraBase>(true);
            for (int i = 0; i < kids.Length; ++i)
            {
                if (kids[i].transform.parent == transform)
                {
                    int index = list.Count;
                    list.Add(kids[i]);
                    if (index < MaxCameras)
                        m_indexMap.Add(kids[i], index);
                }
            }
            m_ChildCameras = list.ToArray();
        }

        public override void OnTransitionFromCamera(ICinemachineCamera fromCam, Vector3 worldUp, float deltaTime)
        {
            base.OnTransitionFromCamera(fromCam, worldUp, deltaTime);
            InvokeOnTransitionInExtensions(fromCam, worldUp, deltaTime);
            ValidateListOfChildren();
            for (int i = 0; i < MaxCameras && i < m_ChildCameras.Length; ++i)
            {
                var vcam = m_ChildCameras[i];
                if (vcam.isActiveAndEnabled && GetWeight(i) > 0.0001f)
                    vcam.OnTransitionFromCamera(fromCam, worldUp, deltaTime);
            }
            InternalUpdateCameraState(worldUp, deltaTime);
        }

        public override void InternalUpdateCameraState(Vector3 worldUp, float deltaTime)
        {
            CinemachineVirtualCameraBase[] children = ChildCameras;
            LiveChild = null;
            float highestWeight = 0f;
            float totalWeight = 0f;

            for (int i = 0; i < MaxCameras && i < children.Length; ++i)
            {
                CinemachineVirtualCameraBase vcam = children[i];
                if (vcam != null && vcam.isActiveAndEnabled)
                {
                    float weight = Mathf.Max(0f, GetWeight(i));
                    if (weight > 0.0001f)
                    {
                        vcam.UpdateCameraState(worldUp, deltaTime);
                        totalWeight += weight;
                        if (totalWeight == weight)
                            m_State = vcam.State;
                        else
                            m_State = CameraState.Lerp(m_State, vcam.State, weight / totalWeight);

                        if (weight > highestWeight)
                        {
                            highestWeight = weight;
                            LiveChild = vcam;
                        }
                    }
                }
            }

            InvokePostPipelineStageCallback(this, CinemachineCore.Stage.Finalize, ref m_State, deltaTime);
        }
    }
}
