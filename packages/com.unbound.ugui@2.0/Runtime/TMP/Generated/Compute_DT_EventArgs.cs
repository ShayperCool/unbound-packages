// Clean-room Unbound UGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
namespace TMPro
{
    public partial class Compute_DT_EventArgs
    {
        public global::UnityEngine.Color[] Colors;
        public global::TMPro.Compute_DistanceTransform_EventTypes EventType;
        public float ProgressPercentage;
        public Compute_DT_EventArgs(global::TMPro.Compute_DistanceTransform_EventTypes type, float progress) { }
        public Compute_DT_EventArgs(global::TMPro.Compute_DistanceTransform_EventTypes type, global::UnityEngine.Color[] colors) { }
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
