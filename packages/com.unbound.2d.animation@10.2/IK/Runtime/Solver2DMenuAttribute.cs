using System;
using UnityEngine.Scripting.APIUpdating;

namespace UnityEngine.U2D.IK
{
    [AttributeUsage(AttributeTargets.Class)]
    [MovedFrom("UnityEngine.Experimental.U2D.IK")]
    public sealed class Solver2DMenuAttribute : Attribute
    {
        private readonly string m_MenuPath;

        public string menuPath => m_MenuPath;

        public Solver2DMenuAttribute(string _menuPath)
        {
            m_MenuPath = _menuPath;
        }
    }
}
