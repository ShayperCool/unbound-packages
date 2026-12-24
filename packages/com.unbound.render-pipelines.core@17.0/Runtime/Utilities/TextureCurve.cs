// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

using System;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace UnityEngine.Rendering
{
    [Serializable]
    public partial class TextureCurve : IDisposable
    {
        private const int k_Precision = 128;
        private const float k_Step = 1.0f / k_Precision;

        [SerializeField]
        private bool m_Loop;
        [SerializeField]
        private float m_ZeroValue;
        [SerializeField]
        private float m_Range;
        [SerializeField]
        private AnimationCurve m_Curve;

        private AnimationCurve m_LoopingCurve;
        private Texture2D m_Texture;
        private bool m_IsCurveDirty;
        private bool m_IsTextureDirty;

        [field: SerializeField]
        public int length { get; private set; }

        public Keyframe this[int index] => m_Curve[index];

        public TextureCurve(AnimationCurve baseCurve, float zeroValue, bool loop, in Vector2 bounds)
            : this(baseCurve != null ? baseCurve.keys : Array.Empty<Keyframe>(), zeroValue, loop, in bounds)
        {
        }

        public TextureCurve(Keyframe[] keys, float zeroValue, bool loop, in Vector2 bounds)
        {
            m_Curve = new AnimationCurve(keys ?? Array.Empty<Keyframe>());
            m_ZeroValue = zeroValue;
            m_Loop = loop;
            m_Range = Mathf.Max(bounds.y - bounds.x, 1e-5f);
            length = m_Curve.length;
            SetDirty();
        }

        public void Dispose()
        {
            Release();
        }

        public void Release()
        {
            if (m_Texture != null)
            {
                CoreUtils.Destroy(m_Texture);
                m_Texture = null;
            }
        }

        public void SetDirty()
        {
            m_IsCurveDirty = true;
            m_IsTextureDirty = true;
        }

        private static GraphicsFormat GetTextureFormat()
        {
            if (SystemInfo.IsFormatSupported(GraphicsFormat.R16_SFloat, GraphicsFormatUsage.Sample))
                return GraphicsFormat.R16_SFloat;
            if (SystemInfo.IsFormatSupported(GraphicsFormat.R32_SFloat, GraphicsFormatUsage.Sample))
                return GraphicsFormat.R32_SFloat;
            return GraphicsFormat.R8G8B8A8_UNorm;
        }

        public Texture2D GetTexture()
        {
            if (m_Curve == null)
                m_Curve = new AnimationCurve();
            length = m_Curve.length;

            if (m_Texture == null)
            {
                var fmt = GetTextureFormat();
                m_Texture = new Texture2D(k_Precision, 1, fmt, TextureCreationFlags.None)
                {
                    name = "CurveTexture",
                    hideFlags = HideFlags.HideAndDontSave,
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp,
                    anisoLevel = 0,
                };
                m_IsTextureDirty = true;
            }

            if (m_IsTextureDirty)
            {
                var pixels = new Color[k_Precision];
                for (int i = 0; i < k_Precision; i++)
                {
                    float v = Evaluate(i * k_Step);
                    pixels[i] = new Color(v, v, v, v);
                }
                m_Texture.SetPixels(pixels);
                m_Texture.Apply(false, false);
                m_IsTextureDirty = false;
            }

            return m_Texture;
        }

        public float Evaluate(float time)
        {
            if (m_Curve == null || m_Curve.length == 0)
                return m_ZeroValue;

            if (!m_Loop || m_Curve.length == 1)
                return m_Curve.Evaluate(time);

            if (m_IsCurveDirty || m_LoopingCurve == null)
            {
                int n = m_Curve.length;
                var keys = new Keyframe[n + 2];
                for (int i = 0; i < n; i++)
                    keys[i + 1] = m_Curve[i];
                var first = m_Curve[0];
                var last = m_Curve[n - 1];
                float range = m_Range > 0f ? m_Range : 1f;
                keys[0] = new Keyframe(last.time - range, last.value, last.inTangent, last.outTangent);
                keys[n + 1] = new Keyframe(first.time + range, first.value, first.inTangent, first.outTangent);
                m_LoopingCurve = new AnimationCurve(keys);
                m_IsCurveDirty = false;
            }

            return m_LoopingCurve.Evaluate(time);
        }

        public int AddKey(float time, float value)
        {
            if (m_Curve == null) m_Curve = new AnimationCurve();
            int idx = m_Curve.AddKey(time, value);
            if (idx >= 0)
            {
                length = m_Curve.length;
                SetDirty();
            }
            return idx;
        }

        public int MoveKey(int index, in Keyframe key)
        {
            if (m_Curve == null) return -1;
            int idx = m_Curve.MoveKey(index, key);
            SetDirty();
            return idx;
        }

        public void RemoveKey(int index)
        {
            if (m_Curve == null) return;
            m_Curve.RemoveKey(index);
            length = m_Curve.length;
            SetDirty();
        }

        public void SmoothTangents(int index, float weight)
        {
            if (m_Curve == null) return;
            m_Curve.SmoothTangents(index, weight);
            SetDirty();
        }
    }
}
