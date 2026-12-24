using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Unity.Mathematics;

namespace UnityEngine.Splines
{
    [Serializable]
    public class Spline : ISpline, IList<BezierKnot>
    {
        private const int SegmentResolution = CurveUtility.DefaultLutResolution;

        [Serializable]
        internal sealed class MetaData
        {
            public TangentMode Mode;
            public float Tension;

            [NonSerialized]
            internal DistanceToInterpolation[] m_DistanceToInterpolation;

            [NonSerialized]
            internal float3[] m_UpVectors;

            [NonSerialized]
            internal bool m_LengthDirty = true;

            [NonSerialized]
            internal bool m_UpVectorsDirty = true;

            public MetaData()
            {
                Mode = TangentMode.Broken;
                Tension = SplineUtility.CatmullRomTension;
            }

            public MetaData(MetaData copy)
            {
                Mode = copy.Mode;
                Tension = copy.Tension;
            }

            public void InvalidateCache()
            {
                m_LengthDirty = true;
                m_UpVectorsDirty = true;
            }
        }

        [SerializeField, HideInInspector]
        private SplineType m_EditModeType = SplineType.Bezier;

        [SerializeField]
        private List<BezierKnot> m_Knots = new List<BezierKnot>();

        [SerializeField, HideInInspector]
        private List<MetaData> m_MetaData = new List<MetaData>();

        [SerializeField]
        private bool m_Closed;

        [SerializeField]
        private SplineDataDictionary<int> m_IntData = new SplineDataDictionary<int>();

        [SerializeField]
        private SplineDataDictionary<float> m_FloatData = new SplineDataDictionary<float>();

        [SerializeField]
        private SplineDataDictionary<float4> m_Float4Data = new SplineDataDictionary<float4>();

        [SerializeField]
        private SplineDataDictionary<Object> m_ObjectData = new SplineDataDictionary<Object>();

        [NonSerialized]
        private float m_Length = -1f;

        [NonSerialized]
        private float[] m_CumulativeLengths;

        [NonSerialized]
        private int m_CumulativeCount;

        [NonSerialized]
        internal int m_Version;

        public static event Action<Spline, int, SplineModification> Changed;

        [Obsolete("Deprecated, use Changed instead.")]
        public event Action changed;

        public int Count => m_Knots.Count;

        public bool IsReadOnly => false;

        public bool Closed
        {
            get => m_Closed;
            set
            {
                if (m_Closed == value)
                    return;
                m_Closed = value;
                CheckAutoSmoothValues();
                SetDirty(SplineModification.ClosedModified);
            }
        }

        [Obsolete("Use GetTangentMode and SetTangentMode.")]
        public SplineType EditType
        {
            get => m_EditModeType;
            set
            {
                if (m_EditModeType == value)
                    return;
                m_EditModeType = value;
                var mode = value == SplineType.CatmullRom
                    ? TangentMode.AutoSmooth
                    : (value == SplineType.Linear ? TangentMode.Linear : TangentMode.Broken);
                SetTangentMode(mode);
            }
        }

        public IEnumerable<BezierKnot> Knots
        {
            get => m_Knots;
            set
            {
                m_Knots.Clear();
                m_MetaData.Clear();
                if (value != null)
                {
                    foreach (var k in value)
                    {
                        m_Knots.Add(k);
                        m_MetaData.Add(new MetaData { Mode = TangentMode.Broken, Tension = SplineUtility.CatmullRomTension });
                    }
                }
                SetDirty(SplineModification.Default);
            }
        }

        public BezierKnot this[int index]
        {
            get => m_Knots[index];
            set => SetKnot(index, value);
        }

        public Spline()
        {
        }

        public Spline(int knotCapacity, bool closed = false)
        {
            m_Knots = new List<BezierKnot>(math.max(0, knotCapacity));
            m_MetaData = new List<MetaData>(math.max(0, knotCapacity));
            m_Closed = closed;
        }

        public Spline(IEnumerable<BezierKnot> knots, bool closed = false)
        {
            m_Closed = closed;
            if (knots != null)
            {
                foreach (var k in knots)
                {
                    m_Knots.Add(k);
                    m_MetaData.Add(new MetaData { Mode = TangentMode.Broken, Tension = SplineUtility.CatmullRomTension });
                }
            }
        }

