// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System.Collections.Generic;
using UnityEngine;

namespace Unity.AI.Navigation
{
    [AddComponentMenu("Navigation/NavMesh Modifier", 32)]
    [DefaultExecutionOrder(-103)]
    [ExecuteAlways]
    [HelpURL(HelpUrls.NavMeshModifier)]
    public class NavMeshModifier : MonoBehaviour
    {
        [SerializeField, HideInInspector]
        byte m_SerializedVersion = 0;

        [SerializeField]
        bool m_OverrideArea;

        [SerializeField]
        int m_Area;

        [SerializeField]
        bool m_OverrideGenerateLinks;

        [SerializeField]
        bool m_GenerateLinks;

        [SerializeField]
        bool m_IgnoreFromBuild;

        [SerializeField]
        bool m_ApplyToChildren = true;

        // Encoding: [-1] = All agents, [] = None, otherwise explicit list of agentTypeIDs.
        [SerializeField]
        List<int> m_AffectedAgents = new List<int>(new[] { -1 });

        static readonly List<NavMeshModifier> s_NavMeshModifiers = new List<NavMeshModifier>();

        public static List<NavMeshModifier> activeModifiers => s_NavMeshModifiers;

        public bool overrideArea
        {
            get => m_OverrideArea;
            set => m_OverrideArea = value;
        }

        public int area
        {
            get => m_Area;
            set => m_Area = value;
        }

        public bool overrideGenerateLinks
        {
            get => m_OverrideGenerateLinks;
            set => m_OverrideGenerateLinks = value;
        }

        public bool generateLinks
        {
            get => m_GenerateLinks;
            set => m_GenerateLinks = value;
        }

        public bool ignoreFromBuild
        {
            get => m_IgnoreFromBuild;
            set => m_IgnoreFromBuild = value;
        }

        public bool applyToChildren
        {
            get => m_ApplyToChildren;
            set => m_ApplyToChildren = value;
        }

        void OnEnable()
        {
            if (!s_NavMeshModifiers.Contains(this))
                s_NavMeshModifiers.Add(this);
        }

        void OnDisable()
        {
            s_NavMeshModifiers.Remove(this);
        }

        public bool AffectsAgentType(int agentTypeID)
        {
            if (m_AffectedAgents == null || m_AffectedAgents.Count == 0)
                return false;

            if (m_AffectedAgents[0] == -1)
                return true;

            int count = m_AffectedAgents.Count;
            for (int i = 0; i < count; i++)
            {
                if (m_AffectedAgents[i] == agentTypeID)
                    return true;
            }

            return false;
        }
    }
}
