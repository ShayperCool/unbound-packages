// Clean-room Unbound TMP FastAction (MIT License)
using System;
using System.Collections.Generic;

namespace TMPro
{
    public partial class FastAction
    {
        private readonly LinkedList<Action> m_Delegates = new LinkedList<Action>();
        private readonly Dictionary<Action, LinkedListNode<Action>> m_Lookup = new Dictionary<Action, LinkedListNode<Action>>();

        public void Add(Action rhs)
        {
            if (rhs == null || m_Lookup.ContainsKey(rhs)) return;
            m_Lookup[rhs] = m_Delegates.AddLast(rhs);
        }

        public void Remove(Action rhs)
        {
            if (rhs != null && m_Lookup.TryGetValue(rhs, out var node))
            {
                m_Lookup.Remove(rhs);
                m_Delegates.Remove(node);
            }
        }

        public void Call()
        {
            var node = m_Delegates.First;
            while (node != null)
            {
                var next = node.Next;
                node.Value();
                node = next;
            }
        }
    }

    public partial class FastAction<A>
    {
        private readonly LinkedList<Action<A>> m_Delegates = new LinkedList<Action<A>>();
        private readonly Dictionary<Action<A>, LinkedListNode<Action<A>>> m_Lookup = new Dictionary<Action<A>, LinkedListNode<Action<A>>>();

        public void Add(Action<A> rhs)
        {
            if (rhs == null || m_Lookup.ContainsKey(rhs)) return;
            m_Lookup[rhs] = m_Delegates.AddLast(rhs);
        }

        public void Remove(Action<A> rhs)
        {
            if (rhs != null && m_Lookup.TryGetValue(rhs, out var node))
            {
                m_Lookup.Remove(rhs);
                m_Delegates.Remove(node);
            }
        }

        public void Call(A a)
        {
            var node = m_Delegates.First;
            while (node != null)
            {
                var next = node.Next;
                node.Value(a);
                node = next;
            }
        }
    }

    public partial class FastAction<A, B>
    {
        private readonly LinkedList<Action<A, B>> m_Delegates = new LinkedList<Action<A, B>>();
        private readonly Dictionary<Action<A, B>, LinkedListNode<Action<A, B>>> m_Lookup = new Dictionary<Action<A, B>, LinkedListNode<Action<A, B>>>();

        public void Add(Action<A, B> rhs)
        {
            if (rhs == null || m_Lookup.ContainsKey(rhs)) return;
            m_Lookup[rhs] = m_Delegates.AddLast(rhs);
        }

        public void Remove(Action<A, B> rhs)
        {
            if (rhs != null && m_Lookup.TryGetValue(rhs, out var node))
            {
                m_Lookup.Remove(rhs);
                m_Delegates.Remove(node);
            }
        }

        public void Call(A a, B b)
        {
            var node = m_Delegates.First;
            while (node != null)
            {
                var next = node.Next;
                node.Value(a, b);
                node = next;
            }
        }
    }

    public partial class FastAction<A, B, C>
    {
        private readonly LinkedList<Action<A, B, C>> m_Delegates = new LinkedList<Action<A, B, C>>();
        private readonly Dictionary<Action<A, B, C>, LinkedListNode<Action<A, B, C>>> m_Lookup = new Dictionary<Action<A, B, C>, LinkedListNode<Action<A, B, C>>>();

        public void Add(Action<A, B, C> rhs)
        {
            if (rhs == null || m_Lookup.ContainsKey(rhs)) return;
            m_Lookup[rhs] = m_Delegates.AddLast(rhs);
        }

        public void Remove(Action<A, B, C> rhs)
        {
            if (rhs != null && m_Lookup.TryGetValue(rhs, out var node))
            {
                m_Lookup.Remove(rhs);
                m_Delegates.Remove(node);
            }
        }

        public void Call(A a, B b, C c)
        {
            var node = m_Delegates.First;
            while (node != null)
            {
                var next = node.Next;
                node.Value(a, b, c);
                node = next;
            }
        }
    }
}
