// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Unity.AI.Navigation
{
    [AddComponentMenu("Navigation/NavMesh Link", 33)]
    [DefaultExecutionOrder(-101)]
    [ExecuteAlways]
    [HelpURL(HelpUrls.NavMeshLink)]
    public partial class NavMeshLink : MonoBehaviour
    {
        const byte k_CurrentSerializedVersion = 1;

        [SerializeField, HideInInspector]
        byte m_SerializedVersion = k_CurrentSerializedVersion;

        [SerializeField]
        int m_AgentTypeID;

        [SerializeField]
        Vector3 m_StartPoint = new Vector3(0.0f, 0.0f, -2.5f);

        [SerializeField]
        Vector3 m_EndPoint = new Vector3(0.0f, 0.0f, 2.5f);

        [SerializeField]
        Transform m_StartTransform;

        [SerializeField]
        Transform m_EndTransform;

        [SerializeField]
        bool m_Activated = true;

        [SerializeField]
        float m_Width;

        [SerializeField, Min(0)]
        float m_CostModifier = -1.0f;

        [SerializeField]
        bool m_IsOverridingCost = false;

        [SerializeField]
        bool m_Bidirectional = true;

        [SerializeField]
        bool m_AutoUpdatePosition;

        [SerializeField]
        int m_Area;

        NavMeshLinkInstance m_LinkInstance;
        bool m_HasLinkInstance;
        Vector3 m_LastPosition = Vector3.zero;
        Quaternion m_LastRotation = Quaternion.identity;
        Vector3 m_LastStartTransformPosition = Vector3.zero;
        Vector3 m_LastEndTransformPosition = Vector3.zero;
        bool m_HasTrackedStartTransform;
        bool m_HasTrackedEndTransform;

        static readonly List<NavMeshLink> s_Tracked = new List<NavMeshLink>();

        public int agentTypeID
        {
            get => m_AgentTypeID;
            set
            {
                m_AgentTypeID = value;
                UpdateLink();
            }
        }

        public Vector3 startPoint
        {
            get => m_StartPoint;
            set
            {
                m_StartPoint = value;
                UpdateLink();
            }
        }

        public Vector3 endPoint
        {
            get => m_EndPoint;
            set
            {
                m_EndPoint = value;
                UpdateLink();
            }
        }

        public Transform startTransform
        {
            get => m_StartTransform;
            set
            {
                m_StartTransform = value;
                UpdateLink();
            }
        }

        public Transform endTransform
        {
            get => m_EndTransform;
            set
            {
                m_EndTransform = value;
                UpdateLink();
            }
        }

        public bool activated
        {
            get => m_Activated;
            set
            {
                m_Activated = value;
                if (m_HasLinkInstance)
                    NavMesh.SetLinkActive(m_LinkInstance, m_Activated);
            }
        }

        public float width
        {
            get => m_Width;
            set
            {
                m_Width = value;
                UpdateLink();
            }
        }

        public float costModifier
        {
            get
            {
                if (m_SerializedVersion == 0)
                    return m_CostModifier;
                return m_IsOverridingCost ? m_CostModifier : -Mathf.Abs(m_CostModifier);
            }
            set
            {
                m_SerializedVersion = k_CurrentSerializedVersion;
                if (value >= 0.0f)
                {
                    m_IsOverridingCost = true;
                    m_CostModifier = value;
                }
                else
                {
                    m_IsOverridingCost = false;
                    m_CostModifier = Mathf.Abs(value);
                }
                UpdateLink();
            }
        }

        public bool bidirectional
        {
            get => m_Bidirectional;
            set
            {
                m_Bidirectional = value;
                UpdateLink();
            }
        }

        public bool autoUpdate
        {
            get => m_AutoUpdatePosition;
            set => SetAutoUpdate(value);
        }

        public int area
        {
            get => m_Area;
            set
            {
                m_Area = value;
                UpdateLink();
            }
        }

        public bool occupied => m_HasLinkInstance && NavMesh.IsLinkOccupied(m_LinkInstance);

        void Awake()
        {
            UpgradeVersionIfNeeded();
        }

        void OnEnable()
        {
            UpgradeVersionIfNeeded();
            AddLink();
            if (m_AutoUpdatePosition && m_HasLinkInstance)
                AddTracking(this);
        }

        void OnDisable()
        {
            RemoveTracking(this);
            RemoveLink();
        }

        void OnDidApplyAnimationProperties()
        {
            UpdateLink();
        }

#if UNITY_EDITOR
        void OnValidate()
        {
            UpgradeVersionIfNeeded();
            m_Width = Mathf.Max(0.0f, m_Width);

            if (isActiveAndEnabled)
            {
                UpdateLink();
                if (m_AutoUpdatePosition)
                    AddTracking(this);
                else
                    RemoveTracking(this);
            }
        }
#endif

        public void UpdateLink()
        {
            RemoveLink();
            if (isActiveAndEnabled)
                AddLink();
        }

        void UpgradeVersionIfNeeded()
        {
            if (m_SerializedVersion == 0)
            {
                if (m_CostModifier >= 0.0f)
                {
                    m_IsOverridingCost = true;
                }
                else
                {
                    m_IsOverridingCost = false;
                    m_CostModifier = Mathf.Abs(m_CostModifier);
                }
                m_SerializedVersion = k_CurrentSerializedVersion;
            }
        }

        void RemoveLink()
        {
            if (m_HasLinkInstance)
            {
                NavMesh.RemoveLink(m_LinkInstance);
                m_LinkInstance = default;
                m_HasLinkInstance = false;
            }
        }

        void AddLink()
        {
            if (m_HasLinkInstance)
                return;

            Vector3 pos = transform.position;
            Quaternion rot = transform.rotation;
            Quaternion invRot = Quaternion.Inverse(rot);

            Vector3 localStart;
            if (m_StartTransform != null)
            {
                Vector3 startWorld = m_StartTransform.position;
                localStart = invRot * (startWorld - pos);
                m_LastStartTransformPosition = startWorld;
                m_HasTrackedStartTransform = true;
            }
            else
            {
                localStart = m_StartPoint;
                m_HasTrackedStartTransform = false;
            }

            Vector3 localEnd;
            if (m_EndTransform != null)
            {
                Vector3 endWorld = m_EndTransform.position;
                localEnd = invRot * (endWorld - pos);
                m_LastEndTransformPosition = endWorld;
                m_HasTrackedEndTransform = true;
            }
            else
            {
                localEnd = m_EndPoint;
                m_HasTrackedEndTransform = false;
            }

            var linkData = new NavMeshLinkData
            {
                startPosition = localStart,
                endPosition = localEnd,
                width = m_Width,
                costModifier = costModifier,
                bidirectional = m_Bidirectional,
                area = m_Area,
                agentTypeID = m_AgentTypeID,
            };

            m_LinkInstance = NavMesh.AddLink(linkData, pos, rot);
            m_HasLinkInstance = true;
            NavMesh.SetLinkOwner(m_LinkInstance, this);
            if (!m_Activated)
                NavMesh.SetLinkActive(m_LinkInstance, false);

            m_LastPosition = pos;
            m_LastRotation = rot;
        }

        void SetAutoUpdate(bool value)
        {
            if (m_AutoUpdatePosition == value)
                return;

            m_AutoUpdatePosition = value;
            if (value)
            {
                if (isActiveAndEnabled)
                    AddTracking(this);
            }
            else
            {
                RemoveTracking(this);
            }
        }

        bool HasTransformChanged()
        {
            if (m_LastPosition != transform.position || m_LastRotation != transform.rotation)
                return true;

            bool hasStart = m_StartTransform != null;
            if (hasStart != m_HasTrackedStartTransform)
                return true;
            if (hasStart && m_LastStartTransformPosition != m_StartTransform.position)
                return true;

            bool hasEnd = m_EndTransform != null;
            if (hasEnd != m_HasTrackedEndTransform)
                return true;
            if (hasEnd && m_LastEndTransformPosition != m_EndTransform.position)
                return true;

            return false;
        }

        static void AddTracking(NavMeshLink link)
        {
            if (s_Tracked.Count == 0)
                NavMesh.onPreUpdate += UpdateTrackedInstances;

            if (!s_Tracked.Contains(link))
                s_Tracked.Add(link);
        }

        static void RemoveTracking(NavMeshLink link)
        {
            if (s_Tracked.Remove(link) && s_Tracked.Count == 0)
                NavMesh.onPreUpdate -= UpdateTrackedInstances;
        }

        static void UpdateTrackedInstances()
        {
            for (int i = s_Tracked.Count - 1; i >= 0; i--)
            {
                var link = s_Tracked[i];
                if (link == null)
                {
                    s_Tracked.RemoveAt(i);
                    continue;
                }

                if (link.HasTransformChanged())
                    link.UpdateLink();
            }

            if (s_Tracked.Count == 0)
                NavMesh.onPreUpdate -= UpdateTrackedInstances;
        }
    }
}
