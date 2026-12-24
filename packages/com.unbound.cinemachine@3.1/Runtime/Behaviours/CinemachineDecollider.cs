#if CINEMACHINE_PHYSICS
using System;
using UnityEngine;

namespace Unity.Cinemachine
{
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public partial class CinemachineDecollider : CinemachineExtension
    {
        [Delayed]
        public float CameraRadius = 0.4f;
        public DecollisionSettings Decollision;
        public TerrainSettings TerrainResolution;

        [Serializable]
        public partial struct DecollisionSettings
        {
            public bool Enabled;
            public LayerMask ObstacleLayers;
            public FollowTargetSettings UseFollowTarget;
            public float Damping;
            public float SmoothingTime;

            [Serializable]
            public partial struct FollowTargetSettings
            {
                public bool Enabled;
                public float YOffset;
            }
        }

        [Serializable]
        public partial struct TerrainSettings
        {
            public bool Enabled;
            public LayerMask TerrainLayers;
            public float MaximumRaycast;
            public float Damping;
        }

        private class VcamExtraState : VcamExtraStateBase
        {
            public Vector3 PreviousDisplacement;
        }

        private static readonly Collider[] s_OverlapBuf = new Collider[16];

        public CinemachineDecollider() { }

        public override float GetMaxDampTime() => Mathf.Max(Decollision.Damping, TerrainResolution.Damping);

        protected override void OnDestroy() => base.OnDestroy();

        public override void ForceCameraPosition(CinemachineVirtualCameraBase vcam, Vector3 pos, Quaternion rot)
        {
            GetExtraState<VcamExtraState>(vcam).PreviousDisplacement = Vector3.zero;
        }

        protected override void PostPipelineStageCallback(
            CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Body)
                return;

            var extra = GetExtraState<VcamExtraState>(vcam);
            Vector3 pos = state.GetCorrectedPosition();
            Vector3 disp = Vector3.zero;
            float radius = Mathf.Max(0.01f, CameraRadius);

            if (TerrainResolution.Enabled && TerrainResolution.TerrainLayers != 0)
            {
                float maxRay = TerrainResolution.MaximumRaycast > 0f ? TerrainResolution.MaximumRaycast : 10f;
                Vector3 origin = pos + state.ReferenceUp * maxRay;
                if (Physics.Raycast(origin, -state.ReferenceUp, out RaycastHit hit, maxRay + radius, TerrainResolution.TerrainLayers, QueryTriggerInteraction.Ignore))
                {
                    float minH = hit.point.y + radius;
                    if (pos.y < minH)
                        disp.y += (minH - pos.y);
                }
            }

            if (Decollision.Enabled && Decollision.ObstacleLayers != 0)
            {
                int count = Physics.OverlapSphereNonAlloc(pos + disp, radius, s_OverlapBuf, Decollision.ObstacleLayers, QueryTriggerInteraction.Ignore);
                if (count > 0)
                {
                    var scratch = RuntimeUtility.GetScratchCollider();
                    scratch.radius = radius;
                    scratch.enabled = true;
                    try
                    {
                        for (int i = 0; i < count; i++)
                        {
                            var col = s_OverlapBuf[i];
                            if (col == null) continue;
                            if (Physics.ComputePenetration(scratch, pos + disp, Quaternion.identity, col, col.transform.position, col.transform.rotation, out Vector3 dir, out float dist))
                                disp += dir * dist;
                        }
                    }
                    finally
                    {
                        scratch.enabled = false;
                    }
                }
            }

            float damp = Mathf.Max(Decollision.Damping, TerrainResolution.Damping);
            if (damp > Epsilon && deltaTime >= 0f && vcam.PreviousStateIsValid)
                extra.PreviousDisplacement += Damper.Damp(disp - extra.PreviousDisplacement, damp, deltaTime);
            else
                extra.PreviousDisplacement = disp;

            state.PositionCorrection += extra.PreviousDisplacement;
        }
    }
}
#endif
