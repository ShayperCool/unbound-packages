// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine
{
    public partial interface IInputAxisResetSource
    {
        bool HasResetHandler { get; }
     void RegisterResetHandler(System.Action handler);
     void UnregisterResetHandler(System.Action handler);
    }
}
