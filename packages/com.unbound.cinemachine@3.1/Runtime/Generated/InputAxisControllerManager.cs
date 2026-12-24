// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine
{
    [System.Serializable]
    internal partial class InputAxisControllerManager<T> where T : Unity.Cinemachine.IInputAxisReader, new()
    {
        public System.Collections.Generic.List<Unity.Cinemachine.InputAxisControllerBase<T>.Controller> Controllers;
    }
}
