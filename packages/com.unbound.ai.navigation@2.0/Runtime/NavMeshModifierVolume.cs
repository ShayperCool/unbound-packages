// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System.Collections.Generic;
using UnityEngine;

namespace Unity.AI.Navigation
{
    [AddComponentMenu("Navigation/NavMesh Modifier Volume", 31)]
    [ExecuteAlways]
    [HelpURL(HelpUrls.NavMeshModifierVolume)]
    public class NavMeshModifierVolume : MonoBehaviour
    {
        [SerializeField, HideInInspector]
        byte m_SerializedVersion = 0;

        [SerializeField]
        Vector3 m_Size = new Vector3(4.0f, 3.0f, 4.0f);

        [SerializeField]
        Vector3 m_Center = new Vector3(0.0f, 1.0f, 0.0f);

        [SerializeField]
        int m_Area;

        // Encoding: [-1] = All agents, [] = None, otherwise explicit list of agentTypeIDs.
        [SerializeField]
        List<int> m_AffectedAgents = new List<int>(new[] { -1 });

        static readonly List<NavMeshModifierVolume> s_NavMeshModifiers = new List<NavMeshModifierVolume>();

        public static List<NavMeshModifierVolume> activeModifiers => s_NavMeshModifiers;

        public Vector3 size
        {
            get => m_Size;
            set => m_Size = value;
        }

        public Vector3 center
        {
            get => m_Center;
            set => m_Center = value;
        }

        public int area
        {
            get => m_Area;
            set => m_Area = value;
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
