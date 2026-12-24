using System;
using System.Collections.Generic;

public class DelegateList<T>
{
    private readonly Func<Action<T>, LinkedListNode<Action<T>>> m_AcquireFunc;
    private readonly Action<LinkedListNode<Action<T>>> m_ReleaseFunc;
    private LinkedList<Action<T>> m_Callbacks;
    private bool m_Invoking;

    public DelegateList(Func<Action<T>, LinkedListNode<Action<T>>> acquireFunc, Action<LinkedListNode<Action<T>>> releaseFunc)
    {
        m_AcquireFunc = acquireFunc ?? throw new ArgumentNullException(nameof(acquireFunc));
        m_ReleaseFunc = releaseFunc ?? throw new ArgumentNullException(nameof(releaseFunc));
    }

    public int Count => m_Callbacks == null ? 0 : m_Callbacks.Count;

    public void Add(Action<T> action)
    {
        if (action == null)
            return;
        var node = m_AcquireFunc(action);
        if (m_Callbacks == null)
            m_Callbacks = new LinkedList<Action<T>>();
        m_Callbacks.AddLast(node);
    }

    public void Remove(Action<T> action)
    {
        if (m_Callbacks == null || action == null)
            return;
        var node = m_Callbacks.First;
        while (node != null)
        {
            if (node.Value == action)
            {
                if (m_Invoking)
                {
                    node.Value = null;
                }
                else
                {
                    m_Callbacks.Remove(node);
                    m_ReleaseFunc(node);
                }
                return;
            }
            node = node.Next;
        }
    }

    public void Invoke(T res)
    {
        if (m_Callbacks == null || m_Callbacks.Count == 0)
            return;
        m_Invoking = true;
        var node = m_Callbacks.First;
        while (node != null)
        {
            var next = node.Next;
            var cb = node.Value;
            if (cb != null)
            {
                try
                {
                    cb(res);
                }
                catch (Exception ex)
                {
                    UnityEngine.Debug.LogException(ex);
                }
            }
            node = next;
        }
        m_Invoking = false;
        var cur = m_Callbacks.First;
        while (cur != null)
        {
            var next = cur.Next;
            if (cur.Value == null)
            {
                m_Callbacks.Remove(cur);
                m_ReleaseFunc(cur);
            }
            cur = next;
        }
    }

    public void Clear()
    {
        if (m_Callbacks == null)
            return;
        var node = m_Callbacks.First;
        while (node != null)
        {
            var next = node.Next;
            m_Callbacks.Remove(node);
            m_ReleaseFunc(node);
            node = next;
        }
    }

    public static DelegateList<T> CreateWithGlobalCache()
    {
        return new DelegateList<T>(GlobalLinkedListNodeCache<Action<T>>.Acquire, GlobalLinkedListNodeCache<Action<T>>.Release);
    }
}

internal static class GlobalLinkedListNodeCache<T>
{
    private static UnityEngine.ResourceManagement.Util.LinkedListNodeCache<T> s_Cache;

    public static LinkedListNode<T> Acquire(T val)
    {
        if (s_Cache == null)
            s_Cache = new UnityEngine.ResourceManagement.Util.LinkedListNodeCache<T>();
        return s_Cache.Acquire(val);
    }

    public static void Release(LinkedListNode<T> node)
    {
        s_Cache?.Release(node);
    }
}
