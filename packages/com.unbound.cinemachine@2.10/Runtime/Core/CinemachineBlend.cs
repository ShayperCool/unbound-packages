// MIT License - Copyright (c) 2026 Unbound Contributors
using System;
using UnityEngine;

namespace Cinemachine
{
    [Serializable]
    [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
    public struct CinemachineBlendDefinition
    {
        [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
        public enum Style
        {
            Cut = 0,
            EaseInOut = 1,
            EaseIn = 2,
            EaseOut = 3,
            HardIn = 4,
            HardOut = 5,
            Linear = 6,
            Custom = 7
        }

        [Tooltip("Shape of the blend curve")]
        public Style m_Style;

        [Tooltip("Duration of the blend, in seconds")]
        public float m_Time;

        public AnimationCurve m_CustomCurve;

        private static AnimationCurve[] s_StandardCurves;

        public CinemachineBlendDefinition(Style style, float time)
        {
            m_Style = style;
            m_Time = time;
            m_CustomCurve = null;
        }

        private static void CreateStandardCurves()
        {
            s_StandardCurves = new AnimationCurve[(int)Style.Custom];
            s_StandardCurves[(int)Style.Cut] = null;
            s_StandardCurves[(int)Style.EaseInOut] = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

            // EaseIn: fast departure (slope 1.4), soft arrival (slope 0) -> midpoint 0.675
            s_StandardCurves[(int)Style.EaseIn] = new AnimationCurve(
                new Keyframe(0f, 0f, 0f, 1.4f),
                new Keyframe(1f, 1f, 0f, 0f));

            // EaseOut: soft departure (slope 0), fast arrival (slope 1.4) -> midpoint 0.325
            s_StandardCurves[(int)Style.EaseOut] = new AnimationCurve(
                new Keyframe(0f, 0f, 0f, 0f),
                new Keyframe(1f, 1f, 1.4f, 0f));

            // HardIn: cubic t^3 -> midpoint 0.125
            s_StandardCurves[(int)Style.HardIn] = new AnimationCurve(
                new Keyframe(0f, 0f, 0f, 0f),
                new Keyframe(1f, 1f, 3f, 0f));

            // HardOut: inverse cubic 1 - (1 - t)^3 -> midpoint 0.875
            s_StandardCurves[(int)Style.HardOut] = new AnimationCurve(
                new Keyframe(0f, 0f, 0f, 3f),
                new Keyframe(1f, 1f, 0f, 0f));

            s_StandardCurves[(int)Style.Linear] = AnimationCurve.Linear(0f, 0f, 1f, 1f);
        }

        public float BlendTime => m_Style == Style.Cut ? 0f : m_Time;

        public AnimationCurve BlendCurve
        {
            get
            {
                if (m_Style == Style.Custom)
                {
                    if (m_CustomCurve == null)
                        m_CustomCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
                    return m_CustomCurve;
                }
                if (s_StandardCurves == null)
                    CreateStandardCurves();
                int idx = (int)m_Style;
                if (idx >= 0 && idx < s_StandardCurves.Length)
                    return s_StandardCurves[idx];
                return s_StandardCurves[(int)Style.EaseInOut];
            }
        }
    }

    public class CinemachineBlend
    {
        public ICinemachineCamera CamA;
        public ICinemachineCamera CamB;
        public AnimationCurve BlendCurve;
        public float TimeInBlend;
        public float Duration;

        public CinemachineBlend(ICinemachineCamera a, ICinemachineCamera b, AnimationCurve curve, float duration, float t)
        {
            CamA = a;
            CamB = b;
            BlendCurve = curve;
            TimeInBlend = t;
            Duration = duration;
        }

        public float BlendWeight
        {
            get
            {
                if (BlendCurve == null || BlendCurve.length < 2 || IsComplete)
                    return 1f;
                return BlendCurve.Evaluate(TimeInBlend / Duration);
            }
        }

        public bool IsValid => (CamA != null && CamA.IsValid) || (CamB != null && CamB.IsValid);

        public bool IsComplete => TimeInBlend >= Duration || !IsValid;

        public string Description
        {
            get
            {
                string fromName = (CamA != null) ? ("[" + CamA.Name + "]") : "(none)";
                string toName = (CamB != null) ? ("[" + CamB.Name + "]") : "(none)";
                int pct = (int)(BlendWeight * 100f);
                return toName + " " + pct + "% from " + fromName;
            }
        }

        public bool Uses(ICinemachineCamera cam)
        {
            if (cam == CamA || cam == CamB)
                return true;
            if (CamA is BlendSourceVirtualCamera bA && bA.Blend.Uses(cam))
                return true;
            if (CamB is BlendSourceVirtualCamera bB && bB.Blend.Uses(cam))
                return true;
            return false;
        }

        public void UpdateCameraState(Vector3 worldUp, float deltaTime)
        {
            if (CamA != null && CamA.IsValid)
                CamA.UpdateCameraState(worldUp, deltaTime);
            if (CamB != null && CamB.IsValid)
                CamB.UpdateCameraState(worldUp, deltaTime);
        }

        public CameraState State
        {
            get
            {
                if (CamA == null || !CamA.IsValid)
                    return (CamB != null && CamB.IsValid) ? CamB.State : CameraState.Default;
                if (CamB == null || !CamB.IsValid)
                    return CamA.State;
                return CameraState.Lerp(CamA.State, CamB.State, BlendWeight);
            }
        }
    }

    internal class BlendSourceVirtualCamera : ICinemachineCamera
    {
        public CinemachineBlend Blend { get; private set; }

        public BlendSourceVirtualCamera(CinemachineBlend blend)
        {
            Blend = blend;
        }

        internal void SetBlend(CinemachineBlend blend)
        {
            Blend = blend;
        }

        public string Name => "Mid-blend";
        public string Description => Blend != null ? Blend.Description : "(null)";
        public int Priority { get; set; }
        public Transform LookAt { get; set; }
        public Transform Follow { get; set; }
        public CameraState State { get; private set; }
        public GameObject VirtualCameraGameObject => null;
        public bool IsValid => Blend != null && Blend.IsValid;
        public ICinemachineCamera ParentCamera => null;

        public bool IsLiveChild(ICinemachineCamera vcam, bool dominantChildOnly = false)
        {
            if (Blend == null)
                return false;
            return vcam == Blend.CamA || vcam == Blend.CamB;
        }

        public CameraState CalculateNewState(float deltaTime) => State;

        public void UpdateCameraState(Vector3 worldUp, float deltaTime)
        {
            if (Blend != null)
            {
                Blend.UpdateCameraState(worldUp, deltaTime);
                State = Blend.State;
            }
        }

        public void InternalUpdateCameraState(Vector3 worldUp, float deltaTime)
        {
            UpdateCameraState(worldUp, deltaTime);
        }

        public void OnTransitionFromCamera(ICinemachineCamera fromCam, Vector3 worldUp, float deltaTime)
        {
        }

        public void OnTargetObjectWarped(Transform target, Vector3 positionDelta)
        {
            if (Blend != null)
            {
                if (Blend.CamA != null && Blend.CamA.IsValid)
                    Blend.CamA.OnTargetObjectWarped(target, positionDelta);
                if (Blend.CamB != null && Blend.CamB.IsValid)
                    Blend.CamB.OnTargetObjectWarped(target, positionDelta);
            }
        }
    }
}
