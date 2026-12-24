using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.ResourceManagement.Util
{
    [ExecuteInEditMode]
    public abstract class ComponentSingleton<T> : MonoBehaviour where T : ComponentSingleton<T>
    {
        private static T s_Instance;

        public static bool Exists => s_Instance != null;

        public static T Instance
        {
            get
            {
                if (s_Instance == null)
                {
                    s_Instance = FindInstance() ?? CreateNewSingleton();
                }
                return s_Instance;
            }
        }

        private static T FindInstance()
        {
#if UNITY_2023_1_OR_NEWER
            return FindFirstObjectByType<T>();
#else
            return FindObjectOfType<T>();
#endif
        }

        protected virtual string GetGameObjectName() => typeof(T).Name;

        private static T CreateNewSingleton()
        {
            var go = new GameObject();
            if (Application.isPlaying)
            {
                DontDestroyOnLoad(go);
            }
            else
            {
                go.hideFlags = HideFlags.HideAndDontSave;
            }
            var comp = go.AddComponent<T>();
            go.name = comp.GetGameObjectName();
            return comp;
        }

        private void Awake()
        {
            if (s_Instance != null && s_Instance != this)
            {
                DestroyImmediate(gameObject);
                return;
            }
            s_Instance = (T)this;
            if (Application.isPlaying)
                DontDestroyOnLoad(gameObject);
        }

        public static void DestroySingleton()
        {
            if (Exists)
            {
                var inst = s_Instance;
                s_Instance = null;
                if (inst != null && inst.gameObject != null)
                {
                    if (Application.isPlaying)
                        Destroy(inst.gameObject);
                    else
                        DestroyImmediate(inst.gameObject);
                }
            }
        }
    }

    internal class DelayedActionManager : ComponentSingleton<DelayedActionManager>
    {
        private struct DelegateInfo
        {
            private static int s_Id;
            public int Id;
            public Delegate Target;
            public object[] Args;
            public float InvocationTime;

            public DelegateInfo(Delegate d, float invocationTime, params object[] p)
            {
                Id = s_Id++;
                Target = d;
                Args = p;
                InvocationTime = invocationTime;
            }

            public void Invoke()
            {
                try
                {
                    Target?.DynamicInvoke(Args);
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                }
            }
        }

        private readonly List<DelegateInfo> m_Actions = new List<DelegateInfo>();
        private bool m_DestroyOnCompletion;

        public static bool IsActive => Exists && Instance.m_Actions.Count > 0;

        public static void AddAction(Delegate action, float delay = 0f, params object[] parameters)
        {
            Instance.AddActionInternal(action, delay, parameters);
        }

        public static void Clear()
        {
            if (Exists)
                Instance.m_Actions.Clear();
        }

        private void AddActionInternal(Delegate action, float delay, params object[] parameters)
        {
            var info = new DelegateInfo(action, Time.unscaledTime + delay, parameters);
            m_Actions.Add(info);
        }

        public static bool Wait(float timeout = 0f, float timeAdvanceAmount = 0f)
        {
            if (!IsActive)
                return true;
            Instance.UpdateActions(Time.unscaledTime + timeout + timeAdvanceAmount);
            return Instance.m_Actions.Count == 0;
        }

        private void LateUpdate()
        {
            UpdateActions(Time.unscaledTime);
            if (m_DestroyOnCompletion && m_Actions.Count == 0)
                DestroySingleton();
        }

        private void UpdateActions(float now)
        {
            for (int i = m_Actions.Count - 1; i >= 0; i--)
            {
                if (m_Actions[i].InvocationTime <= now)
                {
                    var item = m_Actions[i];
                    m_Actions.RemoveAt(i);
                    item.Invoke();
                }
            }
        }
    }
}