        public Spline(IEnumerable<float3> knotPositions, TangentMode tangentMode = TangentMode.AutoSmooth, bool closed = false)
        {
            m_Closed = closed;
            if (knotPositions != null)
            {
                float tension = tangentMode == TangentMode.AutoSmooth ? SplineUtility.DefaultTension : SplineUtility.CatmullRomTension;
                foreach (var pos in knotPositions)
                {
                    m_Knots.Add(new BezierKnot(pos));
                    m_MetaData.Add(new MetaData { Mode = tangentMode, Tension = tension });
                }
                CheckAutoSmoothValues();
            }
        }

        public Spline(Spline spline)
        {
            Copy(spline);
        }

        public void Copy(Spline copyFrom)
        {
            if (copyFrom == null || ReferenceEquals(copyFrom, this))
                return;

            m_Closed = copyFrom.m_Closed;
            m_EditModeType = copyFrom.m_EditModeType;

            m_Knots.Clear();
            m_Knots.AddRange(copyFrom.m_Knots);

            copyFrom.EnsureMetaDataValid();
            m_MetaData.Clear();
            for (int i = 0; i < copyFrom.m_MetaData.Count; i++)
                m_MetaData.Add(new MetaData(copyFrom.m_MetaData[i]));

            CopyDataDictionary(copyFrom.m_IntData, m_IntData);
            CopyDataDictionary(copyFrom.m_FloatData, m_FloatData);
            CopyDataDictionary(copyFrom.m_Float4Data, m_Float4Data);
            CopyDataDictionary(copyFrom.m_ObjectData, m_ObjectData);

            SetDirty(SplineModification.Default);
        }

        internal void CopyTransformedNoNotify(Spline source, float4x4 matrix)
        {
            m_Closed = source.m_Closed;
            int count = source.m_Knots.Count;

            m_Knots.Clear();
            if (m_Knots.Capacity < count)
                m_Knots.Capacity = count;

            for (int i = 0; i < count; i++)
                m_Knots.Add(source.m_Knots[i].Transform(matrix));

            // Reuse existing MetaData entries and their cached LUT arrays to stay zero-alloc on transform updates
            while (m_MetaData.Count < count)
                m_MetaData.Add(new MetaData { Mode = TangentMode.Broken, Tension = SplineUtility.CatmullRomTension });
            if (m_MetaData.Count > count)
                m_MetaData.RemoveRange(count, m_MetaData.Count - count);

            for (int i = 0; i < count; i++)
            {
                var meta = m_MetaData[i];
                meta.Mode = TangentMode.Broken;
                meta.Tension = SplineUtility.CatmullRomTension;
                meta.InvalidateCache();
            }

            m_Length = -1f;
            m_Version++;
            Warmup();
        }

        internal void ReplaceKnotsPreserveData(BezierKnot[] knots, TangentMode[] modes, float[] tensions, bool closed)
        {
            m_Closed = closed;
            m_Knots.Clear();
            m_MetaData.Clear();
            for (int i = 0; i < knots.Length; i++)
            {
                m_Knots.Add(knots[i]);
                m_MetaData.Add(new MetaData { Mode = modes[i], Tension = tensions[i] });
            }
            SetDirty(SplineModification.Default);
        }

        private static void CopyDataDictionary<T>(SplineDataDictionary<T> src, SplineDataDictionary<T> dst)
        {
            dst.Clear();
            if (src == null)
                return;
            foreach (var kv in src)
            {
                var cloned = new SplineData<T>
                {
                    PathIndexUnit = kv.Value.PathIndexUnit,
                    DefaultValue = kv.Value.DefaultValue
                };
                for (int i = 0; i < kv.Value.Count; i++)
                    cloned.Add(kv.Value[i]);
                dst[kv.Key] = cloned;
            }
        }

        internal void EnsureMetaDataValid()
        {
            while (m_MetaData.Count < m_Knots.Count)
                m_MetaData.Add(new MetaData { Mode = TangentMode.Broken, Tension = SplineUtility.CatmullRomTension });
            if (m_MetaData.Count > m_Knots.Count)
                m_MetaData.RemoveRange(m_Knots.Count, m_MetaData.Count - m_Knots.Count);
        }

        public TangentMode GetTangentMode(int index)
        {
            EnsureMetaDataValid();
            return m_MetaData[index].Mode;
        }

        public float GetAutoSmoothTension(int index)
        {
            EnsureMetaDataValid();
            return m_MetaData[index].Tension;
        }

