using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.U2D.Common.Path
{
    internal class MultipleEditablePathController : EditablePathController
    {
        private readonly List<IEditablePath> m_Paths = new List<IEditablePath>();

        public void AddPath(IEditablePath path)
        {
            if (path != null && !m_Paths.Contains(path))
                m_Paths.Add(path);
        }

        public void ClearPaths()
        {
            m_Paths.Clear();
        }
    }
}
