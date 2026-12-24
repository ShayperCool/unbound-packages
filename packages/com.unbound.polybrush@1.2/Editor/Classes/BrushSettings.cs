// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using UnityEngine;
using UnityEngine.Polybrush;

namespace UnityEditor.Polybrush
{
    internal class BrushSettings : PolyAsset, IHasDefault
    {
        [SerializeField]
        internal float brushRadiusMin = 0.001f;

        [SerializeField]
        internal float brushRadiusMax = 5f;

        [SerializeField]
        private float _radius = 1f;

        [SerializeField]
        private float _falloff = 0.5f;

        [SerializeField]
        private float _strength = 1f;

        [SerializeField]
        private AnimationCurve _curve = new AnimationCurve(
            new Keyframe(0f, 1f, 0f, -1f),
            new Keyframe(1f, 0f, -1f, 0f));

        public bool allowNonNormalizedFalloff = false;

        internal float radius
        {
            get => _radius;
            set => _radius = Mathf.Clamp(value, brushRadiusMin, brushRadiusMax);
        }

        internal float falloff
        {
            get => _falloff;
            set => _falloff = Mathf.Clamp01(value);
        }

        internal float strength
        {
            get => _strength;
            set => _strength = Mathf.Clamp01(value);
        }

        internal AnimationCurve curve
        {
            get
            {
                if (_curve == null || _curve.length < 2)
                {
                    _curve = new AnimationCurve(
                        new Keyframe(0f, 1f, 0f, -1f),
                        new Keyframe(1f, 0f, -1f, 0f));
                }
                return _curve;
            }
            set => _curve = value;
        }

        internal float normalizedStrength => _strength;

        public void SetDefaultValues()
        {
            brushRadiusMin = 0.001f;
            brushRadiusMax = 5f;
            _radius = 1f;
            _falloff = 0.5f;
            _strength = 1f;
            allowNonNormalizedFalloff = false;
            _curve = new AnimationCurve(
                new Keyframe(0f, 1f, 0f, -1f),
                new Keyframe(1f, 0f, -1f, 0f));
        }

        internal float EvaluateFalloff(float distance)
        {
            if (_radius <= 1e-6f || distance > _radius)
                return 0f;

            float normalized = Mathf.Clamp01(distance / _radius);
            float innerRadius = 1f - Mathf.Clamp01(_falloff);
            if (normalized <= innerRadius)
                return 1f;

            float denom = Mathf.Max(1e-5f, 1f - innerRadius);
            float t = Mathf.Clamp01((normalized - innerRadius) / denom);
            float val = curve.Evaluate(t);
            return allowNonNormalizedFalloff ? val : Mathf.Clamp01(val);
        }

        internal BrushSettings DeepCopy()
        {
            var copy = CreateInstance<BrushSettings>();
            copy.name = name;
            copy.brushRadiusMin = brushRadiusMin;
            copy.brushRadiusMax = brushRadiusMax;
            copy._radius = _radius;
            copy._falloff = _falloff;
            copy._strength = _strength;
            copy.allowNonNormalizedFalloff = allowNonNormalizedFalloff;
            copy._curve = new AnimationCurve(curve.keys);
            return copy;
        }
    }
}
