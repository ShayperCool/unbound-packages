// Clean-room Unbound UGUI pooling and domain-reload utilities (MIT License)
using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.UI
{
    internal static class UguiListPool<T>
    {
        private static readonly Stack<List<T>> s_Pool = new Stack<List<T>>(16);

        public static List<T> Get()
        {
            if (s_Pool.Count > 0)
            {
                var list = s_Pool.Pop();
                list.Clear();
                return list;
            }
            return new List<T>(8);
        }

        public static void Release(List<T> list)
        {
            if (list == null) return;
            list.Clear();
            if (s_Pool.Count < 64)
                s_Pool.Push(list);
        }
    }

    internal sealed class UguiObjectPool<T> where T : new()
    {
        private readonly Stack<T> m_Stack = new Stack<T>(16);
        private readonly Action<T> m_OnGet;
        private readonly Action<T> m_OnRelease;

        public UguiObjectPool(Action<T> onGet = null, Action<T> onRelease = null)
        {
            m_OnGet = onGet;
            m_OnRelease = onRelease;
        }

        public T Get()
        {
            T element = m_Stack.Count == 0 ? new T() : m_Stack.Pop();
            m_OnGet?.Invoke(element);
            return element;
        }

        public void Release(T element)
        {
            if (element == null) return;
            m_OnRelease?.Invoke(element);
            if (m_Stack.Count < 128)
                m_Stack.Push(element);
        }
    }

    internal static class UguiDomainReloadReset
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticRegistries()
        {
            EventSystems.EventSystem.ResetStaticsForDomainReload();
            EventSystems.RaycasterManager.ResetStaticsForDomainReload();
            CanvasUpdateRegistry.ResetStaticsForDomainReload();
            GraphicRegistry.ResetStaticsForDomainReload();
            ClipperRegistry.ResetStaticsForDomainReload();
            Selectable.ResetStaticsForDomainReload();
            StencilMaterial.ResetStaticsForDomainReload();
            FontUpdateTracker.ResetStaticsForDomainReload();
            Image.ResetStaticsForDomainReload();
        }
    }
}
