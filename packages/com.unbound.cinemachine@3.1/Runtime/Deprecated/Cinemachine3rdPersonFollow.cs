// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine
{
    public partial class Cinemachine3rdPersonFollow : Unity.Cinemachine.CinemachineComponentBase, Unity.Cinemachine.CinemachineFreeLookModifier.IModifiableDistance, Unity.Cinemachine.CinemachineFreeLookModifier.IModifiablePositionDamping, Unity.Cinemachine.CinemachineFreeLookModifier.IModifierValueSource
    {
        public UnityEngine.LayerMask CameraCollisionFilter;
        public float CameraDistance;
        public float CameraRadius;
        public float CameraSide;
        public UnityEngine.Vector3 Damping;
        public float DampingFromCollision;
        public float DampingIntoCollision;
        public string IgnoreTag;
        public UnityEngine.Vector3 ShoulderOffset;
        public float VerticalArmLength;
        public override bool IsValid { get => default; }
        public override Unity.Cinemachine.CinemachineCore.Stage Stage { get => default; }
        float Unity.Cinemachine.CinemachineFreeLookModifier.IModifiableDistance.Distance { get => default; set { } }
        UnityEngine.Vector3 Unity.Cinemachine.CinemachineFreeLookModifier.IModifiablePositionDamping.PositionDamping { get => default; set { } }
        float Unity.Cinemachine.CinemachineFreeLookModifier.IModifierValueSource.NormalizedModifierValue { get => default; }
        public Cinemachine3rdPersonFollow() { }
    public override float GetMaxDampTime() { return default; }
    public void GetRigPositions(out UnityEngine.Vector3 root, out UnityEngine.Vector3 shoulder, out UnityEngine.Vector3 hand) { root = default; shoulder = default; hand = default; }
    public override void MutateCameraState(ref Unity.Cinemachine.CameraState curState, float deltaTime) { }
    public override void OnTargetObjectWarped(UnityEngine.Transform target, UnityEngine.Vector3 positionDelta) { }
    }
}