        public void SetTangentMode(TangentMode mode)
        {
            if (m_Knots.Count == 0)
                return;
            SetTangentMode(new SplineRange(0, m_Knots.Count), mode);
        }

        public void SetTangentMode(int index, TangentMode mode, BezierTangent main = BezierTangent.Out)
        {
            SetTangentModeNoNotify(index, mode, main);
            SetDirty(SplineModification.KnotModified, index);
        }

        public void SetTangentMode(SplineRange range, TangentMode mode, BezierTangent main = BezierTangent.Out)
        {
            for (int i = 0; i < range.Count; i++)
            {
                int idx = range[i];
                if (idx >= 0 && idx < m_Knots.Count)
                    SetTangentModeNoNotify(idx, mode, main);
            }
            SetDirty(SplineModification.KnotModified);
        }

        public void SetTangentModeNoNotify(int index, TangentMode mode, BezierTangent main = BezierTangent.Out)
        {
            EnsureMetaDataValid();
            if (index < 0 || index >= m_Knots.Count)
                return;

            m_MetaData[index].Mode = mode;
            EnforceTangentModeNoNotify(index, main);
            InvalidateCurveCacheAround(index);
        }

        public void SetAutoSmoothTension(int index, float tension)
        {
            SetAutoSmoothTensionNoNotify(index, tension);
            SetDirty(SplineModification.KnotModified, index);
        }

        public void SetAutoSmoothTension(SplineRange range, float tension)
        {
            SetAutoSmoothTensionNoNotify(range, tension);
            SetDirty(SplineModification.KnotModified);
        }

        public void SetAutoSmoothTensionNoNotify(int index, float tension)
        {
            EnsureMetaDataValid();
            if (index < 0 || index >= m_Knots.Count)
                return;
            m_MetaData[index].Tension = math.clamp(tension, 0f, 1f);
            if (m_MetaData[index].Mode == TangentMode.AutoSmooth)
                ApplyAutoSmooth(index);
            InvalidateCurveCacheAround(index);
        }

        public void SetAutoSmoothTensionNoNotify(SplineRange range, float tension)
        {
            for (int i = 0; i < range.Count; i++)
                SetAutoSmoothTensionNoNotify(range[i], tension);
        }

        public void EnforceTangentModeNoNotify(int index)
        {
            EnforceTangentModeNoNotify(index, BezierTangent.Out);
        }

        public void EnforceTangentModeNoNotify(SplineRange range)
        {
            for (int i = 0; i < range.Count; i++)
                EnforceTangentModeNoNotify(range[i], BezierTangent.Out);
        }

        private void EnforceTangentModeNoNotify(int index, BezierTangent main)
        {
            EnsureMetaDataValid();
            if (index < 0 || index >= m_Knots.Count)
                return;

            TangentMode mode = m_MetaData[index].Mode;
            BezierKnot knot = m_Knots[index];

            switch (mode)
            {
                case TangentMode.AutoSmooth:
                    ApplyAutoSmooth(index);
                    break;
                case TangentMode.Linear:
                    knot.TangentIn = float3.zero;
                    knot.TangentOut = float3.zero;
                    m_Knots[index] = knot;
                    break;
                case TangentMode.Mirrored:
                    if (main == BezierTangent.Out)
                        knot.TangentIn = -knot.TangentOut;
                    else
                        knot.TangentOut = -knot.TangentIn;
                    m_Knots[index] = knot;
                    break;
                case TangentMode.Continuous:
                    if (main == BezierTangent.Out)
                    {
                        float outLenSq = math.lengthsq(knot.TangentOut);
                        if (outLenSq > 1e-10f)
                        {
                            float inLen = math.length(knot.TangentIn);
                            knot.TangentIn = -(knot.TangentOut * math.rsqrt(outLenSq)) * inLen;
                        }
                    }
                    else
                    {
                        float inLenSq = math.lengthsq(knot.TangentIn);
                        if (inLenSq > 1e-10f)
                        {
                            float outLen = math.length(knot.TangentOut);
                            knot.TangentOut = -(knot.TangentIn * math.rsqrt(inLenSq)) * outLen;
                        }
                    }
                    m_Knots[index] = knot;
                    break;
                case TangentMode.Broken:
                default:
                    break;
            }

            InvalidateCurveCacheAround(index);
        }

