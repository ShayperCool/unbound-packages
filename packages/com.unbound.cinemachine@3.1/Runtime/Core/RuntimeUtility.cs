using UnityEngine;

namespace Unity.Cinemachine
{
    public static partial class RuntimeUtility
    {
#if CINEMACHINE_PHYSICS
        private static RaycastHit[] s_HitBuffer = new RaycastHit[16];
        private static SphereCollider s_ScratchCollider;
        private static GameObject s_ScratchColliderGo;
#endif

        public static void DestroyObject(Object obj)
        {
            if (obj != null)
            {
#if UNITY_EDITOR
                if (Application.isPlaying)
                    Object.Destroy(obj);
                else
                    Object.DestroyImmediate(obj);
#else
                Object.Destroy(obj);
#endif
            }
        }

        public static bool IsPrefab(GameObject gameObject)
        {
            if (gameObject == null)
                return false;
            return !gameObject.scene.IsValid();
        }

        public static AnimationCurve NormalizeCurve(AnimationCurve curve, bool normalizeX, bool normalizeY)
        {
            if (curve == null || curve.length == 0)
                return curve;

            Keyframe[] keys = curve.keys;
            float minT = keys[0].time;
            float maxT = keys[keys.Length - 1].time;
            float rangeT = maxT - minT;

            float minV = float.MaxValue;
            float maxV = float.MinValue;
            for (int i = 0; i < keys.Length; i++)
            {
                if (keys[i].value < minV) minV = keys[i].value;
                if (keys[i].value > maxV) maxV = keys[i].value;
            }
            float rangeV = maxV - minV;

            for (int i = 0; i < keys.Length; i++)
            {
                if (normalizeX && rangeT > 0.0001f)
                    keys[i].time = (keys[i].time - minT) / rangeT;
                if (normalizeY && rangeV > 0.0001f)
                    keys[i].value = (keys[i].value - minV) / rangeV;
            }
            return new AnimationCurve(keys);
        }

#if CINEMACHINE_PHYSICS
        public static bool RaycastIgnoreTag(Ray ray, out RaycastHit hitInfo, float rayLength, int layerMask, in string ignoreTag)
        {
            if (string.IsNullOrEmpty(ignoreTag))
                return Physics.Raycast(ray, out hitInfo, rayLength, layerMask, QueryTriggerInteraction.Ignore);

            int count = Physics.RaycastNonAlloc(ray, s_HitBuffer, rayLength, layerMask, QueryTriggerInteraction.Ignore);
            float bestDist = float.MaxValue;
            int bestIdx = -1;
            for (int i = 0; i < count; i++)
            {
                var col = s_HitBuffer[i].collider;
                if (col != null && !col.CompareTag(ignoreTag) && s_HitBuffer[i].distance < bestDist)
                {
                    bestDist = s_HitBuffer[i].distance;
                    bestIdx = i;
                }
            }
            if (bestIdx >= 0)
            {
                hitInfo = s_HitBuffer[bestIdx];
                return true;
            }
            hitInfo = default;
            return false;
        }

        public static bool SphereCastIgnoreTag(Ray ray, float radius, out RaycastHit hitInfo, float rayLength, int layerMask, in string ignoreTag)
        {
            if (string.IsNullOrEmpty(ignoreTag))
                return Physics.SphereCast(ray, radius, out hitInfo, rayLength, layerMask, QueryTriggerInteraction.Ignore);

            int count = Physics.SphereCastNonAlloc(ray, radius, s_HitBuffer, rayLength, layerMask, QueryTriggerInteraction.Ignore);
            float bestDist = float.MaxValue;
            int bestIdx = -1;
            for (int i = 0; i < count; i++)
            {
                var col = s_HitBuffer[i].collider;
                if (col != null && !col.CompareTag(ignoreTag) && s_HitBuffer[i].distance < bestDist)
                {
                    bestDist = s_HitBuffer[i].distance;
                    bestIdx = i;
                }
            }
            if (bestIdx >= 0)
            {
                hitInfo = s_HitBuffer[bestIdx];
                return true;
            }
            hitInfo = default;
            return false;
        }

        public static SphereCollider GetScratchCollider()
        {
            if (s_ScratchColliderGo == null)
            {
                s_ScratchColliderGo = new GameObject("CinemachineScratchCollider");
                s_ScratchColliderGo.hideFlags = HideFlags.HideAndDontSave;
                s_ScratchColliderGo.layer = 2; // Ignore Raycast
                s_ScratchCollider = s_ScratchColliderGo.AddComponent<SphereCollider>();
                s_ScratchCollider.isTrigger = true;
                s_ScratchCollider.enabled = false;
            }
            return s_ScratchCollider;
        }
#endif

        public static void DestroyScratchCollider()
        {
#if CINEMACHINE_PHYSICS
            if (s_ScratchColliderGo != null)
            {
                DestroyObject(s_ScratchColliderGo);
                s_ScratchColliderGo = null;
                s_ScratchCollider = null;
            }
#endif
        }
    }
}
