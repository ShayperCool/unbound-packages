using UnityEngine;

namespace UnityEngine.U2D.Animation
{
    internal static class SpriteSkinHelpers
    {
        public static bool IsTransformValid(Transform[] transforms)
        {
            if (transforms == null || transforms.Length == 0)
                return false;
            for (int i = 0; i < transforms.Length; i++)
            {
                if (transforms[i] == null)
                    return false;
            }
            return true;
        }
    }
}