        private void ApplyAutoSmooth(int index)
        {
            int count = m_Knots.Count;
            if (count == 0 || index < 0 || index >= count)
                return;

            BezierKnot cur = m_Knots[index];
            float tension = m_MetaData[index].Tension;
            float3 normal = math.rotate(
                math.lengthsq(cur.Rotation.value) > 1e-12f ? cur.Rotation : quaternion.identity,
                new float3(0f, 1f, 0f));

            if (count == 1)
            {
                cur.TangentIn = float3.zero;
                cur.TangentOut = float3.zero;
                m_Knots[index] = cur;
                return;
            }

            float3 prevPos;
            float3 nextPos;

            if (m_Closed)
            {
                prevPos = m_Knots[(index - 1 + count) % count].Position;
                nextPos = m_Knots[(index + 1) % count].Position;
            }
            else
            {
                prevPos = index > 0 ? m_Knots[index - 1].Position : cur.Position;
                nextPos = index < count - 1 ? m_Knots[index + 1].Position : cur.Position;
            }

            m_Knots[index] = SplineUtility.GetAutoSmoothKnot(cur.Position, prevPos, nextPos, normal, tension);
        }

        private void CheckAutoSmoothValues()
        {
            EnsureMetaDataValid();
            for (int i = 0; i < m_Knots.Count; i++)
            {
                if (m_MetaData[i].Mode == TangentMode.AutoSmooth)
                    ApplyAutoSmooth(i);
            }
        }

        private void CheckAutoSmoothNeighbors(int index)
        {
            int count = m_Knots.Count;
            if (count == 0)
                return;
            EnsureMetaDataValid();

            if (index >= 0 && index < count && m_MetaData[index].Mode == TangentMode.AutoSmooth)
            {
                ApplyAutoSmooth(index);
                InvalidateCurveCacheAround(index);
            }

            int prev = index - 1;
            if (prev < 0 && m_Closed) prev = count - 1;
            if (prev >= 0 && prev < count && m_MetaData[prev].Mode == TangentMode.AutoSmooth)
            {
                ApplyAutoSmooth(prev);
                InvalidateCurveCacheAround(prev);
            }

            int next = index + 1;
            if (next >= count && m_Closed) next = 0;
            if (next >= 0 && next < count && m_MetaData[next].Mode == TangentMode.AutoSmooth)
            {
                ApplyAutoSmooth(next);
                InvalidateCurveCacheAround(next);
            }
        }

        public void SetKnot(int index, BezierKnot value, BezierTangent main = BezierTangent.Out)
        {
            SetKnotNoNotify(index, value, main);
            SetDirty(SplineModification.KnotModified, index);
        }

        public void SetKnotNoNotify(int index, BezierKnot value, BezierTangent main = BezierTangent.Out)
        {
            EnsureMetaDataValid();
            m_Knots[index] = value;
            EnforceTangentModeNoNotify(index, main);
            CheckAutoSmoothNeighbors(index);
            InvalidateCurveCacheAround(index);
        }

        public void Add(BezierKnot item)
        {
            Add(item, TangentMode.Broken, SplineUtility.CatmullRomTension);
        }

        public void Add(BezierKnot item, TangentMode mode)
        {
            Add(item, mode, mode == TangentMode.AutoSmooth ? SplineUtility.DefaultTension : SplineUtility.CatmullRomTension);
        }

        public void Add(BezierKnot item, TangentMode mode, float tension)
        {
            Insert(m_Knots.Count, item, mode, tension);
        }

        public void Add(float3 knotPosition, TangentMode tangentMode = TangentMode.AutoSmooth)
        {
            Add(new BezierKnot(knotPosition), tangentMode);
        }

        public void AddRange(IEnumerable<float3> knotPositions, TangentMode tangentMode = TangentMode.AutoSmooth)
        {
            if (knotPositions == null)
                return;
            foreach (var pos in knotPositions)
                Add(pos, tangentMode);
        }

        public void Add(Spline spline)
        {
            if (spline == null || spline.Count == 0)
                return;
            spline.EnsureMetaDataValid();
            int count = spline.Count;
            if (ReferenceEquals(spline, this))
            {
                var knotsCopy = new BezierKnot[count];
                var modesCopy = new TangentMode[count];
                var tensionsCopy = new float[count];
                for (int i = 0; i < count; i++)
                {
                    knotsCopy[i] = spline.m_Knots[i];
                    modesCopy[i] = spline.m_MetaData[i].Mode;
                    tensionsCopy[i] = spline.m_MetaData[i].Tension;
                }
                for (int i = 0; i < count; i++)
                    Add(knotsCopy[i], modesCopy[i], tensionsCopy[i]);
                return;
            }
            for (int i = 0; i < count; i++)
                Add(spline.m_Knots[i], spline.m_MetaData[i].Mode, spline.m_MetaData[i].Tension);
        }

