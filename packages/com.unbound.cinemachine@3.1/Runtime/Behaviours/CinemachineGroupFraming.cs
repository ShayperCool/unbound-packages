using UnityEngine;

namespace Unity.Cinemachine
{
    [ExecuteAlways]
    public partial class CinemachineGroupFraming : CinemachineExtension
    {
        public FramingModes FramingMode = FramingModes.HorizontalAndVertical;
        public float FramingSize = 0.8f;
        public Vector2 CenterOffset = Vector2.zero;
        public float Damping = 2f;
        public SizeAdjustmentModes SizeAdjustment = SizeAdjustmentModes.DollyThenZoom;
        public LateralAdjustmentModes LateralAdjustment = LateralAdjustmentModes.ChangePosition;
        public Vector2 FovRange = new Vector2(1f, 100f);
        public Vector2 DollyRange = new Vector2(-10f, 10f);
        public Vector2 OrthoSizeRange = new Vector2(1f, 100f);

        public enum FramingModes
        {
            Horizontal = 0,
            Vertical = 1,
            HorizontalAndVertical = 2,
        }

        public enum SizeAdjustmentModes
        {
            ZoomOnly = 0,
            DollyOnly = 1,
            DollyThenZoom = 2,
        }

        public enum LateralAdjustmentModes
        {
            ChangePosition = 0,
            ChangeRotation = 1,
        }

        private class VcamExtraState : VcamExtraStateBase
        {
            public float PrevDolly;
            public float PrevFov;
            public float PrevOrtho;
            public Vector2 PrevLateral;
            public bool Initialized;
        }

        public CinemachineGroupFraming() { }

        public override float GetMaxDampTime() => Damping;

        protected override void PostPipelineStageCallback(
            CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Body)
                return;

            var group = vcam.FollowTargetAsGroup ?? vcam.LookAtTargetAsGroup;
            if (group == null || !group.IsValid || group.IsEmpty)
                return;

            var extra = GetExtraState<VcamExtraState>(vcam);
            Quaternion camRot = state.GetCorrectedOrientation();
            Vector3 camPos = state.GetCorrectedPosition();
            Matrix4x4 observer = Matrix4x4.TRS(camPos, camRot, Vector3.one);
            Bounds vb = group.GetViewSpaceBoundingBox(observer, false);

            float framing = Mathf.Clamp(FramingSize, 0.05f, 2f);
            float aspect = Mathf.Max(0.01f, state.Lens.Aspect);
            float targetH = vb.size.y / framing;
            float targetW = vb.size.x / framing;

            float requiredH;
            switch (FramingMode)
            {
                case FramingModes.Horizontal: requiredH = targetW / aspect; break;
                case FramingModes.Vertical: requiredH = targetH; break;
                default: requiredH = Mathf.Max(targetH, targetW / aspect); break;
            }

            bool snap = !extra.Initialized || deltaTime < 0f || !vcam.PreviousStateIsValid;
            float effectiveH;
            float effectiveDist = Mathf.Max(0.1f, vb.center.z);

            if (state.Lens.Orthographic)
            {
                float targetOrtho = Mathf.Clamp(requiredH * 0.5f, OrthoSizeRange.x, OrthoSizeRange.y);
                extra.PrevOrtho = snap ? targetOrtho : extra.PrevOrtho + Damper.Damp(targetOrtho - extra.PrevOrtho, Damping, deltaTime);
                state.Lens.OrthographicSize = extra.PrevOrtho;
                effectiveH = extra.PrevOrtho * 2f;
            }
            else
            {
                float dist = effectiveDist;
                float tanHalf = Mathf.Tan(state.Lens.FieldOfView * 0.5f * Mathf.Deg2Rad);
                float desiredDist = tanHalf > 1e-4f ? (requiredH * 0.5f) / tanHalf : dist;
                float dollyDelta = 0f;
                float targetFov = state.Lens.FieldOfView;

                if (SizeAdjustment == SizeAdjustmentModes.DollyOnly || SizeAdjustment == SizeAdjustmentModes.DollyThenZoom)
                    dollyDelta = Mathf.Clamp(dist - desiredDist, DollyRange.x, DollyRange.y);

                float remainingDist = Mathf.Max(0.1f, dist - dollyDelta);
                if (SizeAdjustment == SizeAdjustmentModes.ZoomOnly || SizeAdjustment == SizeAdjustmentModes.DollyThenZoom)
                {
                    float neededFov = 2f * Mathf.Atan((requiredH * 0.5f) / remainingDist) * Mathf.Rad2Deg;
                    targetFov = Mathf.Clamp(neededFov, FovRange.x, FovRange.y);
                }

                extra.PrevDolly = snap ? dollyDelta : extra.PrevDolly + Damper.Damp(dollyDelta - extra.PrevDolly, Damping, deltaTime);
                extra.PrevFov = snap ? targetFov : extra.PrevFov + Damper.Damp(targetFov - extra.PrevFov, Damping, deltaTime);

                state.PositionCorrection += (camRot * Vector3.forward) * extra.PrevDolly;
                if (SizeAdjustment != SizeAdjustmentModes.DollyOnly)
                    state.Lens.FieldOfView = extra.PrevFov;
                effectiveDist = Mathf.Max(0.1f, dist - extra.PrevDolly);
                effectiveH = 2f * effectiveDist * Mathf.Tan(state.Lens.FieldOfView * 0.5f * Mathf.Deg2Rad);
            }

            // Apply lateral centering + CenterOffset
            float effectiveW = effectiveH * aspect;
            Vector2 desiredLateral = new Vector2(
                vb.center.x - CenterOffset.x * effectiveW,
                vb.center.y - CenterOffset.y * effectiveH);
            if (snap)
                extra.PrevLateral = desiredLateral;
            else
                extra.PrevLateral += new Vector2(
                    Damper.Damp(desiredLateral.x - extra.PrevLateral.x, Damping, deltaTime),
                    Damper.Damp(desiredLateral.y - extra.PrevLateral.y, Damping, deltaTime));

            if (extra.PrevLateral.sqrMagnitude > 1e-8f)
            {
                if (LateralAdjustment == LateralAdjustmentModes.ChangePosition)
                {
                    state.PositionCorrection += camRot * new Vector3(extra.PrevLateral.x, extra.PrevLateral.y, 0f);
                }
                else
                {
                    float yaw = Mathf.Atan2(extra.PrevLateral.x, effectiveDist) * Mathf.Rad2Deg;
                    float pitch = -Mathf.Atan2(extra.PrevLateral.y, effectiveDist) * Mathf.Rad2Deg;
                    state.OrientationCorrection = state.OrientationCorrection * Quaternion.Euler(pitch, yaw, 0f);
                }
            }

            extra.Initialized = true;
        }
    }
}
