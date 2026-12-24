// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine.Editor
{
    internal partial class CinemachinePositionComposerEditor : UnityEditor.Editor
    {

        internal partial class CameraDistanceTool : Unity.Cinemachine.Editor.CinemachineTool
        {
            protected override UnityEngine.GUIContent GetIcon() => new UnityEngine.GUIContent();
        }

        internal partial class LookAtOffsetTool : Unity.Cinemachine.Editor.CinemachineTool
        {
            protected override UnityEngine.GUIContent GetIcon() => new UnityEngine.GUIContent();
        }
    }
}
