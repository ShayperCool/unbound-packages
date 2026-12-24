using UnityEditor;
using UnityEngine;

namespace UnityEditor.U2D.IK
{
    internal class IKEditorManager : ScriptableObject
    {
        private static IKEditorManager s_Instance;

        public static IKEditorManager instance
        {
            get
            {
                if (s_Instance == null)
                {
                    s_Instance = CreateInstance<IKEditorManager>();
                    s_Instance.hideFlags = HideFlags.HideAndDontSave;
                }
                return s_Instance;
            }
        }
    }
}
