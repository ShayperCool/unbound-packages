namespace UnityEditor.Animations.Rigging
{
#if SUPPORTS_SCENE_VIEW_OVERLAYS
    internal class RigEffectorOverlay : IRigEffectorOverlay
    {
        public void OnGUI()
        {
        }
    }
#else
    internal class RigEffectorOverlay : IRigEffectorOverlay
    {
        public void OnGUI()
        {
        }
    }
#endif
}
