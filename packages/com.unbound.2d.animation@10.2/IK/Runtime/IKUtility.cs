using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace UnityEngine.U2D.IK
{
    [MovedFrom("UnityEngine.Experimental.U2D.IK")]
    public class IKUtility
    {
        public static bool IsDescendentOf(Transform transform, Transform ancestor)
        {
            if (transform == null || ancestor == null)
                return false;

            Transform cur = transform.parent;
            while (cur != null)
            {
                if (cur == ancestor)
                    return true;
                cur = cur.parent;
            }
            return false;
        }

        public static int GetAncestorCount(Transform transform)
        {
            if (transform == null)
                return 0;

            int count = 0;
            Transform cur = transform.parent;
            while (cur != null)
            {
                count++;
                cur = cur.parent;
            }
            return count;
        }

        public static int GetMaxChainCount(IKChain2D chain)
        {
            if (chain == null || chain.effector == null)
                return 0;

            return GetAncestorCount(chain.effector) + 1;
        }
    }
}
