using System;
using UnityEditor.Build.Pipeline.Interfaces;

namespace UnityEditor.Build.Pipeline.Utilities
{
    internal interface IEditorBuildCallbacks : IContextObject
    {
        void InitializeCallbacks();
        void CleanupCallbacks();
    }

    public class BuildInterfacesWrapper : IDisposable, IEditorBuildCallbacks
    {
        private bool m_Initialized;
        private bool m_Disposed;

        public BuildInterfacesWrapper()
        {
        }

        public void InitializeCallbacks()
        {
            if (m_Initialized)
                return;
            m_Initialized = true;
        }

        public void CleanupCallbacks()
        {
            if (!m_Initialized)
                return;
            m_Initialized = false;
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (m_Disposed)
                return;

            if (disposing)
                CleanupCallbacks();

            m_Disposed = true;
        }
    }
}
