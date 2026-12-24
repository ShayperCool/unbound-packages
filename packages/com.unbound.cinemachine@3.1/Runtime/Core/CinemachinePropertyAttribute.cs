// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine
{
    public sealed partial class CameraPipelineAttribute : System.Attribute
    {
        public Unity.Cinemachine.CinemachineCore.Stage Stage { get => default; }
        public CameraPipelineAttribute(Unity.Cinemachine.CinemachineCore.Stage stage) { }
    }
}
