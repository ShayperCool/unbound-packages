// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine
{
    public partial interface IInputAxisReader
    {
     float GetValue(UnityEngine.Object context, Unity.Cinemachine.IInputAxisOwner.AxisDescriptor.Hints hint);
    }
}
