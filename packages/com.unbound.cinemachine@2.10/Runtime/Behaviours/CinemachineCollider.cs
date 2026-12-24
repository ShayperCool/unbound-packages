// MIT License - Copyright (c) 2026 Unbound Contributors
#if CINEMACHINE_PHYSICS
using System;
using System.Collections.Generic;
using Cinemachine.Utility;
using UnityEngine;
using UnityEngine.Serialization;

namespace Cinemachine
{
    [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
    [AddComponentMenu("")]
    [SaveDuringPlay]
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.cinemachine@2.10/manual/CinemachineCollider.html")]
    public class CinemachineCollider : CinemachineExtension
    {
        public enum ResolutionStrategy
        {
            PullCameraForward = 0,
            PreserveCameraHeight = 1,
            PreserveCameraDistance = 2
        }

        [Header("Obstacle Detection")]
        [Tooltip("Objects on these layers will be detected")]
        public LayerMask m_CollideAgainst = 1;

        [TagField]
        [Tooltip("Obstacles with this tag will be ignored. It is a good idea to set this field to the target's tag")]
        public string m_IgnoreTag = string.Empty;

        [Tooltip("Objects on these layers will never obstruct view of the target")]
        public LayerMask m_TransparentLayers = 0;

        [Tooltip("Obstacles closer to the target than this will be ignored")]
        public float m_MinimumDistanceFromTarget = 0.1f;

        [Space]
        [Tooltip("When enabled, will attempt to resolve situations where the line of sight to the target is blocked by an obstacle")]
        [FormerlySerializedAs("m_PreserveLineOfSight")]
        public bool m_AvoidObstacles = true;

        [Tooltip("The maximum raycast distance when checking if the line of sight to this camera's target is clear. If the setting is 0 or less, the current actual distance to target will be used.")]
        [FormerlySerializedAs("m_LineOfSightFeelerDistance")]
        public float m_DistanceLimit = 0f;

        [Tooltip("Don't take action unless occlusion has lasted at least this long.")]
        public float m_MinimumOcclusionTime = 0f;

        [Tooltip("Camera will try to maintain this distance from any obstacle. Try to keep this value small. Increase it if you are seeing inside obstacles due to a large FOV on the camera.")]
        public float m_CameraRadius = 0.1f;

        [Tooltip("The way in which the Collider will attempt to preserve sight of the target.")]
        public ResolutionStrategy m_Strategy = ResolutionStrategy.PreserveCameraHeight;

        [Range(1, 10)]
        [Tooltip("Upper limit on how many obstacle hits to process. Higher numbers may impact performance. In most environments, 4 is enough.")]
        public int m_MaximumEffort = 4;

        [Range(0f, 2f)]
        [Tooltip("Smoothing applied to obstacle-avoidance distance adjustments.")]
        public float m_SmoothingTime = 0f;

        [Range(0f, 10f)]
        [Tooltip("How gradually the camera returns to its normal position after having been corrected. Higher numbers will move the camera more gradually back to normal.")]
        [FormerlySerializedAs("m_Smoothing")]
        public float m_Damping = 0f;

        [Range(0f, 10f)]
        [Tooltip("How gradually the camera moves to resolve an occlusion. Higher numbers will move the camera more gradually.")]
        public float m_DampingWhenOccluded = 0f;

        [Header("Shot Evaluation")]
        [Tooltip("If greater than zero, a higher score will be given to shots when the target is closer to this distance. Set this to zero to disable this feature.")]
        public float m_OptimalTargetDistance = 0f;

        private const float k_PrecisionSlush = 0.001f;
        private readonly RaycastHit[] m_CornerBuffer = new RaycastHit[4];
        private static readonly Collider[] s_ColliderBuffer = new Collider[5];

        private class VcamExtraState
        {
            public Vector3 previousDisplacement;
            public bool targetObscured;
            public float occlusionStartTime;
            public List<Vector3> debugResolutionPath;
            public float m_SmoothedDistance;
            public float m_SmoothedTime;

            public void AddPointToDebugPath(Vector3 p)
            {
#if UNITY_EDITOR
                if (debugResolutionPath == null)
                    debugResolutionPath = new List<Vector3>();
                debugResolutionPath.Add(p);
#endif
            }

            public float ApplyDistanceSmoothing(float distance, float smoothingTime)
            {
                if (m_SmoothedTime != 0f && smoothingTime > Epsilon && CinemachineCore.CurrentTime - m_SmoothedTime < smoothingTime)
                    return Mathf.Min(distance, m_SmoothedDistance);
                return distance;
            }

            public void UpdateDistanceSmoothing(float distance)
            {
                if (m_SmoothedDistance == 0f || distance < m_SmoothedDistance)
                {
                    m_SmoothedDistance = distance;
                    m_SmoothedTime = CinemachineCore.CurrentTime;
                }
            }

            public void ResetDistanceSmoothing(float smoothingTime)
            {
                if (CinemachineCore.CurrentTime - m_SmoothedTime >= smoothingTime)
                    m_SmoothedDistance = m_SmoothedTime = 0f;
            }
        }

        public List<List<Vector3>> DebugPaths
        {
            get
            {
                var list = new List<List<Vector3>>();
                var extraStates = GetAllExtraStates<VcamExtraState>();
                for (int i = 0; i < extraStates.Count; ++i)
                {
                    if (extraStates[i].debugResolutionPath != null)
                        list.Add(extraStates[i].debugResolutionPath);
                }
                return list;
            }
        }

        public bool IsTargetObscured(ICinemachineCamera vcam)
        {
            return GetExtraState<VcamExtraState>(vcam).targetObscured;
        }

        public bool CameraWasDisplaced(ICinemachineCamera vcam)
        {
            return GetCameraDisplacementDistance(vcam) > 0f;
        }

        public float GetCameraDisplacementDistance(ICinemachineCamera vcam)
        {
            return GetExtraState<VcamExtraState>(vcam).previousDisplacement.magnitude;
        }

        private void OnValidate()
        {
            m_DistanceLimit = Mathf.Max(0f, m_DistanceLimit);
            m_MinimumOcclusionTime = Mathf.Max(0f, m_MinimumOcclusionTime);
            m_CameraRadius = Mathf.Max(0f, m_CameraRadius);
            m_MinimumDistanceFromTarget = Mathf.Max(0.01f, m_MinimumDistanceFromTarget);
            m_OptimalTargetDistance = Mathf.Max(0f, m_OptimalTargetDistance);
        }

        protected override void OnDestroy()
        {
            RuntimeUtility.DestroyScratchCollider();
            base.OnDestroy();
        }

        public override float GetMaxDampTime()
        {
            return Mathf.Max(m_Damping, Mathf.Max(m_DampingWhenOccluded, m_SmoothingTime));
        }

        public override void OnTargetObjectWarped(Transform target, Vector3 positionDelta)
        {
            base.OnTargetObjectWarped(target, positionDelta);
        }

        protected override void PostPipelineStageCallback(
            CinemachineVirtualCameraBase vcam,
            CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            VcamExtraState extra = null;
            if (stage == CinemachineCore.Stage.Body)
            {
                extra = GetExtraState<VcamExtraState>(vcam);
                extra.targetObscured = false;
                extra.debugResolutionPath?.Clear();
            }

            if (stage == CinemachineCore.Stage.Body && m_AvoidObstacles)
            {
                Vector3 initialCamPos = state.CorrectedPosition;
                Vector3 displacement = PreserveLineOfSight(ref state, ref extra);

                if (m_MinimumOcclusionTime > Epsilon)
                {
                    float now = CinemachineCore.CurrentTime;
                    if (displacement.AlmostZero())
                        extra.occlusionStartTime = 0f;
                    else
                    {
                        if (extra.occlusionStartTime <= 0f)
                            extra.occlusionStartTime = now;
                        if (now - extra.occlusionStartTime < m_MinimumOcclusionTime)
                            displacement = extra.previousDisplacement;
                    }
                }

                if (m_SmoothingTime > Epsilon)
                {
                    Vector3 pos = initialCamPos + displacement;
                    Vector3 dir = pos - state.ReferenceLookAt;
                    float distance = dir.magnitude;
                    if (distance > Epsilon)
                    {
                        dir /= distance;
                        if (!displacement.AlmostZero())
                            extra.UpdateDistanceSmoothing(distance);
                        distance = extra.ApplyDistanceSmoothing(distance, m_SmoothingTime);
                        displacement += (state.ReferenceLookAt + dir * distance) - pos;
                    }
                }

                if (displacement.AlmostZero())
                    extra.ResetDistanceSmoothing(m_SmoothingTime);

                Vector3 camPos = initialCamPos + displacement;
                if (m_CameraRadius > Epsilon)
                    displacement += RespectCameraRadius(camPos, state.HasLookAt ? state.ReferenceLookAt : camPos);

                float dampTime = displacement.sqrMagnitude > extra.previousDisplacement.sqrMagnitude
                    ? m_DampingWhenOccluded
                    : m_Damping;

                if (dampTime > Epsilon && deltaTime >= 0f && VirtualCamera.PreviousStateIsValid)
                {
                    Vector3 delta = displacement - extra.previousDisplacement;
                    delta = Damper.Damp(delta, dampTime, deltaTime);
                    displacement = extra.previousDisplacement + delta;
                }

                extra.previousDisplacement = displacement;
                state.PositionCorrection += displacement;
            }

            if (stage == CinemachineCore.Stage.Aim)
            {
                extra = GetExtraState<VcamExtraState>(vcam);
                extra.targetObscured = IsTargetOffscreen(state) || CheckForTargetObstructions(state);

                if (extra.targetObscured)
                    state.ShotQuality *= 0.2f;
                if (!extra.previousDisplacement.AlmostZero())
                    state.ShotQuality *= 0.8f;

                float nearnessBoost = 0f;
                const float kMaxNearBoost = 0.2f;
                if (m_OptimalTargetDistance > 0f && state.HasLookAt)
                {
                    float distance = Vector3.Magnitude(state.ReferenceLookAt - state.FinalPosition);
                    if (distance <= m_OptimalTargetDistance)
                    {
                        float threshold = m_OptimalTargetDistance / 2f;
                        if (distance >= threshold)
                            nearnessBoost = kMaxNearBoost * (distance - threshold) / (m_OptimalTargetDistance - threshold);
                    }
                    else
                    {
                        distance -= m_OptimalTargetDistance;
                        float threshold = m_OptimalTargetDistance * 3f;
                        if (distance < threshold)
                            nearnessBoost = kMaxNearBoost * (1f - (distance / threshold));
                    }
                    state.ShotQuality *= (1f + nearnessBoost);
                }
            }
        }

        private Vector3 PreserveLineOfSight(ref CameraState state, ref VcamExtraState extra)
        {
            Vector3 displacement = Vector3.zero;
            if (state.HasLookAt && m_CollideAgainst != 0 && m_CollideAgainst != m_TransparentLayers)
            {
                Vector3 cameraPos = state.CorrectedPosition;
                Vector3 lookAtPos = state.ReferenceLookAt;
                RaycastHit hitInfo = new RaycastHit();
                displacement = PullCameraInFrontOfNearestObstacle(cameraPos, lookAtPos, m_CollideAgainst & ~m_TransparentLayers, ref hitInfo);
                Vector3 pos = cameraPos + displacement;
                if (hitInfo.collider != null)
                {
                    extra.AddPointToDebugPath(pos);
                    if (m_Strategy != ResolutionStrategy.PullCameraForward)
                    {
                        Vector3 targetToCamera = cameraPos - lookAtPos;
                        pos = PushCameraBack(pos, targetToCamera, hitInfo, lookAtPos, new Plane(state.ReferenceUp, cameraPos), targetToCamera.magnitude, m_MaximumEffort, ref extra);
                    }
                }
                displacement = pos - cameraPos;
            }
            return displacement;
        }

        private Vector3 PullCameraInFrontOfNearestObstacle(Vector3 cameraPos, Vector3 lookAtPos, int layerMask, ref RaycastHit hitInfo)
        {
            Vector3 displacement = Vector3.zero;
            Vector3 dir = cameraPos - lookAtPos;
            float targetDistance = dir.magnitude;
            if (targetDistance > Epsilon)
            {
                dir /= targetDistance;
                float minDistanceFromTarget = Mathf.Max(m_MinimumDistanceFromTarget, Epsilon);
                if (targetDistance < minDistanceFromTarget + Epsilon)
                    return Vector3.zero;

                float rayLength = targetDistance - minDistanceFromTarget;
                if (m_DistanceLimit > Epsilon)
                    rayLength = Mathf.Min(m_DistanceLimit, rayLength);

                Ray ray = new Ray(cameraPos - rayLength * dir, dir);
                rayLength += k_PrecisionSlush;
                if (rayLength > Epsilon && RuntimeUtility.RaycastIgnoreTag(ray, out hitInfo, rayLength, layerMask, m_IgnoreTag))
                {
                    float adjustment = Mathf.Max(0f, hitInfo.distance - k_PrecisionSlush);
                    Vector3 newPos = ray.GetPoint(adjustment);
                    displacement = newPos - cameraPos;
                }
            }
            return displacement;
        }

        private Vector3 PushCameraBack(
            Vector3 currentPos, Vector3 pushDir, RaycastHit obstacle,
            Vector3 lookAtPos, Plane startPlane, float targetDistance, int iterations,
            ref VcamExtraState extra)
        {
            Vector3 pos = currentPos;
            Vector3 dir = Vector3.zero;
            if (!GetWalkingDirection(pos, pushDir, obstacle, ref dir))
                return pos;

            Ray ray = new Ray(pos, dir);
            float distance = GetPushBackDistance(ray, startPlane, targetDistance, lookAtPos);
            if (distance <= Epsilon)
                return pos;

            float clampedDistance = ClampRayToBounds(ray, distance, obstacle.collider.bounds);
            distance = Mathf.Min(distance, clampedDistance + k_PrecisionSlush);

            if (RuntimeUtility.RaycastIgnoreTag(ray, out RaycastHit hitInfo, distance, m_CollideAgainst & ~m_TransparentLayers, m_IgnoreTag))
            {
                float adjustment = hitInfo.distance - k_PrecisionSlush;
                pos = ray.GetPoint(adjustment);
                extra.AddPointToDebugPath(pos);
                if (iterations > 1)
                    pos = PushCameraBack(pos, dir, hitInfo, lookAtPos, startPlane, targetDistance, iterations - 1, ref extra);
                return pos;
            }

            pos = ray.GetPoint(distance);
            dir = pos - lookAtPos;
            float d = dir.magnitude;
            if (d < Epsilon || RuntimeUtility.RaycastIgnoreTag(new Ray(lookAtPos, dir), out _, d - k_PrecisionSlush, m_CollideAgainst & ~m_TransparentLayers, m_IgnoreTag))
                return currentPos;

            extra.AddPointToDebugPath(pos);
            return pos;
        }

        private bool GetWalkingDirection(Vector3 pos, Vector3 pushDir, RaycastHit obstacle, ref Vector3 outDir)
        {
            Vector3 normal2 = obstacle.normal;
            float nearbyDistance = k_PrecisionSlush * 5f;
            int numFound = Physics.SphereCastNonAlloc(
                pos, nearbyDistance, pushDir.normalized, m_CornerBuffer, 0f,
                m_CollideAgainst & ~m_TransparentLayers, QueryTriggerInteraction.Ignore);
            if (numFound > 1)
            {
                for (int i = 0; i < numFound; ++i)
                {
                    if (m_CornerBuffer[i].collider == null)
                        continue;
                    if (m_IgnoreTag.Length > 0 && m_CornerBuffer[i].collider.CompareTag(m_IgnoreTag))
                        continue;
                    Type type = m_CornerBuffer[i].collider.GetType();
                    if (type == typeof(BoxCollider) || type == typeof(SphereCollider) || type == typeof(CapsuleCollider))
                    {
                        Vector3 p = m_CornerBuffer[i].collider.ClosestPoint(pos);
                        Vector3 d = p - pos;
                        if (d.magnitude > 10f * Vector3.kEpsilon)
                        {
                            if (m_CornerBuffer[i].collider.Raycast(new Ray(pos, d), out RaycastHit hit, nearbyDistance))
                            {
                                if (!(hit.normal - obstacle.normal).AlmostZero())
                                    normal2 = hit.normal;
                            }
                        }
                    }
                }
            }

            Vector3 ghostDir = Vector3.Cross(obstacle.normal, normal2);
            if (ghostDir.AlmostZero())
                ghostDir = Vector3.ProjectOnPlane(pushDir, obstacle.normal);
            else
            {
                float dot = Vector3.Dot(ghostDir, pushDir);
                if (Mathf.Abs(dot) < Epsilon)
                    return false;
                if (dot < 0f)
                    ghostDir = -ghostDir;
            }
            if (ghostDir.AlmostZero())
                return false;

            outDir = ghostDir.normalized;
            return true;
        }

        private float GetPushBackDistance(Ray ray, Plane startPlane, float targetDistance, Vector3 lookAtPos)
        {
            float maxDistance = targetDistance - (ray.origin - lookAtPos).magnitude;
            if (maxDistance < Epsilon)
                return 0f;
            if (m_Strategy == ResolutionStrategy.PreserveCameraDistance)
                return maxDistance;

            if (!startPlane.Raycast(ray, out float distance))
                distance = 0f;
            distance = Mathf.Min(maxDistance, distance);
            if (distance < Epsilon)
                return 0f;

            float angle = Mathf.Abs(UnityVectorExtensions.Angle(startPlane.normal, ray.direction) - 90f);
            if (angle < 0.1f)
                distance = Mathf.Lerp(0f, distance, angle / 0.1f);
            return distance;
        }

        private static float ClampRayToBounds(Ray ray, float distance, Bounds bounds)
        {
            if (Vector3.Dot(ray.direction, Vector3.up) > 0f)
            {
                if (new Plane(Vector3.down, bounds.max).Raycast(ray, out float d) && d > Epsilon)
                    distance = Mathf.Min(distance, d);
            }
            else if (Vector3.Dot(ray.direction, Vector3.down) > 0f)
            {
                if (new Plane(Vector3.up, bounds.min).Raycast(ray, out float d) && d > Epsilon)
                    distance = Mathf.Min(distance, d);
            }
            if (Vector3.Dot(ray.direction, Vector3.right) > 0f)
            {
                if (new Plane(Vector3.left, bounds.max).Raycast(ray, out float d) && d > Epsilon)
                    distance = Mathf.Min(distance, d);
            }
            else if (Vector3.Dot(ray.direction, Vector3.left) > 0f)
            {
                if (new Plane(Vector3.right, bounds.min).Raycast(ray, out float d) && d > Epsilon)
                    distance = Mathf.Min(distance, d);
            }
            if (Vector3.Dot(ray.direction, Vector3.forward) > 0f)
            {
                if (new Plane(Vector3.back, bounds.max).Raycast(ray, out float d) && d > Epsilon)
                    distance = Mathf.Min(distance, d);
            }
            else if (Vector3.Dot(ray.direction, Vector3.back) > 0f)
            {
                if (new Plane(Vector3.forward, bounds.min).Raycast(ray, out float d) && d > Epsilon)
                    distance = Mathf.Min(distance, d);
            }
            return distance;
        }

        private Vector3 RespectCameraRadius(Vector3 cameraPos, Vector3 lookAtPos)
        {
            Vector3 result = Vector3.zero;
            if (m_CameraRadius < Epsilon || m_CollideAgainst == 0)
                return result;

            Vector3 dir = cameraPos - lookAtPos;
            float distance = dir.magnitude;
            if (distance > Epsilon)
                dir /= distance;

            int numObstacles = Physics.OverlapSphereNonAlloc(
                cameraPos, m_CameraRadius, s_ColliderBuffer,
                m_CollideAgainst, QueryTriggerInteraction.Ignore);

            if (numObstacles > 0)
            {
                SphereCollider scratch = RuntimeUtility.GetScratchCollider();
                scratch.radius = m_CameraRadius;
                Vector3 newCamPos = cameraPos;
                for (int i = 0; i < numObstacles; ++i)
                {
                    Collider c = s_ColliderBuffer[i];
                    if (c == null || (m_IgnoreTag.Length > 0 && c.CompareTag(m_IgnoreTag)))
                        continue;

                    // Skip enclosing volumes that contain the LookAt target (e.g. indoor rooms or 3D confiner boxes)
                    if (c is BoxCollider || c is SphereCollider || c is CapsuleCollider || (c is MeshCollider mc && mc.convex))
                    {
                        if ((c.ClosestPoint(lookAtPos) - lookAtPos).sqrMagnitude < Epsilon * Epsilon)
                            continue;
                    }

                    if (distance > Epsilon && Physics.ComputePenetration(
                        scratch, newCamPos, Quaternion.identity,
                        c, c.transform.position, c.transform.rotation,
                        out Vector3 offsetDir, out float offsetDistance))
                    {
                        newCamPos += offsetDir * offsetDistance;
                    }
                }
                result = newCamPos - cameraPos;
            }
            return result;
        }

        private bool CheckForTargetObstructions(CameraState state)
        {
            if (state.HasLookAt)
            {
                Vector3 lookAtPos = state.ReferenceLookAt;
                Vector3 pos = state.CorrectedPosition;
                Vector3 dir = lookAtPos - pos;
                float distance = dir.magnitude;
                if (distance < Mathf.Max(m_MinimumDistanceFromTarget, Epsilon))
                    return true;
                Ray ray = new Ray(pos, dir.normalized);
                if (RuntimeUtility.RaycastIgnoreTag(ray, out _, distance - m_MinimumDistanceFromTarget, m_CollideAgainst & ~m_TransparentLayers, m_IgnoreTag))
                    return true;
            }
            return false;
        }

        private static bool IsTargetOffscreen(CameraState state)
        {
            if (state.HasLookAt)
            {
                Vector3 dir = state.ReferenceLookAt - state.CorrectedPosition;
                dir = Quaternion.Inverse(state.CorrectedOrientation) * dir;
                if (state.Lens.Orthographic)
                {
                    if (Mathf.Abs(dir.y) > state.Lens.OrthographicSize)
                        return true;
                    if (Mathf.Abs(dir.x) > state.Lens.OrthographicSize * state.Lens.Aspect)
                        return true;
                }
                else
                {
                    float fov = state.Lens.FieldOfView / 2f;
                    float angle = UnityVectorExtensions.Angle(dir.ProjectOntoPlane(Vector3.right), Vector3.forward);
                    if (angle > fov)
                        return true;
                    fov = Mathf.Rad2Deg * Mathf.Atan(Mathf.Tan(fov * Mathf.Deg2Rad) * state.Lens.Aspect);
                    angle = UnityVectorExtensions.Angle(dir.ProjectOntoPlane(Vector3.up), Vector3.forward);
                    if (angle > fov)
                        return true;
                }
            }
            return false;
        }
    }
}
#endif
