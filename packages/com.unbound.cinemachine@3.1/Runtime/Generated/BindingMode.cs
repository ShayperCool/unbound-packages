// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine.TargetTracking
{
    public enum BindingMode
    {
        LockToTargetOnAssign = 0,
        LockToTargetWithWorldUp = 1,
        LockToTargetNoRoll = 2,
        LockToTarget = 3,
        WorldSpace = 4,
        LazyFollow = 5,
    }
}
