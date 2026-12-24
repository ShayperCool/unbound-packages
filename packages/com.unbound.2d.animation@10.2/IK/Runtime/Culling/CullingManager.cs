using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.U2D.IK
{
    internal class CullingManager : ScriptableObject
    {
        private static CullingManager s_Instance;

        private readonly HashSet<IKManager2D> m_Managers = new HashSet<IKManager2D>();
        private readonly BaseCullingStrategy m_Strategy = new AlwaysUpdateCullingStrategy();

        public static bool hasInstance => s_Instance != null;

        public static CullingManager instance
        {
            get
            {
                if (s_Instance == null)
                {
                    s_Instance = CreateInstance<CullingManager>();
                    s_Instance.hideFlags = HideFlags.HideAndDontSave;
                }
                return s_Instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            if (s_Instance != null)
            {
                s_Instance.m_Managers.Clear();
                DestroyImmediate(s_Instance);
                s_Instance = null;
            }
        }

        public void Register(IKManager2D manager)
        {
            if (manager == null)
                return;
            m_Managers.Add(manager);
            m_Strategy.AddRequestingObject(manager.GetInstanceID());
        }

        public void Unregister(IKManager2D manager)
        {
            if (ReferenceEquals(manager, null))
                return;
            m_Managers.Remove(manager);
            m_Strategy.RemoveRequestingObject(manager.GetInstanceID());
        }

        public bool IsVisible(IKManager2D manager)
        {
            if (manager == null)
                return false;
            return m_Strategy.AreBonesVisible(manager.GetInstanceID());
        }
    }
}
