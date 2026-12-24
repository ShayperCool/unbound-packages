// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine.Editor
{
    internal partial class CinemachineCameraEditor : UnityEditor.Editor
    {

        internal partial class FarNearClipTool : Unity.Cinemachine.Editor.CinemachineTool
        {
            protected override UnityEngine.GUIContent GetIcon() => new UnityEngine.GUIContent();
        }

        internal partial class FoVTool : Unity.Cinemachine.Editor.CinemachineTool
        {
            protected override UnityEngine.GUIContent GetIcon() => new UnityEngine.GUIContent();
        }
    }
}
