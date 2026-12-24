// Clean-room Unbound Input System implementation (zero-alloc composite context).
using System;
using System.Collections.Generic;
using Unity.Collections.LowLevel.Unsafe;

namespace UnityEngine.InputSystem
{
    public unsafe partial struct InputBindingCompositeContext
    {
        internal InputAction.CompositePart[] m_Parts;

        public IEnumerable<PartBinding> controls
        {
            get
            {
                var list = new List<PartBinding>();
                if (m_Parts != null)
                {
                    for (int i = 0; i < m_Parts.Length; i++)
                    {
                        if (m_Parts[i].control != null)
                            list.Add(new PartBinding { part = m_Parts[i].partNumber, control = m_Parts[i].control });
                    }
                }
                return list;
            }
        }

        public float EvaluateMagnitude(int partNumber)
        {
            if (m_Parts == null) return 0f;
            float maxMag = 0f;
            for (int i = 0; i < m_Parts.Length; i++)
            {
                if (m_Parts[i].partNumber != partNumber || m_Parts[i].control == null) continue;
                float m = m_Parts[i].control.EvaluateMagnitude();
                if (m > maxMag) maxMag = m;
            }
            return maxMag;
        }

        public TValue ReadValue<TValue>(int partNumber) where TValue : struct, IComparable<TValue>
            => ReadValue<TValue>(partNumber, out _);

        public TValue ReadValue<TValue>(int partNumber, out InputControl sourceControl) where TValue : struct, IComparable<TValue>
        {
            sourceControl = null;
            if (m_Parts == null) return default;
            TValue best = default;
            bool hasAny = false;
            for (int i = 0; i < m_Parts.Length; i++)
            {
                if (m_Parts[i].partNumber != partNumber) continue;
                var ctrl = m_Parts[i].control;
                if (ctrl == null) continue;
                TValue v = ReadControlValue<TValue>(ctrl, m_Parts[i].processors);
                if (!hasAny || v.CompareTo(best) > 0)
                {
                    best = v;
                    sourceControl = ctrl;
                    hasAny = true;
                }
            }
            return best;
        }

        public TValue ReadValue<TValue, TComparer>(int partNumber, TComparer comparer = default)
            where TValue : struct where TComparer : IComparer<TValue>
            => ReadValue<TValue, TComparer>(partNumber, out _, comparer);

        public TValue ReadValue<TValue, TComparer>(int partNumber, out InputControl sourceControl, TComparer comparer = default)
            where TValue : struct where TComparer : IComparer<TValue>
        {
            sourceControl = null;
            if (m_Parts == null) return default;
            TValue best = default;
            bool hasAny = false;
            for (int i = 0; i < m_Parts.Length; i++)
            {
                if (m_Parts[i].partNumber != partNumber) continue;
                var ctrl = m_Parts[i].control;
                if (ctrl == null) continue;
                TValue v = ReadControlValue<TValue>(ctrl, m_Parts[i].processors);
                if (!hasAny || comparer.Compare(v, best) > 0)
                {
                    best = v;
                    sourceControl = ctrl;
                    hasAny = true;
                }
            }
            return best;
        }

        public bool ReadValueAsButton(int partNumber)
        {
            if (m_Parts == null) return false;
            for (int i = 0; i < m_Parts.Length; i++)
            {
                if (m_Parts[i].partNumber != partNumber) continue;
                var ctrl = m_Parts[i].control;
                if (ctrl == null) continue;
                if (ctrl is Controls.ButtonControl btn)
                {
                    if (btn.isPressed) return true;
                }
                else if (ctrl is InputControl<float> fc)
                {
                    if (fc.ReadValue() >= InputSystem.settings.defaultButtonPressPoint) return true;
                }
                else if (ctrl.EvaluateMagnitude() >= InputSystem.settings.defaultButtonPressPoint)
                {
                    return true;
                }
            }
            return false;
        }

