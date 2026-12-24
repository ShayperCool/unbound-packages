// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine.Editor
{
    public abstract partial class CinemachineTool : UnityEditor.EditorTools.EditorTool, UnityEditor.EditorTools.IDrawSelectedHandles
    {
        public override UnityEngine.GUIContent toolbarIcon { get => default; }
    protected abstract UnityEngine.GUIContent GetIcon();
    public override void OnActivated() { }
    public void OnDrawHandles() { }
    public override void OnWillBeDeactivated() { }
    }
}
