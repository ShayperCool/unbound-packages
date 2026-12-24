// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Runtime.InteropServices;

namespace Unity.Media
{
    /// <summary>
    /// Managed reference handle wrapping a <see cref="GCHandle"/> for passing object references
    /// across native or unmanaged callback boundaries.
    /// </summary>
    public class RefHandle<T> : IDisposable where T : class
    {
        private GCHandle m_Handle;

        public RefHandle()
        {
        }

        public RefHandle(T target)
        {
            if (target != null)
                m_Handle = GCHandle.Alloc(target, GCHandleType.Normal);
        }

        ~RefHandle()
        {
            Dispose(false);
        }

        public bool IsCreated => m_Handle.IsAllocated;

        public T Target
        {
            get => m_Handle.IsAllocated ? (T)m_Handle.Target : null;
            set
            {
                if (m_Handle.IsAllocated)
                    m_Handle.Free();

                if (value != null)
                    m_Handle = GCHandle.Alloc(value, GCHandleType.Normal);
            }
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        public void Dispose(bool disposing)
        {
            if (m_Handle.IsAllocated)
                m_Handle.Free();
        }
    }
}