        public void ReadValue(int partNumber, void* buffer, int bufferSize)
        {
            if (m_Parts == null || buffer == null || bufferSize <= 0) return;
            int bestIdx = -1;
            float bestRank = float.NegativeInfinity;
            for (int i = 0; i < m_Parts.Length; i++)
            {
                if (m_Parts[i].partNumber != partNumber) continue;
                var ctrl = m_Parts[i].control;
                if (ctrl == null || ctrl.currentStatePtr == null) continue;
                float m = ctrl.EvaluateMagnitude();
                float rank = m >= 0f ? m
                    : (ctrl.defaultStatePtr != null && ctrl.CompareValue(ctrl.currentStatePtr, ctrl.defaultStatePtr) ? 1f : 0f);
                if (bestIdx < 0 || rank > bestRank)
                {
                    bestRank = rank;
                    bestIdx = i;
                }
            }
            if (bestIdx >= 0)
            {
                var ctrl = m_Parts[bestIdx].control;
                ctrl.ReadValueFromStateIntoBuffer(ctrl.currentStatePtr, buffer, bufferSize);
                var procs = m_Parts[bestIdx].processors;
                if (procs != null && procs.Length > 0)
                {
                    for (int p = 0; p < procs.Length; p++)
                        procs[p]?.Process(buffer, bufferSize, ctrl);
                }
            }
        }

        public object ReadValueAsObject(int partNumber)
        {
            if (m_Parts == null) return null;
            int bestIdx = -1;
            float bestRank = float.NegativeInfinity;
            for (int i = 0; i < m_Parts.Length; i++)
            {
                if (m_Parts[i].partNumber != partNumber) continue;
                var ctrl = m_Parts[i].control;
                if (ctrl == null || ctrl.currentStatePtr == null) continue;
                float m = ctrl.EvaluateMagnitude();
                float rank = m >= 0f ? m
                    : (ctrl.defaultStatePtr != null && ctrl.CompareValue(ctrl.currentStatePtr, ctrl.defaultStatePtr) ? 1f : 0f);
                if (bestIdx < 0 || rank > bestRank)
                {
                    bestRank = rank;
                    bestIdx = i;
                }
            }
            if (bestIdx >= 0)
            {
                var ctrl = m_Parts[bestIdx].control;
                object val = ctrl.ReadValueFromStateAsObject(ctrl.currentStatePtr);
                var procs = m_Parts[bestIdx].processors;
                if (val != null && procs != null && procs.Length > 0)
                {
                    for (int p = 0; p < procs.Length; p++)
                        if (procs[p] != null) val = procs[p].ProcessAsObject(val, ctrl);
                }
                return val;
            }
            return null;
        }

        public double GetPressTime(int partNumber)
        {
            if (m_Parts == null) return 0.0;
            double best = 0.0;
            for (int i = 0; i < m_Parts.Length; i++)
            {
                if (m_Parts[i].partNumber != partNumber) continue;
                if (m_Parts[i].pressTime > best) best = m_Parts[i].pressTime;
            }
            return best;
        }

        private static TValue ReadControlValue<TValue>(InputControl ctrl, InputProcessor[] processors) where TValue : struct
        {
            TValue val = default;
            if (ctrl is InputControl<TValue> typed)
            {
                val = typed.ReadValue();
            }
            else if (ctrl.currentStatePtr != null)
            {
                int sz = UnsafeUtility.SizeOf<TValue>();
                if (sz == ctrl.valueSizeInBytes)
                    ctrl.ReadValueFromStateIntoBuffer(ctrl.currentStatePtr, UnsafeUtility.AddressOf(ref val), sz);
            }
            if (processors != null && processors.Length > 0)
            {
                int sz = UnsafeUtility.SizeOf<TValue>();
                void* ptr = UnsafeUtility.AddressOf(ref val);
                for (int p = 0; p < processors.Length; p++)
                    processors[p]?.Process(ptr, sz, ctrl);
            }
            return val;
        }

        public unsafe partial struct PartBinding
        {
            public int part { get; set; }
            public InputControl control { get; set; }
        }
    }
}
