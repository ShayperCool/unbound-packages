// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine
{
    public partial class HeadingTracker
    {
        public int FilterSize { get => default; }
        public HeadingTracker(int filterSize) { }
    public void Add(UnityEngine.Vector3 velocity) { }
    public void DecayHistory() { }
    public UnityEngine.Vector3 GetReliableHeading() { return default; }
    }
}
