using System;
using System.Collections.Generic;
using UnityEngine;

namespace Unity.Cinemachine
{
    [DisallowMultipleComponent]
    public partial class CinemachinePanTilt : CinemachineComponentBase,
        CinemachineFreeLookModifier.IModifierValueSource,
        IInputAxisOwner,
        IInputAxisResetSource
    {
        public ReferenceFrames ReferenceFrame = ReferenceFrames.ParentObject;
        public RecenterTargetModes RecenterTarget = RecenterTargetModes.AxisCenter;

        public InputAxis PanAxis = new InputAxis
        {
            Value = 0f,
            Center = 0f,
            Range = new Vector2(-180f, 180f),
            Wrap = true,
            Recentering = new InputAxis.RecenteringSettings { Enabled = false, Wait = 1f, Time = 2f },
        };

        public InputAxis TiltAxis = new InputAxis
        {
            Value = 0f,
            Center = 0f,
            Range = new Vector2(-70f, 70f),
            Wrap = false,
            Recentering = new InputAxis.RecenteringSettings { Enabled = false, Wait = 1f, Time = 2f },
        };

        public enum ReferenceFrames
        {
            ParentObject = 0,
            World = 1,
            TrackingTarget = 2,
            LookAtTarget = 3,
        }

        public enum RecenterTargetModes
        {
            AxisCenter = 0,
            TrackingTargetForward = 1,
            LookAtTargetForward = 2,
        }

        private Action m_ResetHandler;

        public CinemachinePanTilt() { }

        public override bool IsValid => enabled;
        public override CinemachineCore.Stage Stage => CinemachineCore.Stage.Aim;

        float CinemachineFreeLookModifier.IModifierValueSource.NormalizedModifierValue
        {
            get
            {
                float span = TiltAxis.Range.y - TiltAxis.Range.x;
                if (span <= 0.0001f) return 0f;
                return Mathf.Clamp01((TiltAxis.Value - TiltAxis.Range.x) / span) * 2f - 1f;
            }
        }

        bool IInputAxisResetSource.HasResetHandler => m_ResetHandler != null;
        void IInputAxisResetSource.RegisterResetHandler(Action handler) => m_ResetHandler += handler;
        void IInputAxisResetSource.UnregisterResetHandler(Action handler) => m_ResetHandler -= handler;

        void IInputAxisOwner.GetInputAxes(List<IInputAxisOwner.AxisDescriptor> axes)
        {
            axes.Add(new IInputAxisOwner.AxisDescriptor
            {
                DrivenAxis = () => ref PanAxis,
                Name = "Look X (Pan)",
                Hint = IInputAxisOwner.AxisDescriptor.Hints.X,
            });
            axes.Add(new IInputAxisOwner.AxisDescriptor
            {
                DrivenAxis = () => ref TiltAxis,
                Name = "Look Y (Tilt)",
                Hint = IInputAxisOwner.AxisDescriptor.Hints.Y,
            });
        }

        private Quaternion GetReferenceFrameRotation(Vector3 worldUp)
        {
            Transform t = null;
            switch (ReferenceFrame)
            {
                case ReferenceFrames.ParentObject:
                    t = VirtualCamera != null ? VirtualCamera.transform.parent : null;
                    break;
                case ReferenceFrames.TrackingTarget:
                    t = FollowTarget;
                    break;
                case ReferenceFrames.LookAtTarget:
                    t = LookAtTarget;
                    break;
                case ReferenceFrames.World:
                default:
                    return Quaternion.identity;
            }
            if (t == null)
                return Quaternion.identity;
            Vector3 fwd = (t.rotation * Vector3.forward).ProjectOntoPlane(worldUp);
            return fwd.AlmostZero() ? Quaternion.identity : Quaternion.LookRotation(fwd, worldUp);
        }

        public Vector2 GetRecenterTarget()
        {
            if (RecenterTarget == RecenterTargetModes.AxisCenter)
                return new Vector2(PanAxis.Center, TiltAxis.Center);

            Transform t = RecenterTarget == RecenterTargetModes.TrackingTargetForward ? FollowTarget : LookAtTarget;
            if (t == null)
                return new Vector2(PanAxis.Center, TiltAxis.Center);

            Vector3 worldUp = VirtualCamera != null ? VirtualCamera.State.ReferenceUp : Vector3.up;
            if (worldUp.AlmostZero()) worldUp = Vector3.up;
            Quaternion localRot = Quaternion.Inverse(GetReferenceFrameRotation(worldUp)) * t.rotation;
            Vector3 euler = localRot.eulerAngles;
            return new Vector2(UnityVectorExtensions.NormalizeAngle(euler.y), UnityVectorExtensions.NormalizeAngle(euler.x));
        }

        public override void ForceCameraPosition(Vector3 pos, Quaternion rot)
        {
            base.ForceCameraPosition(pos, rot);
            Vector3 worldUp = VirtualCamera != null ? VirtualCamera.State.ReferenceUp : Vector3.up;
            if (worldUp.AlmostZero()) worldUp = Vector3.up;
            Quaternion localRot = Quaternion.Inverse(GetReferenceFrameRotation(worldUp)) * rot;
            Vector3 euler = localRot.eulerAngles;
            PanAxis.Value = PanAxis.ClampValue(UnityVectorExtensions.NormalizeAngle(euler.y));
            TiltAxis.Value = TiltAxis.ClampValue(UnityVectorExtensions.NormalizeAngle(euler.x));
        }

        public override bool OnTransitionFromCamera(ICinemachineCamera fromCam, Vector3 worldUp, float deltaTime)
        {
            bool inherit = (VirtualCamera is CinemachineCamera cmCam)
                ? (cmCam.BlendHint & CinemachineCore.BlendHints.InheritPosition) != 0
                : (VirtualCamera.State.BlendHint & CameraState.BlendHints.InheritPosition) != 0;
            if (fromCam != null && inherit)
            {
                Quaternion localRot = Quaternion.Inverse(GetReferenceFrameRotation(worldUp.AlmostZero() ? Vector3.up : worldUp)) * fromCam.State.RawOrientation;
                Vector3 euler = localRot.eulerAngles;
                PanAxis.Value = PanAxis.ClampValue(UnityVectorExtensions.NormalizeAngle(euler.y));
                TiltAxis.Value = TiltAxis.ClampValue(UnityVectorExtensions.NormalizeAngle(euler.x));
                return true;
            }
            return false;
        }

        public override void PrePipelineMutateCameraState(ref CameraState state, float deltaTime) { }

        public override void MutateCameraState(ref CameraState curState, float deltaTime)
        {
            if (!IsValid)
                return;

            PanAxis.Value = PanAxis.ClampValue(PanAxis.Value);
            TiltAxis.Value = TiltAxis.ClampValue(TiltAxis.Value);

            if (deltaTime >= 0f)
            {
                Vector2 target = GetRecenterTarget();
                PanAxis.UpdateRecentering(deltaTime, PanAxis.TrackValueChange(), target.x);
                TiltAxis.UpdateRecentering(deltaTime, TiltAxis.TrackValueChange(), target.y);
            }

            Quaternion frame = GetReferenceFrameRotation(curState.ReferenceUp);
            Quaternion rot = frame * Quaternion.Euler(TiltAxis.Value, PanAxis.Value, 0f);
            curState.RawOrientation = rot;
        }
    }
}
