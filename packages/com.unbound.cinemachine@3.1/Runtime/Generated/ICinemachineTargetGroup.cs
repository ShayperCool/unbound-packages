// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine
{
    public partial interface ICinemachineTargetGroup
    {
        UnityEngine.Bounds BoundingBox { get; }
        bool IsEmpty { get; }
        bool IsValid { get; }
        UnityEngine.BoundingSphere Sphere { get; }
        UnityEngine.Transform Transform { get; }
     void GetViewSpaceAngularBounds(UnityEngine.Matrix4x4 observer, out UnityEngine.Vector2 minAngles, out UnityEngine.Vector2 maxAngles, out UnityEngine.Vector2 zRange);
     UnityEngine.Bounds GetViewSpaceBoundingBox(UnityEngine.Matrix4x4 observer, bool includeBehind);
    }
}
