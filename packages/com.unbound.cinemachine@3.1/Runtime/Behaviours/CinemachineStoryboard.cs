// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine
{
    [UnityEngine.DisallowMultipleComponent]
    [UnityEngine.ExecuteAlways]
    public partial class CinemachineStoryboard : Unity.Cinemachine.CinemachineExtension
    {
        [UnityEngine.Serialization.FormerlySerializedAs("m_Alpha")]
        public float Alpha;
        [UnityEngine.Serialization.FormerlySerializedAs("m_Aspect")]
        public Unity.Cinemachine.CinemachineStoryboard.FillStrategy Aspect;
        [UnityEngine.Serialization.FormerlySerializedAs("m_Center")]
        public UnityEngine.Vector2 Center;
        [UnityEngine.Serialization.FormerlySerializedAs("m_Image")]
        public UnityEngine.Texture Image;
        [UnityEngine.Serialization.FormerlySerializedAs("m_MuteCamera")]
        public bool MuteCamera;
        [UnityEngine.Serialization.FormerlySerializedAs("m_PlaneDistance")]
        public float PlaneDistance;
        [UnityEngine.Serialization.FormerlySerializedAs("m_RenderMode")]
        public Unity.Cinemachine.CinemachineStoryboard.StoryboardRenderMode RenderMode;
        [UnityEngine.Serialization.FormerlySerializedAs("m_Rotation")]
        public UnityEngine.Vector3 Rotation;
        [UnityEngine.Serialization.FormerlySerializedAs("m_Scale")]
        public UnityEngine.Vector2 Scale;
        [UnityEngine.Serialization.FormerlySerializedAs("m_ShowImage")]
        public bool ShowImage;
        [UnityEngine.Serialization.FormerlySerializedAs("m_SortingOrder")]
        public int SortingOrder;
        [UnityEngine.Serialization.FormerlySerializedAs("m_SplitView")]
        public float SplitView;
        [UnityEngine.Serialization.FormerlySerializedAs("m_SyncScale")]
        public bool SyncScale;
        public static bool s_StoryboardGlobalMute;
        public CinemachineStoryboard() { }
    protected override void ConnectToVcam(bool connect) { }
    protected override void PostPipelineStageCallback(Unity.Cinemachine.CinemachineVirtualCameraBase vcam, Unity.Cinemachine.CinemachineCore.Stage stage, ref Unity.Cinemachine.CameraState state, float deltaTime) { }

        public enum FillStrategy
        {
            BestFit = 0,
            CropImageToFit = 1,
            StretchToFit = 2,
        }

        public enum StoryboardRenderMode
        {
            ScreenSpaceOverlay = 0,
            ScreenSpaceCamera = 1,
        }
    }
}
