// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    [global::System.Serializable]
    public partial class AnimationCurveParameter : global::UnityEngine.Rendering.VolumeParameter<global::UnityEngine.AnimationCurve>
    {
        public override object Clone()
        {
            var copy = m_Value != null ? new global::UnityEngine.AnimationCurve(m_Value.keys) : null;
            return new AnimationCurveParameter(copy, overrideState);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = 17;
                hash = hash * 23 + overrideState.GetHashCode();
                if (m_Value != null)
                    hash = hash * 23 + m_Value.GetHashCode();
                return hash;
            }
        }

        public override void Interp(global::UnityEngine.AnimationCurve lhsCurve, global::UnityEngine.AnimationCurve rhsCurve, float t)
        {
            m_Value = t > 0f ? rhsCurve : lhsCurve;
        }

        public override void SetValue(global::UnityEngine.Rendering.VolumeParameter parameter)
        {
            if (parameter is AnimationCurveParameter other)
                m_Value = other.m_Value != null ? new global::UnityEngine.AnimationCurve(other.m_Value.keys) : null;
        }
    }
}
