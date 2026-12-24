// Clean-room Unbound UGUI Misc helpers (MIT License)
using UnityEngine;

namespace UnityEngine.UI
{
    internal static class Misc
    {
        public static void Destroy(Object obj)
        {
            if (obj != null)
            {
                if (Application.isPlaying)
                {
                    if (obj is GameObject go)
                        go.transform.parent = null;
                    Object.Destroy(obj);
                }
                else
                {
                    Object.DestroyImmediate(obj);
                }
            }
        }

        public static void DestroyImmediate(Object obj)
        {
            if (obj != null)
            {
                if (Application.isEditor)
                    Object.DestroyImmediate(obj);
                else
                    Object.Destroy(obj);
            }
        }
    }
}
