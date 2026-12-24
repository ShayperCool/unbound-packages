// Clean-room Unbound UGUI Analytics contract (MIT License)
namespace UnityEditor.UI.Analytics
{
    internal static class UGUIBuildEvent
    {
        [System.Serializable]
        internal class Counter
        {
            public int WorldSpaceCanvas;
            public int ScreenSpaceCanvas;
            public int OverlayCanvas;
            public int TMPElements;
        }

        [System.Serializable]
        internal class Payload
        {
            public string build_guid;
            public int build_type;
            public Counter component_count;
        }
    }
}
