// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine.Editor
{
    public partial class CinemachineVirtualCameraBaseEditor : UnityEditor.Editor
    {
        public CinemachineVirtualCameraBaseEditor() { }
    protected virtual void AddInspectorProperties(UnityEngine.UIElements.VisualElement ux) { }
    public override UnityEngine.UIElements.VisualElement CreateInspectorGUI() { return default; }
    }
}
