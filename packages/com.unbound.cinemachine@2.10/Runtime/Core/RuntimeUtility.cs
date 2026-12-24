// MIT License - Copyright (c) 2026 Unbound Contributors
using UnityEngine;

namespace Cinemachine
{
    [DocumentationSorting(DocumentationSortingAttribute.Level.Undoc)]
    public static class RuntimeUtility
    {
        public static void DestroyObject(UnityEngine.Object obj)
        {
            if (obj != null)
            {
#if UNITY_EDITOR
                if (Application.isPlaying)
                    UnityEngine.Object.Destroy(obj);
                else
                    UnityEngine.Object.DestroyImmediate(obj);
#else
                UnityEngine.Object.Destroy(obj);
#endif
            }
        }

        public static bool IsPrefab(GameObject gameObject)
        {
#if UNITY_EDITOR
            return UnityEditor.PrefabUtility.GetPrefabInstanceStatus(gameObject) != UnityEditor.PrefabInstanceStatus.NotAPrefab;
#else
            return false;
#endif
        }

#if CINEMACHINE_PHYSICS
        private static RaycastHit[] s_HitBuffer = new RaycastHit[16];
        private static int[] s_PenetrationIndexBuffer;
        private static SphereCollider s_ScratchCollider;
        private static GameObject s_ScratchColliderGameObject;

        public static bool RaycastIgnoreTag(Ray ray, out RaycastHit hitInfo, float rayLength, int layerMask, in string ignoreTag)
        {
            if (string.IsNullOrEmpty(ignoreTag))
            {
                if (Physics.Raycast(ray, out hitInfo, rayLength, layerMask, QueryTriggerInteraction.Ignore))
                    return true;
                return false;
            }

            int closestHit = -1;
            int numHits = Physics.RaycastNonAlloc(ray, s_HitBuffer, rayLength, layerMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < numHits; ++i)
            {
                if (s_HitBuffer[i].collider != null && s_HitBuffer[i].collider.CompareTag(ignoreTag))
                    continue;
                if (closestHit < 0 || s_HitBuffer[i].distance < s_HitBuffer[closestHit].distance)
                    closestHit = i;
            }
            if (closestHit >= 0)
            {
                hitInfo = s_HitBuffer[closestHit];
                return true;
            }
            hitInfo = default;
            return false;
        }

        public static bool SphereCastIgnoreTag(Vector3 rayStart, float radius, Vector3 dir, out RaycastHit hitInfo, float rayLength, int layerMask, in string ignoreTag)
        {
            if (radius < 0.0001f)
                return RaycastIgnoreTag(new Ray(rayStart, dir), out hitInfo, rayLength, layerMask, ignoreTag);

            int closestHit = -1;
            int numHits = Physics.SphereCastNonAlloc(rayStart, radius, dir, s_HitBuffer, rayLength, layerMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < numHits; ++i)
            {
                var hit = s_HitBuffer[i];
                if (hit.collider == null)
                    continue;
                if (!string.IsNullOrEmpty(ignoreTag) && hit.collider.CompareTag(ignoreTag))
                    continue;
                if (hit.distance == 0f && hit.normal == -dir)
                {
                    // Starting inside collider: check closest point
                    if (closestHit < 0)
                        closestHit = i;
                    continue;
                }
                if (closestHit < 0 || hit.distance < s_HitBuffer[closestHit].distance)
                    closestHit = i;
            }
            if (closestHit >= 0)
            {
                hitInfo = s_HitBuffer[closestHit];
                return true;
            }
            hitInfo = default;
            return false;
        }

        internal static SphereCollider GetScratchCollider()
        {
            if (s_ScratchColliderGameObject == null)
            {
                s_ScratchColliderGameObject = new GameObject("CinemachineScratchCollider");
                s_ScratchColliderGameObject.hideFlags = HideFlags.HideAndDontSave;
                s_ScratchColliderGameObject.transform.position = Vector3.zero;
                s_ScratchColliderGameObject.SetActive(true);
                s_ScratchCollider = s_ScratchColliderGameObject.AddComponent<SphereCollider>();
                s_ScratchCollider.isTrigger = true;
                var rb = s_ScratchColliderGameObject.AddComponent<Rigidbody>();
                rb.detectCollisions = false;
                rb.isKinematic = true;
            }
            s_ScratchColliderGameObject.SetActive(true);
            return s_ScratchCollider;
        }

        internal static void DestroyScratchCollider()
        {
            if (s_ScratchColliderGameObject != null)
            {
                s_ScratchColliderGameObject.SetActive(false);
                DestroyObject(s_ScratchColliderGameObject.GetComponent<Rigidbody>());
                DestroyObject(s_ScratchCollider);
                DestroyObject(s_ScratchColliderGameObject);
                s_ScratchColliderGameObject = null;
                s_ScratchCollider = null;
            }
        }
#endif

        public static AnimationCurve NormalizeCurve(AnimationCurve curve, bool normalizeX, bool normalizeY)
        {
            if (!normalizeX && !normalizeY)
                return curve;
            if (curve == null || curve.length == 0)
                return curve;

            Keyframe[] keys = curve.keys;
            if (keys.Length > 0)
            {
                float minTime = keys[0].time;
                float maxTime = keys[keys.Length - 1].time;
                float duration = maxTime - minTime;
                float maxVal = 0f;
                for (int i = 0; i < keys.Length; ++i)
                    maxVal = Mathf.Max(maxVal, Mathf.Abs(keys[i].value));

                for (int i = 0; i < keys.Length; ++i)
                {
                    if (normalizeX && duration > 0.0001f)
                    {
                        keys[i].time = (keys[i].time - minTime) / duration;
                        keys[i].inTangent *= duration;
                        keys[i].outTangent *= duration;
                    }
                    if (normalizeY && maxVal > 0.0001f)
                    {
                        keys[i].value /= maxVal;
                        keys[i].inTangent /= maxVal;
                        keys[i].outTangent /= maxVal;
                    }
                }
                curve.keys = keys;
            }
            return curve;
        }
    }
}
