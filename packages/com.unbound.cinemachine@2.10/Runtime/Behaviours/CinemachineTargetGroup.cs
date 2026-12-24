// MIT License - Copyright (c) 2026 Unbound Contributors
using System;
using Cinemachine.Utility;
using UnityEngine;

namespace Cinemachine
{
    public interface ICinemachineTargetGroup
    {
        Transform Transform { get; }
        Bounds BoundingBox { get; }
        BoundingSphere Sphere { get; }
        bool IsEmpty { get; }
        Bounds GetViewSpaceBoundingBox(Matrix4x4 observer);
        void GetViewSpaceAngularBounds(Matrix4x4 observer, out Vector2 minAngles, out Vector2 maxAngles, out Vector2 zRange);
    }

    [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
    [AddComponentMenu("Cinemachine/CinemachineTargetGroup")]
    [SaveDuringPlay]
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.cinemachine@2.10/manual/CinemachineTargetGroup.html")]
    public class CinemachineTargetGroup : MonoBehaviour, ICinemachineTargetGroup
    {
        [Serializable]
        [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
        public struct Target
        {
            [Tooltip("The target objects. This object's position and orientation will contribute to the group's average position and orientation, in accordance with its weight")]
            public Transform target;

            [Tooltip("How much weight to give the target when averaging. Cannot be negative")]
            public float weight;

            [Tooltip("The radius of the target, used for calculating the bounding box. Cannot be negative")]
            public float radius;
        }

        [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
        public enum PositionMode
        {
            GroupCenter = 0,
            GroupAverage = 1
        }

        [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
        public enum RotationMode
        {
            Manual = 0,
            GroupAverage = 1
        }

        public enum UpdateMethod
        {
            Update = 0,
            FixedUpdate = 1,
            LateUpdate = 2
        }

        [Tooltip("How the group's position is calculated. Select GroupCenter for the center of the bounding box, and GroupAverage for a weighted average of the positions of the members.")]
        public PositionMode m_PositionMode = PositionMode.GroupCenter;

        [Tooltip("How the group's rotation is calculated. Select Manual to use the value in the group's transform, and GroupAverage for a weighted average of the orientations of the members.")]
        public RotationMode m_RotationMode = RotationMode.Manual;

        [Tooltip("When to update the group's transform based on the position of the group members")]
        public UpdateMethod m_UpdateMethod = UpdateMethod.LateUpdate;

        [NoSaveDuringPlay]
        [Tooltip("The target objects, together with their weights and radii, that will contribute to the group's average position, orientation, and size.")]
        public Target[] m_Targets = Array.Empty<Target>();

        private float m_MaxWeight;
        private float m_WeightSum;
        private Vector3 m_AveragePos;
        private Bounds m_BoundingBox;
        private BoundingSphere m_BoundingSphere;
        private bool m_ValidMembers;

        public Transform Transform => transform;

        public Bounds BoundingBox
        {
            get
            {
                if (!m_ValidMembers)
                    DoUpdate();
                return m_BoundingBox;
            }
        }

        public BoundingSphere Sphere
        {
            get
            {
                if (!m_ValidMembers)
                    DoUpdate();
                return m_BoundingSphere;
            }
        }

        public bool IsEmpty
        {
            get
            {
                if (m_Targets == null)
                    return true;
                for (int i = 0; i < m_Targets.Length; ++i)
                {
                    if (m_Targets[i].target != null && m_Targets[i].weight > UnityVectorExtensions.Epsilon)
                        return false;
                }
                return true;
            }
        }

        public void AddMember(Transform t, float weight, float radius)
        {
            int index = 0;
            if (m_Targets == null)
            {
                m_Targets = new Target[1];
            }
            else
            {
                index = m_Targets.Length;
                Target[] oldTargets = m_Targets;
                m_Targets = new Target[index + 1];
                Array.Copy(oldTargets, m_Targets, index);
            }
            m_Targets[index].target = t;
            m_Targets[index].weight = weight;
            m_Targets[index].radius = radius;
            m_ValidMembers = false;
        }

        public void RemoveMember(Transform t)
        {
            int index = FindMember(t);
            if (index >= 0)
            {
                Target[] oldTargets = m_Targets;
                m_Targets = new Target[m_Targets.Length - 1];
                if (index > 0)
                    Array.Copy(oldTargets, m_Targets, index);
                if (index < oldTargets.Length - 1)
                    Array.Copy(oldTargets, index + 1, m_Targets, index, oldTargets.Length - index - 1);
                m_ValidMembers = false;
            }
        }

        public int FindMember(Transform t)
        {
            if (m_Targets != null)
            {
                for (int i = m_Targets.Length - 1; i >= 0; --i)
                {
                    if (m_Targets[i].target == t)
                        return i;
                }
            }
            return -1;
        }

        public BoundingSphere GetWeightedBoundsForMember(int index)
        {
            if (m_Targets == null || index < 0 || index >= m_Targets.Length)
                return new BoundingSphere(transform.position, 0f);
            return WeightedMemberBoundsForValidMember(ref m_Targets[index], m_AveragePos, m_MaxWeight);
        }

        private static BoundingSphere WeightedMemberBoundsForValidMember(ref Target t, Vector3 avgPos, float maxWeight)
        {
            Vector3 pos = t.target == null ? avgPos : TargetPositionCache.GetTargetPosition(t.target);
            float w = Mathf.Max(0f, t.weight);
            if (maxWeight > UnityVectorExtensions.Epsilon && w < maxWeight)
                w /= maxWeight;
            else
                w = 1f;
            return new BoundingSphere(Vector3.Lerp(avgPos, pos, w), t.radius * w);
        }

        public Bounds GetViewSpaceBoundingBox(Matrix4x4 observer)
        {
            Matrix4x4 inverseView = observer.inverse;
            Bounds b = new Bounds(inverseView.MultiplyPoint3x4(m_AveragePos), Vector3.zero);
            if (m_Targets != null && m_MaxWeight > UnityVectorExtensions.Epsilon)
            {
                bool first = true;
                for (int i = 0; i < m_Targets.Length; ++i)
                {
                    if (m_Targets[i].target != null && m_Targets[i].weight > UnityVectorExtensions.Epsilon)
                    {
                        BoundingSphere s = WeightedMemberBoundsForValidMember(ref m_Targets[i], m_AveragePos, m_MaxWeight);
                        Vector3 p = inverseView.MultiplyPoint3x4(s.position);
                        Vector3 r = new Vector3(s.radius, s.radius, s.radius);
                        if (first)
                        {
                            b = new Bounds(p, r * 2f);
                            first = false;
                        }
                        else
                        {
                            b.Encapsulate(p - r);
                            b.Encapsulate(p + r);
                        }
                    }
                }
            }
            return b;
        }

        public void GetViewSpaceAngularBounds(
            Matrix4x4 observer, out Vector2 minAngles, out Vector2 maxAngles, out Vector2 zRange)
        {
            zRange = Vector2.zero;
            minAngles = Vector2.zero;
            maxAngles = Vector2.zero;
            if (m_Targets == null || m_MaxWeight <= UnityVectorExtensions.Epsilon)
                return;

            Matrix4x4 inverseView = observer.inverse;
            bool haveOne = false;
            for (int i = 0; i < m_Targets.Length; ++i)
            {
                if (m_Targets[i].target == null || m_Targets[i].weight <= UnityVectorExtensions.Epsilon)
                    continue;
                BoundingSphere s = WeightedMemberBoundsForValidMember(ref m_Targets[i], m_AveragePos, m_MaxWeight);
                Vector3 p = inverseView.MultiplyPoint3x4(s.position);
                float d = p.z;
                if (d < UnityVectorExtensions.Epsilon)
                    continue;

                float r = s.radius;
                Vector2 range = new Vector2(d - r, d + r);
                float halfAngle = Mathf.Asin(Mathf.Clamp01(r / Mathf.Max(p.magnitude, UnityVectorExtensions.Epsilon))) * Mathf.Rad2Deg;
                float angleX = Mathf.Atan2(p.x, d) * Mathf.Rad2Deg;
                float angleY = Mathf.Atan2(p.y, d) * Mathf.Rad2Deg;

                Vector2 minA = new Vector2(angleX - halfAngle, angleY - halfAngle);
                Vector2 maxA = new Vector2(angleX + halfAngle, angleY + halfAngle);
                if (!haveOne)
                {
                    zRange = range;
                    minAngles = minA;
                    maxAngles = maxA;
                    haveOne = true;
                }
                else
                {
                    zRange.x = Mathf.Min(zRange.x, range.x);
                    zRange.y = Mathf.Max(zRange.y, range.y);
                    minAngles.x = Mathf.Min(minAngles.x, minA.x);
                    minAngles.y = Mathf.Min(minAngles.y, minA.y);
                    maxAngles.x = Mathf.Max(maxAngles.x, maxA.x);
                    maxAngles.y = Mathf.Max(maxAngles.y, maxA.y);
                }
            }
        }

        private void OnValidate()
        {
            if (m_Targets != null)
            {
                for (int i = 0; i < m_Targets.Length; ++i)
                {
                    m_Targets[i].weight = Mathf.Max(0f, m_Targets[i].weight);
                    m_Targets[i].radius = Mathf.Max(0f, m_Targets[i].radius);
                }
            }
        }

        private void FixedUpdate()
        {
            if (m_UpdateMethod == UpdateMethod.FixedUpdate)
                DoUpdate();
        }

        private void Update()
        {
            if (!Application.isPlaying || m_UpdateMethod == UpdateMethod.Update)
                DoUpdate();
        }

        private void LateUpdate()
        {
            if (m_UpdateMethod == UpdateMethod.LateUpdate)
                DoUpdate();
        }

        public void DoUpdate()
        {
            m_ValidMembers = true;
            m_AveragePos = CalculateAveragePosition(out m_MaxWeight, out m_WeightSum);
            m_BoundingBox = CalculateBoundingBox(m_AveragePos, m_MaxWeight);
            m_BoundingSphere = CalculateBoundingSphere(m_MaxWeight);

            switch (m_PositionMode)
            {
                case PositionMode.GroupCenter:
                    transform.position = m_BoundingSphere.position;
                    break;
                case PositionMode.GroupAverage:
                    transform.position = m_AveragePos;
                    break;
            }

            switch (m_RotationMode)
            {
                case RotationMode.Manual:
                    break;
                case RotationMode.GroupAverage:
                    transform.rotation = CalculateAverageOrientation();
                    break;
            }
        }

        private Vector3 CalculateAveragePosition(out float maxWeight, out float weightSum)
        {
            Vector3 pos = Vector3.zero;
            float weight = 0f;
            maxWeight = 0f;
            if (m_Targets != null)
            {
                for (int i = 0; i < m_Targets.Length; ++i)
                {
                    if (m_Targets[i].target != null && m_Targets[i].weight > UnityVectorExtensions.Epsilon)
                    {
                        float w = m_Targets[i].weight;
                        weight += w;
                        pos += TargetPositionCache.GetTargetPosition(m_Targets[i].target) * w;
                        if (w > maxWeight)
                            maxWeight = w;
                    }
                }
            }
            weightSum = weight;
            if (weight > UnityVectorExtensions.Epsilon)
                pos /= weight;
            else
                pos = transform.position;
            return pos;
        }

        private Bounds CalculateBoundingBox(Vector3 avgPos, float maxWeight)
        {
            if (m_Targets == null || maxWeight <= UnityVectorExtensions.Epsilon)
                return new Bounds(avgPos, Vector3.zero);

            bool first = true;
            Bounds b = new Bounds(avgPos, Vector3.zero);
            for (int i = 0; i < m_Targets.Length; ++i)
            {
                if (m_Targets[i].target != null && m_Targets[i].weight > UnityVectorExtensions.Epsilon)
                {
                    BoundingSphere s = WeightedMemberBoundsForValidMember(ref m_Targets[i], avgPos, maxWeight);
                    Vector3 r = new Vector3(s.radius, s.radius, s.radius);
                    if (first)
                    {
                        b = new Bounds(s.position, r * 2f);
                        first = false;
                    }
                    else
                    {
                        b.Encapsulate(s.position - r);
                        b.Encapsulate(s.position + r);
                    }
                }
            }
            return b;
        }

        private BoundingSphere CalculateBoundingSphere(float maxWeight)
        {
            BoundingSphere sphere = new BoundingSphere(transform.position, 0f);
            if (m_Targets == null || maxWeight <= UnityVectorExtensions.Epsilon)
                return sphere;

            bool gotOne = false;
            for (int i = 0; i < m_Targets.Length; ++i)
            {
                if (m_Targets[i].target == null || m_Targets[i].weight <= UnityVectorExtensions.Epsilon)
                    continue;
                BoundingSphere s = WeightedMemberBoundsForValidMember(ref m_Targets[i], m_AveragePos, maxWeight);
                if (!gotOne)
                {
                    sphere = s;
                    gotOne = true;
                }
                else
                {
                    Vector3 delta = s.position - sphere.position;
                    float dist = delta.magnitude;
                    if (dist + s.radius > sphere.radius)
                    {
                        if (dist + sphere.radius <= s.radius)
                        {
                            sphere = s;
                        }
                        else
                        {
                            float newRadius = (dist + sphere.radius + s.radius) * 0.5f;
                            if (dist > UnityVectorExtensions.Epsilon)
                                sphere.position += delta * ((newRadius - sphere.radius) / dist);
                            sphere.radius = newRadius;
                        }
                    }
                }
            }
            return sphere;
        }

        private Quaternion CalculateAverageOrientation()
        {
            if (m_Targets == null || m_WeightSum <= UnityVectorExtensions.Epsilon)
                return transform.rotation;

            Quaternion r = Quaternion.identity;
            float weight = 0f;
            for (int i = 0; i < m_Targets.Length; ++i)
            {
                if (m_Targets[i].target != null && m_Targets[i].weight > UnityVectorExtensions.Epsilon)
                {
                    float w = m_Targets[i].weight;
                    Quaternion q = TargetPositionCache.GetTargetRotation(m_Targets[i].target);
                    if (weight <= UnityVectorExtensions.Epsilon)
                    {
                        r = q;
                        weight = w;
                    }
                    else
                    {
                        weight += w;
                        r = Quaternion.Slerp(r, q, w / weight);
                    }
                }
            }
            return r;
        }
    }
}
