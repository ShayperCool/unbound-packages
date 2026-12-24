// Clean-room XRLayout implementation (zero-alloc pooled pass list per frame).
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.Experimental.Rendering
{
    public partial class XRLayout
    {
        private readonly List<(Camera, XRPass)> m_ActivePasses = new List<(Camera, XRPass)>(8);

        public XRLayout() { }

        internal void Clear()
        {
            m_ActivePasses.Clear();
        }

        public void AddCamera(Camera camera, bool enableXR)
        {
            if (camera == null)
                return;
            m_ActivePasses.Add((camera, XRSystem.emptyPass));
        }

        public List<(Camera, XRPass)> GetActivePasses()
        {
            return m_ActivePasses;
        }

        public void ReconfigurePass(XRPass xrPass, Camera camera) { }
    }
}