        public void Insert(int index, BezierKnot knot)
        {
            Insert(index, knot, TangentMode.Broken, SplineUtility.CatmullRomTension);
        }

        public void Insert(int index, BezierKnot knot, TangentMode mode)
        {
            Insert(index, knot, mode, mode == TangentMode.AutoSmooth ? SplineUtility.DefaultTension : SplineUtility.CatmullRomTension);
        }

        public void Insert(int index, BezierKnot knot, TangentMode mode, float tension)
        {
            EnsureMetaDataValid();
            m_Knots.Insert(index, knot);
            m_MetaData.Insert(index, new MetaData { Mode = mode, Tension = math.clamp(tension, 0f, 1f) });
            EnforceTangentModeNoNotify(index, BezierTangent.Out);
            CheckAutoSmoothNeighbors(index);
            SetDirty(SplineModification.KnotInserted, index);
        }

        public void Insert(int index, float3 knotPosition, TangentMode tangentMode = TangentMode.AutoSmooth)
        {
            Insert(index, new BezierKnot(knotPosition), tangentMode);
        }

        public void InsertRange(int index, IEnumerable<float3> knotPositions, TangentMode tangentMode = TangentMode.AutoSmooth)
        {
            if (knotPositions == null)
                return;
            int offset = 0;
            foreach (var pos in knotPositions)
                Insert(index + offset++, pos, tangentMode);
        }

        public bool Remove(BezierKnot item)
        {
            int idx = m_Knots.IndexOf(item);
            if (idx < 0)
                return false;
            RemoveAt(idx);
            return true;
        }

        public void RemoveAt(int index)
        {
            EnsureMetaDataValid();
            float prevLen = index > 0 ? GetCurveLength(index - 1) : (m_Closed && m_Knots.Count > 1 ? GetCurveLength(m_Knots.Count - 1) : 0f);
            float nextLen = index < m_Knots.Count - 1 ? GetCurveLength(index) : (m_Closed && m_Knots.Count > 1 ? GetCurveLength(index) : 0f);

            m_Knots.RemoveAt(index);
            m_MetaData.RemoveAt(index);
            if (m_Knots.Count > 0)
                CheckAutoSmoothNeighbors(math.min(index, m_Knots.Count - 1));
            SetDirty(SplineModification.KnotRemoved, index, prevLen, nextLen);
        }

        public void Clear()
        {
            m_Knots.Clear();
            m_MetaData.Clear();
            m_Length = 0f;
            m_CumulativeCount = 0;
            SetDirty(SplineModification.Default);
        }

        public void Resize(int newSize)
        {
            if (newSize < 0)
                throw new ArgumentOutOfRangeException(nameof(newSize));
            EnsureMetaDataValid();
            if (newSize == m_Knots.Count)
                return;

            if (newSize < m_Knots.Count)
            {
                m_Knots.RemoveRange(newSize, m_Knots.Count - newSize);
                m_MetaData.RemoveRange(newSize, m_MetaData.Count - newSize);
            }
            else
            {
                while (m_Knots.Count < newSize)
                {
                    m_Knots.Add(new BezierKnot(float3.zero));
                    m_MetaData.Add(new MetaData { Mode = TangentMode.Broken, Tension = SplineUtility.CatmullRomTension });
                }
            }

            CheckAutoSmoothValues();
            SetDirty(SplineModification.Default);
        }

        public bool Contains(BezierKnot item) => m_Knots.Contains(item);
        public int IndexOf(BezierKnot item) => m_Knots.IndexOf(item);
        public void CopyTo(BezierKnot[] array, int arrayIndex) => m_Knots.CopyTo(array, arrayIndex);
        public BezierKnot[] ToArray() => m_Knots.ToArray();

