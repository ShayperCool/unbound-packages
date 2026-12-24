using System;
using System.Collections.Generic;
using UnityEngine;

namespace Unity.Cinemachine
{
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public partial class CinemachineFreeLookModifier : CinemachineExtension
    {
        public float Easing = 0f;

        [SerializeReference]
        public List<Modifier> Modifiers = new List<Modifier>();

        private IModifierValueSource m_ValueSource;

        public partial interface IModifiableComposition
        {
            ScreenComposerSettings Composition { get; set; }
        }

        public partial interface IModifiableDistance
        {
            float Distance { get; set; }
        }

        public partial interface IModifiableNoise
        {
            (float, float) NoiseAmplitudeFrequency { get; set; }
        }

        public partial interface IModifiablePositionDamping
        {
            Vector3 PositionDamping { get; set; }
        }

        public partial interface IModifierValueSource
        {
            float NormalizedModifierValue { get; }
        }

        [Serializable]
        public partial struct TopBottomRigs<T>
        {
            public T Top;
            public T Bottom;
        }

        [Serializable]
        public abstract partial class Modifier
        {
            public virtual Type CachedComponentType => null;
            public virtual bool HasRequiredComponent => true;
            public virtual void RefreshCache(CinemachineVirtualCameraBase vcam) { }
            public virtual void Validate(CinemachineVirtualCameraBase vcam) { }
            public virtual void Reset(CinemachineVirtualCameraBase vcam) { }
            public virtual void BeforePipeline(CinemachineVirtualCameraBase vcam, ref CameraState state, float deltaTime, float modifierValue) { }
            public virtual void AfterPipeline(CinemachineVirtualCameraBase vcam, ref CameraState state, float deltaTime, float modifierValue) { }
        }

        [Serializable]
        public abstract partial class ComponentModifier<T> : Modifier
        {
            protected T CachedComponent;

            public override Type CachedComponentType => typeof(T);
            public override bool HasRequiredComponent => CachedComponent != null && !(CachedComponent is UnityEngine.Object uo && uo == null);

            public override void RefreshCache(CinemachineVirtualCameraBase vcam)
            {
                CachedComponent = vcam != null ? vcam.GetComponent<T>() : default;
            }
        }

        [Serializable]
        public partial class CompositionModifier : ComponentModifier<IModifiableComposition>
        {
            public TopBottomRigs<ScreenComposerSettings> Composition;
            private ScreenComposerSettings m_Saved;

            public CompositionModifier() { }

            public override void Reset(CinemachineVirtualCameraBase vcam)
            {
                RefreshCache(vcam);
                var def = HasRequiredComponent ? CachedComponent.Composition : ScreenComposerSettings.Default;
                Composition.Top = def;
                Composition.Bottom = def;
            }

            public override void Validate(CinemachineVirtualCameraBase vcam)
            {
                Composition.Top.Validate();
                Composition.Bottom.Validate();
            }

            public override void BeforePipeline(CinemachineVirtualCameraBase vcam, ref CameraState state, float deltaTime, float modifierValue)
            {
                if (!HasRequiredComponent) RefreshCache(vcam);
                if (!HasRequiredComponent) return;
                m_Saved = CachedComponent.Composition;
                CachedComponent.Composition = modifierValue >= 0f
                    ? ScreenComposerSettings.Lerp(in m_Saved, in Composition.Top, modifierValue)
                    : ScreenComposerSettings.Lerp(in m_Saved, in Composition.Bottom, -modifierValue);
            }

            public override void AfterPipeline(CinemachineVirtualCameraBase vcam, ref CameraState state, float deltaTime, float modifierValue)
            {
                if (HasRequiredComponent)
                    CachedComponent.Composition = m_Saved;
            }
        }

        [Serializable]
        public partial class DistanceModifier : ComponentModifier<IModifiableDistance>
        {
            public TopBottomRigs<float> Distance;
            private float m_Saved;

            public DistanceModifier() { }

            public override void Reset(CinemachineVirtualCameraBase vcam)
            {
                RefreshCache(vcam);
                float def = HasRequiredComponent ? CachedComponent.Distance : 10f;
                Distance.Top = def;
                Distance.Bottom = def;
            }

            public override void Validate(CinemachineVirtualCameraBase vcam)
            {
                Distance.Top = Mathf.Max(0.01f, Distance.Top);
                Distance.Bottom = Mathf.Max(0.01f, Distance.Bottom);
            }

            public override void BeforePipeline(CinemachineVirtualCameraBase vcam, ref CameraState state, float deltaTime, float modifierValue)
            {
                if (!HasRequiredComponent) RefreshCache(vcam);
                if (!HasRequiredComponent) return;
                m_Saved = CachedComponent.Distance;
                CachedComponent.Distance = modifierValue >= 0f
                    ? Mathf.Lerp(m_Saved, Distance.Top, modifierValue)
                    : Mathf.Lerp(m_Saved, Distance.Bottom, -modifierValue);
            }

            public override void AfterPipeline(CinemachineVirtualCameraBase vcam, ref CameraState state, float deltaTime, float modifierValue)
            {
                if (HasRequiredComponent)
                    CachedComponent.Distance = m_Saved;
            }
        }

        [Serializable]
        public partial class LensModifier : Modifier
        {
            public LensSettings Top = LensSettings.Default;
            public LensSettings Bottom = LensSettings.Default;

            public LensModifier() { }

            public override void Reset(CinemachineVirtualCameraBase vcam)
            {
                var def = vcam is CinemachineCamera cm ? cm.Lens : LensSettings.Default;
                Top = def;
                Bottom = def;
            }

            public override void Validate(CinemachineVirtualCameraBase vcam)
            {
                Top.Validate();
                Bottom.Validate();
            }

            public override void BeforePipeline(CinemachineVirtualCameraBase vcam, ref CameraState state, float deltaTime, float modifierValue)
            {
                if (modifierValue >= 0f)
                    state.Lens.Lerp(in Top, modifierValue);
                else
                    state.Lens.Lerp(in Bottom, -modifierValue);
            }
        }

        [Serializable]
        public partial class NoiseModifier : ComponentModifier<IModifiableNoise>
        {
            [Serializable]
            public partial struct NoiseSettings
            {
                public float Amplitude;
                public float Frequency;
            }

            public TopBottomRigs<NoiseSettings> Noise;
            private (float, float) m_Saved;

            public NoiseModifier() { }

            public override void Reset(CinemachineVirtualCameraBase vcam)
            {
                RefreshCache(vcam);
                var s = HasRequiredComponent ? CachedComponent.NoiseAmplitudeFrequency : (0f, 0f);
                Noise.Top = new NoiseSettings { Amplitude = s.Item1, Frequency = s.Item2 };
                Noise.Bottom = Noise.Top;
            }

            public override void BeforePipeline(CinemachineVirtualCameraBase vcam, ref CameraState state, float deltaTime, float modifierValue)
            {
                if (!HasRequiredComponent) RefreshCache(vcam);
                if (!HasRequiredComponent) return;
                m_Saved = CachedComponent.NoiseAmplitudeFrequency;
                var target = modifierValue >= 0f ? Noise.Top : Noise.Bottom;
                float t = Mathf.Abs(modifierValue);
                CachedComponent.NoiseAmplitudeFrequency = (
                    Mathf.Lerp(m_Saved.Item1, target.Amplitude, t),
                    Mathf.Lerp(m_Saved.Item2, target.Frequency, t));
            }

            public override void AfterPipeline(CinemachineVirtualCameraBase vcam, ref CameraState state, float deltaTime, float modifierValue)
            {
                if (HasRequiredComponent)
                    CachedComponent.NoiseAmplitudeFrequency = m_Saved;
            }
        }

        [Serializable]
        public partial class PositionDampingModifier : ComponentModifier<IModifiablePositionDamping>
        {
            public TopBottomRigs<Vector3> Damping;
            private Vector3 m_Saved;

            public PositionDampingModifier() { }

            public override void Reset(CinemachineVirtualCameraBase vcam)
            {
                RefreshCache(vcam);
                var def = HasRequiredComponent ? CachedComponent.PositionDamping : Vector3.one;
                Damping.Top = def;
                Damping.Bottom = def;
            }

            public override void Validate(CinemachineVirtualCameraBase vcam)
            {
                Damping.Top = Vector3.Max(Vector3.zero, Damping.Top);
                Damping.Bottom = Vector3.Max(Vector3.zero, Damping.Bottom);
            }

            public override void BeforePipeline(CinemachineVirtualCameraBase vcam, ref CameraState state, float deltaTime, float modifierValue)
            {
                if (!HasRequiredComponent) RefreshCache(vcam);
                if (!HasRequiredComponent) return;
                m_Saved = CachedComponent.PositionDamping;
                CachedComponent.PositionDamping = modifierValue >= 0f
                    ? Vector3.Lerp(m_Saved, Damping.Top, modifierValue)
                    : Vector3.Lerp(m_Saved, Damping.Bottom, -modifierValue);
            }

            public override void AfterPipeline(CinemachineVirtualCameraBase vcam, ref CameraState state, float deltaTime, float modifierValue)
            {
                if (HasRequiredComponent)
                    CachedComponent.PositionDamping = m_Saved;
            }
        }

        [Serializable]
        public partial class TiltModifier : Modifier
        {
            public TopBottomRigs<float> Tilt;

            public TiltModifier() { }

            public override void Reset(CinemachineVirtualCameraBase vcam)
            {
                Tilt.Top = 0f;
                Tilt.Bottom = 0f;
            }

            public override void Validate(CinemachineVirtualCameraBase vcam)
            {
                Tilt.Top = Mathf.Clamp(Tilt.Top, -90f, 90f);
                Tilt.Bottom = Mathf.Clamp(Tilt.Bottom, -90f, 90f);
            }

            public override void AfterPipeline(CinemachineVirtualCameraBase vcam, ref CameraState state, float deltaTime, float modifierValue)
            {
                float angle = modifierValue >= 0f
                    ? Mathf.Lerp(0f, Tilt.Top, modifierValue)
                    : Mathf.Lerp(0f, Tilt.Bottom, -modifierValue);
                if (Mathf.Abs(angle) > Epsilon)
                    state.OrientationCorrection = state.OrientationCorrection * Quaternion.AngleAxis(angle, Vector3.right);
            }
        }

        public CinemachineFreeLookModifier() { }

        protected override void OnEnable()
        {
            base.OnEnable();
            m_ValueSource = GetComponent<IModifierValueSource>();
            if (Modifiers != null && ComponentOwner != null)
            {
                for (int i = 0; i < Modifiers.Count; i++)
                    Modifiers[i]?.RefreshCache(ComponentOwner);
            }
        }

        private float GetModifierValue()
        {
            if (m_ValueSource == null || (m_ValueSource is UnityEngine.Object uo && uo == null))
                m_ValueSource = GetComponent<IModifierValueSource>();
            if (m_ValueSource == null)
                return 0f;
            float v = Mathf.Clamp(m_ValueSource.NormalizedModifierValue, -1f, 1f);
            if (Easing > Epsilon)
            {
                float s = Mathf.Sign(v);
                float a = Mathf.Abs(v);
                float smooth = a * a * (3f - 2f * a);
                v = s * Mathf.Lerp(a, smooth, Mathf.Clamp01(Easing));
            }
            return v;
        }

        public override void PrePipelineMutateCameraStateCallback(
            CinemachineVirtualCameraBase vcam, ref CameraState curState, float deltaTime)
        {
            if (Modifiers == null || Modifiers.Count == 0)
                return;
            float val = GetModifierValue();
            for (int i = 0; i < Modifiers.Count; i++)
                Modifiers[i]?.BeforePipeline(vcam, ref curState, deltaTime, val);
        }

        protected override void PostPipelineStageCallback(
            CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Finalize || Modifiers == null || Modifiers.Count == 0)
                return;
            float val = GetModifierValue();
            for (int i = Modifiers.Count - 1; i >= 0; i--)
                Modifiers[i]?.AfterPipeline(vcam, ref state, deltaTime, val);
        }
    }
}
