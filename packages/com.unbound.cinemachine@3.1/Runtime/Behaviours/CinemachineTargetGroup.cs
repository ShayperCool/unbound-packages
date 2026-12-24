using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Unity.Cinemachine
{
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public partial class CinemachineTargetGroup : MonoBehaviour, ICinemachineTargetGroup
    {
        [FormerlySerializedAs("m_PositionMode")]
        public PositionModes PositionMode = PositionModes.GroupCenter;

        [FormerlySerializedAs("m_RotationMode")]
        public RotationModes RotationMode = RotationModes.Manual;

        [FormerlySerializedAs("m_UpdateMethod")]
        public UpdateMethods UpdateMethod = UpdateMethods.LateUpdate;

        public List<Target> Targets = new List<Target>();

        [HideInInspector]
        [SerializeField]
        [FormerlySerializedAs("m_Targets")]
        private Target[] m_LegacyTargets;

        public enum PositionModes
        {
            GroupCenter = 0,
            GroupAverage = 1,
        }

        public enum RotationModes
        {
            Manual = 0,
            GroupAverage = 1,
        }

        public enum UpdateMethods
        {
            Update = 0,
            FixedUpdate = 1,
            LateUpdate = 2,
        }

        [Serializable]
        public partial class Target
        {
            [FormerlySerializedAs("target")]
            public Transform Object;
            [FormerlySerializedAs("weight")]
            public float Weight = 1f;
            [FormerlySerializedAs("radius")]
            public float Radius = 0f;

            public Target() { }
        }

        private Bounds m_BoundingBox;
        private BoundingSphere m_BoundingSphere;
        private float m_MaxWeight;
        private float m_WeightSum;
        private Vector3 m_AveragePos;
        private bool m_ValidMembers;

        public CinemachineTargetGroup() { }

        public Transform Transform => transform;
        public bool IsValid => this != null && gameObject.activeInHierarchy;

        public bool IsEmpty
        {
            get
            {
                if (Targets == null) return true;
                for (int i = 0; i < Targets.Count; i++)
                {
                    var t = Targets[i];
                    if (t != null && t.Object != null && t.Weight > 0.0001f)
                        return false;
                }
                return true;
            }
        }

        public Bounds BoundingBox => m_BoundingBox;
        public BoundingSphere Sphere => m_BoundingSphere;

        public Target[] m_Targets
        {
            get => Targets != null ? Targets.ToArray() : Array.Empty<Target>();
            set
            {
                if (Targets == null) Targets = new List<Target>();
                else Targets.Clear();
                if (value != null)
                {
                    for (int i = 0; i < value.Length; i++)
                        Targets.Add(value[i]);
                }
            }
        }

        public void AddMember(Transform t, float weight, float radius)
        {
            if (Targets == null) Targets = new List<Target>();
            Targets.Add(new Target { Object = t, Weight = weight, Radius = radius });
        }

        public void RemoveMember(Transform t)
        {
            int idx = FindMember(t);
            if (idx >= 0)
                Targets.RemoveAt(idx);
        }

        public int FindMember(Transform t)
        {
            if (Targets == null) return -1;
            for (int i = 0; i < Targets.Count; i++)
            {
                if (Targets[i] != null && Targets[i].Object == t)
                    return i;
            }
            return -1;
        }

        public BoundingSphere GetWeightedBoundsForMember(int index)
        {
            if (Targets == null || index < 0 || index >= Targets.Count)
                return new BoundingSphere(transform.position, 0f);
            var t = Targets[index];
            if (t == null || t.Object == null)
                return new BoundingSphere(transform.position, 0f);
            return WeightedMemberBounds(t, m_AveragePos, m_MaxWeight);
        }

        private static BoundingSphere WeightedMemberBounds(Target t, Vector3 avgPos, float maxWeight)
        {
            float w = Mathf.Max(0f, t.Weight);
            float r = Mathf.Max(0f, t.Radius);
            Vector3 p = t.Object.position;
            if (maxWeight > 0.0001f && w < maxWeight)
            {
                float scale = w / maxWeight;
                p = Vector3.Lerp(avgPos, p, scale);
                r *= scale;
            }
            return new BoundingSphere(p, r);
        }

        public Bounds GetViewSpaceBoundingBox(Matrix4x4 observer, bool includeBehind)
        {
            Matrix4x4 inv = observer.inverse;
            bool gotAny = false;
            Bounds b = default;
            if (Targets != null)
            {
                for (int i = 0; i < Targets.Count; i++)
                {
                    var t = Targets[i];
                    if (t == null || t.Object == null || t.Weight <= 0.0001f)
                        continue;
                    BoundingSphere s = WeightedMemberBounds(t, m_AveragePos, m_MaxWeight);
                    Vector3 p = inv.MultiplyPoint3x4(s.position);
                    if (!includeBehind && p.z < 0f)
                        continue;
                    Bounds mb = new Bounds(p, Vector3.one * (s.radius * 2f));
                    if (!gotAny) { b = mb; gotAny = true; }
                    else b.Encapsulate(mb);
                }
            }
            if (!gotAny)
                b = new Bounds(inv.MultiplyPoint3x4(transform.position), Vector3.zero);
            return b;
        }

        public void GetViewSpaceAngularBounds(
            Matrix4x4 observer, out Vector2 minAngles, out Vector2 maxAngles, out Vector2 zRange)
        {
            minAngles = Vector2.zero;
            maxAngles = Vector2.zero;
            zRange = Vector2.zero;

            Matrix4x4 inv = observer.inverse;
            bool gotAny = false;
            if (Targets != null)
            {
                for (int i = 0; i < Targets.Count; i++)
                {
                    var t = Targets[i];
                    if (t == null || t.Object == null || t.Weight <= 0.0001f)
                        continue;
                    BoundingSphere s = WeightedMemberBounds(t, m_AveragePos, m_MaxWeight);
                    Vector3 p = inv.MultiplyPoint3x4(s.position);
                    float d = Mathf.Max(0.001f, p.z);
                    float angX = Mathf.Atan2(p.x, d) * Mathf.Rad2Deg;
                    float angY = Mathf.Atan2(p.y, d) * Mathf.Rad2Deg;
                    float halfAng = Mathf.Atan2(s.radius, d) * Mathf.Rad2Deg;
                    Vector2 lo = new Vector2(angX - halfAng, angY - halfAng);
                    Vector2 hi = new Vector2(angX + halfAng, angY + halfAng);
                    Vector2 zr = new Vector2(p.z - s.radius, p.z + s.radius);
                    if (!gotAny)
                    {
                        minAngles = lo;
                        maxAngles = hi;
                        zRange = zr;
                        gotAny = true;
                    }
                    else
                    {
                        minAngles = Vector2.Min(minAngles, lo);
                        maxAngles = Vector2.Max(maxAngles, hi);
                        zRange.x = Mathf.Min(zRange.x, zr.x);
                        zRange.y = Mathf.Max(zRange.y, zr.y);
                    }
                }
            }
        }

        private void Update()
        {
            if (UpdateMethod == UpdateMethods.Update)
                DoUpdate();
        }

        private void FixedUpdate()
        {
            if (UpdateMethod == UpdateMethods.FixedUpdate)
                DoUpdate();
        }

        private void LateUpdate()
        {
            if (UpdateMethod == UpdateMethods.LateUpdate)
                DoUpdate();
        }

        public void DoUpdate()
        {
            if (Targets == null || Targets.Count == 0)
            {
                m_ValidMembers = false;
                m_BoundingBox = new Bounds(transform.position, Vector3.zero);
                m_BoundingSphere = new BoundingSphere(transform.position, 0f);
                return;
            }

            // Pass 1: weighted average position & max weight (zero allocations)
            float weightSum = 0f;
            float maxWeight = 0f;
            Vector3 avgPos = Vector3.zero;
            int count = Targets.Count;

            for (int i = 0; i < count; i++)
            {
                var t = Targets[i];
                if (t == null || t.Object == null || t.Weight <= 0.0001f)
                    continue;
                float w = t.Weight;
                weightSum += w;
                if (w > maxWeight) maxWeight = w;
                avgPos += t.Object.position * w;
            }

            if (weightSum <= 0.0001f)
            {
                m_ValidMembers = false;
                m_BoundingBox = new Bounds(transform.position, Vector3.zero);
                m_BoundingSphere = new BoundingSphere(transform.position, 0f);
                return;
            }

            avgPos /= weightSum;
            m_ValidMembers = true;
            m_WeightSum = weightSum;
            m_MaxWeight = maxWeight;
            m_AveragePos = avgPos;

            // Pass 2: weighted AABB and BoundingSphere
            Vector3 minPt = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            Vector3 maxPt = new Vector3(float.MinValue, float.MinValue, float.MinValue);

            for (int i = 0; i < count; i++)
            {
                var t = Targets[i];
                if (t == null || t.Object == null || t.Weight <= 0.0001f)
                    continue;
                BoundingSphere s = WeightedMemberBounds(t, avgPos, maxWeight);
                Vector3 rVec = new Vector3(s.radius, s.radius, s.radius);
                Vector3 lo = s.position - rVec;
                Vector3 hi = s.position + rVec;
                if (lo.x < minPt.x) minPt.x = lo.x;
                if (lo.y < minPt.y) minPt.y = lo.y;
                if (lo.z < minPt.z) minPt.z = lo.z;
                if (hi.x > maxPt.x) maxPt.x = hi.x;
                if (hi.y > maxPt.y) maxPt.y = hi.y;
                if (hi.z > maxPt.z) maxPt.z = hi.z;
            }

            Vector3 boxCenter = (minPt + maxPt) * 0.5f;
            Vector3 boxSize = maxPt - minPt;
            m_BoundingBox = new Bounds(boxCenter, boxSize);

            // Compute minimal enclosing sphere centered at boxCenter (tight for weighted member spheres)
            float sphereRadius = 0f;
            for (int i = 0; i < count; i++)
            {
                var t = Targets[i];
                if (t == null || t.Object == null || t.Weight <= 0.0001f)
                    continue;
                BoundingSphere s = WeightedMemberBounds(t, avgPos, maxWeight);
                float d = Vector3.Distance(boxCenter, s.position) + s.radius;
                if (d > sphereRadius) sphereRadius = d;
            }
            m_BoundingSphere = new BoundingSphere(boxCenter, sphereRadius);

            // Update transform position
            transform.position = PositionMode == PositionModes.GroupAverage ? avgPos : m_BoundingSphere.position;

            // Update transform rotation
            if (RotationMode == RotationModes.GroupAverage)
            {
                Vector3 avgFwd = Vector3.zero;
                Vector3 avgUp = Vector3.zero;
                for (int i = 0; i < count; i++)
                {
                    var t = Targets[i];
                    if (t == null || t.Object == null || t.Weight <= 0.0001f)
                        continue;
                    float w = t.Weight / weightSum;
                    Quaternion r = t.Object.rotation;
                    avgFwd += (r * Vector3.forward) * w;
                    avgUp += (r * Vector3.up) * w;
                }
                if (avgFwd.sqrMagnitude > 1e-6f && avgUp.sqrMagnitude > 1e-6f)
                    transform.rotation = Quaternion.LookRotation(avgFwd.normalized, avgUp.normalized);
            }
        }
    }
}
