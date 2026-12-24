using UnityEngine;

namespace UnityEditor.TerrainTools
{
    internal abstract class FractalType<T> : ScriptableObject where T : FractalType<T>
    {
        private static T s_Instance;
        public static T instance
        {
            get
            {
                if (s_Instance == null)
                {
                    s_Instance = CreateInstance<T>();
                    if (s_Instance != null)
                        s_Instance.hideFlags = HideFlags.HideAndDontSave;
                }
                return s_Instance;
            }
        }

        public abstract string GetName();
        public virtual void SetupMaterial(Material mat, string serializedParams) { }
    }
}