        public BezierCurve GetCurve(int index)
        {
            int count = m_Knots.Count;
            if (count == 0)
                return default;
            if (count == 1)
                return new BezierCurve(m_Knots[0], m_Knots[0]);
            int i0 = math.clamp(index, 0, count - 1);
            int i1 = (i0 + 1) % count;
            return new BezierCurve(m_Knots[i0], m_Knots[i1]);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void EnsureCurveLengthCache(int index)
        {
            EnsureMetaDataValid();
            var meta = m_MetaData[index];
            if (!meta.m_LengthDirty && meta.m_DistanceToInterpolation != null)
                return;

            if (meta.m_DistanceToInterpolation == null || meta.m_DistanceToInterpolation.Length != SegmentResolution)
                meta.m_DistanceToInterpolation = new DistanceToInterpolation[SegmentResolution];

            CurveUtility.CalculateCurveLengths(GetCurve(index), meta.m_DistanceToInterpolation);
            meta.m_LengthDirty = false;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void EnsureCurveUpVectorCache(int index)
        {
            EnsureMetaDataValid();
            var meta = m_MetaData[index];
            if (!meta.m_UpVectorsDirty && meta.m_UpVectors != null)
                return;

            if (meta.m_UpVectors == null || meta.m_UpVectors.Length != SegmentResolution)
                meta.m_UpVectors = new float3[SegmentResolution];

            int count = m_Knots.Count;
            int i0 = math.clamp(index, 0, count - 1);
            int i1 = (i0 + 1) % count;
            var k0 = m_Knots[i0];
            var k1 = m_Knots[i1];
            float3 startUp = math.rotate(math.lengthsq(k0.Rotation.value) > 1e-12f ? k0.Rotation : quaternion.identity, new float3(0f, 1f, 0f));
            float3 endUp = math.rotate(math.lengthsq(k1.Rotation.value) > 1e-12f ? k1.Rotation : quaternion.identity, new float3(0f, 1f, 0f));
            CurveUtility.EvaluateUpVectors(new BezierCurve(k0, k1), startUp, endUp, meta.m_UpVectors);
            meta.m_UpVectorsDirty = false;
        }

        public float GetCurveLength(int index)
        {
            int count = m_Knots.Count;
            if (count < 2)
                return 0f;
            int maxCurve = m_Closed ? count - 1 : count - 2;
            if (index < 0 || index > maxCurve)
                return 0f;

            EnsureCurveLengthCache(index);
            return m_MetaData[index].m_DistanceToInterpolation[SegmentResolution - 1].Distance;
        }

        public float GetLength()
        {
            if (m_Length >= 0f)
                return m_Length;

            int count = m_Knots.Count;
            if (count < 2)
            {
                m_Length = 0f;
                m_CumulativeCount = 0;
                return 0f;
            }

            int curveCount = m_Closed ? count : count - 1;
            if (m_CumulativeLengths == null || m_CumulativeLengths.Length < curveCount)
                m_CumulativeLengths = new float[curveCount];

            float total = 0f;
            for (int i = 0; i < curveCount; i++)
            {
                total += GetCurveLength(i);
                m_CumulativeLengths[i] = total;
            }

            m_CumulativeCount = curveCount;
            m_Length = total;
            return total;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float GetCurveInterpolation(int curveIndex, float curveDistance)
        {
            int count = m_Knots.Count;
            if (count < 2)
                return 0f;
            int maxCurve = m_Closed ? count - 1 : count - 2;
            if (curveIndex < 0 || curveIndex > maxCurve)
                return 0f;

            EnsureCurveLengthCache(curveIndex);
            return CurveUtility.GetDistanceToInterpolationArray(m_MetaData[curveIndex].m_DistanceToInterpolation, curveDistance);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float3 GetCurveUpVector(int index, float t)
        {
            int count = m_Knots.Count;
            if (count == 0)
                return new float3(0f, 1f, 0f);
            if (count == 1)
                return math.rotate(math.lengthsq(m_Knots[0].Rotation.value) > 1e-12f ? m_Knots[0].Rotation : quaternion.identity, new float3(0f, 1f, 0f));

            int maxCurve = m_Closed ? count - 1 : count - 2;
            int ci = math.clamp(index, 0, maxCurve);
            EnsureCurveUpVectorCache(ci);
            return CurveUtility.SampleUpVectorLut(m_MetaData[ci].m_UpVectors, t);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal int SplineToCurveTFast(float splineT, out float curveT)
        {
            int count = m_Knots.Count;
            if (count <= 1)
            {
                curveT = 0f;
                return 0;
            }

            float totalLength = GetLength();
            int curveCount = m_CumulativeCount;
            float targetDist = math.clamp(splineT, 0f, 1f) * totalLength;

            if (targetDist <= 0f || totalLength <= 1e-12f || curveCount == 0)
            {
                curveT = 0f;
                return 0;
            }

            if (targetDist >= totalLength)
            {
                curveT = 1f;
                return curveCount - 1;
            }

            int lo = 0;
            int hi = curveCount - 1;
            while (lo < hi)
            {
                int mid = (lo + hi) >> 1;
                if (m_CumulativeLengths[mid] < targetDist)
                    lo = mid + 1;
                else
                    hi = mid;
            }

            float prevCum = lo > 0 ? m_CumulativeLengths[lo - 1] : 0f;
            float localDist = targetDist - prevCum;
            curveT = CurveUtility.GetDistanceToInterpolationArray(m_MetaData[lo].m_DistanceToInterpolation, localDist);
            return lo;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal bool EvaluateFast(float t, out float3 position, out float3 tangent, out float3 upVector)
        {
            int count = m_Knots.Count;
            if (count < 1)
            {
                position = float3.zero;
                tangent = float3.zero;
                upVector = new float3(0f, 1f, 0f);
                return false;
            }

            if (count == 1)
            {
                BezierKnot k0 = m_Knots[0];
                position = k0.Position;
                tangent = float3.zero;
                upVector = math.rotate(k0.Rotation, new float3(0f, 1f, 0f));
                return true;
            }

            int ci = SplineToCurveTFast(t, out float ct);
            int next = ci + 1;
            if (next >= count) next = 0;
            BezierKnot a = m_Knots[ci];
            BezierKnot b = m_Knots[next];
            float3 p0 = a.Position;
            float3 p1 = p0 + math.rotate(a.Rotation, a.TangentOut);
            float3 p2 = b.Position + math.rotate(b.Rotation, b.TangentIn);
            float3 p3 = b.Position;

            float u = 1f - ct;
            float u2 = u * u;
            float t2 = ct * ct;
            position = (u2 * u) * p0
                     + (3f * u2 * ct) * p1
                     + (3f * u * t2) * p2
                     + (t2 * ct) * p3;
            tangent = (3f * u2) * (p1 - p0)
                    + (6f * u * ct) * (p2 - p1)
                    + (3f * t2) * (p3 - p2);

            EnsureCurveUpVectorCache(ci);
            upVector = CurveUtility.SampleUpVectorLut(m_MetaData[ci].m_UpVectors, ct);
            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal float CurveToSplineTFast(int curveIndex, float localT)
        {
            int count = m_Knots.Count;
            if (count <= 1)
                return 0f;
            float totalLength = GetLength();
            if (totalLength <= 1e-12f || m_CumulativeCount == 0)
                return 0f;

            int ci = math.clamp(curveIndex, 0, m_CumulativeCount - 1);
            float prevCum = ci > 0 ? m_CumulativeLengths[ci - 1] : 0f;
            EnsureCurveLengthCache(ci);
            var lut = m_MetaData[ci].m_DistanceToInterpolation;

            float scaled = math.clamp(localT, 0f, 1f) * (SegmentResolution - 1);
            int idx = (int)scaled;
            float localDist = idx >= SegmentResolution - 1
                ? lut[SegmentResolution - 1].Distance
                : math.lerp(lut[idx].Distance, lut[idx + 1].Distance, scaled - idx);

            return math.clamp((prevCum + localDist) / totalLength, 0f, 1f);
        }

        public void Warmup()
        {
            int count = m_Knots.Count;
            if (count < 2)
            {
                m_Length = 0f;
                m_CumulativeCount = 0;
                return;
            }

            EnsureMetaDataValid();
            int curveCount = m_Closed ? count : count - 1;
            for (int i = 0; i < curveCount; i++)
            {
                EnsureCurveLengthCache(i);
                EnsureCurveUpVectorCache(i);
            }
            GetLength();
        }

        private void InvalidateCurveCacheAround(int index)
        {
            m_Length = -1f;
            m_Version++;
            int count = m_Knots.Count;
            if (count == 0)
                return;

            EnsureMetaDataValid();
            if (index >= 0 && index < count)
                m_MetaData[index].InvalidateCache();

            int prev = index - 1;
            if (prev < 0 && m_Closed) prev = count - 1;
            if (prev >= 0 && prev < count)
                m_MetaData[prev].InvalidateCache();

            int next = index + 1;
            if (next >= count && m_Closed) next = 0;
            if (next >= 0 && next < count)
                m_MetaData[next].InvalidateCache();
        }

        private void InvalidateAllCaches()
        {
            m_Length = -1f;
            m_Version++;
            for (int i = 0; i < m_MetaData.Count; i++)
                m_MetaData[i].InvalidateCache();
        }

        internal void SetDirty(
            SplineModification modificationEvent,
            int knotIndex = -1,
            float prevCurveLength = 0f,
            float nextCurveLength = 0f)
        {
            m_Version++;
            if (modificationEvent == SplineModification.KnotModified && knotIndex >= 0)
                InvalidateCurveCacheAround(knotIndex);
            else
                InvalidateAllCaches();

            NotifySplineData(new SplineModificationData(this, modificationEvent, knotIndex, prevCurveLength, nextCurveLength));
            OnSplineChanged();
            Changed?.Invoke(this, knotIndex, modificationEvent);
            changed?.Invoke();
        }

        private void NotifySplineData(SplineModificationData data)
        {
            m_IntData?.NotifySplineModified(data);
            m_FloatData?.NotifySplineModified(data);
            m_Float4Data?.NotifySplineModified(data);
            m_ObjectData?.NotifySplineModified(data);
        }

        protected virtual void OnSplineChanged()
        {
        }

        // Embedded typed SplineDataDictionary accessors
        public IEnumerable<string> GetIntDataKeys() => m_IntData.Keys;
        public IEnumerable<SplineData<int>> GetIntDataValues() => m_IntData.Values;
        public bool TryGetIntData(string key, out SplineData<int> data) => m_IntData.TryGetValue(key, out data);
        public SplineData<int> GetOrCreateIntData(string key) => m_IntData.GetOrCreate(key);
        public void SetIntData(string key, SplineData<int> value) => m_IntData[key] = value;
        public bool RemoveIntData(string key) => m_IntData.Remove(key);

        public IEnumerable<string> GetFloatDataKeys() => m_FloatData.Keys;
        public IEnumerable<SplineData<float>> GetFloatDataValues() => m_FloatData.Values;
        public bool TryGetFloatData(string key, out SplineData<float> data) => m_FloatData.TryGetValue(key, out data);
        public SplineData<float> GetOrCreateFloatData(string key) => m_FloatData.GetOrCreate(key);
        public void SetFloatData(string key, SplineData<float> value) => m_FloatData[key] = value;
        public bool RemoveFloatData(string key) => m_FloatData.Remove(key);

        public IEnumerable<string> GetFloat4DataKeys() => m_Float4Data.Keys;
        public IEnumerable<SplineData<float4>> GetFloat4DataValues() => m_Float4Data.Values;
        public bool TryGetFloat4Data(string key, out SplineData<float4> data) => m_Float4Data.TryGetValue(key, out data);
        public SplineData<float4> GetOrCreateFloat4Data(string key) => m_Float4Data.GetOrCreate(key);
        public void SetFloat4Data(string key, SplineData<float4> value) => m_Float4Data[key] = value;
        public bool RemoveFloat4Data(string key) => m_Float4Data.Remove(key);

        public IEnumerable<string> GetObjectDataKeys() => m_ObjectData.Keys;
        public IEnumerable<SplineData<Object>> GetObjectDataValues() => m_ObjectData.Values;
        public bool TryGetObjectData(string key, out SplineData<Object> data) => m_ObjectData.TryGetValue(key, out data);
        public SplineData<Object> GetOrCreateObjectData(string key) => m_ObjectData.GetOrCreate(key);
        public void SetObjectData(string key, SplineData<Object> value) => m_ObjectData[key] = value;
        public bool RemoveObjectData(string key) => m_ObjectData.Remove(key);

        public IEnumerable<string> GetSplineDataKeys(EmbeddedSplineDataType type)
        {
            switch (type)
            {
                case EmbeddedSplineDataType.Int: return GetIntDataKeys();
                case EmbeddedSplineDataType.Float: return GetFloatDataKeys();
                case EmbeddedSplineDataType.Float4: return GetFloat4DataKeys();
                case EmbeddedSplineDataType.Object: return GetObjectDataKeys();
                default: return Array.Empty<string>();
            }
        }

        public IEnumerator<BezierKnot> GetEnumerator() => m_Knots.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
