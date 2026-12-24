// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.LowLevel
{
    [global::System.Serializable]
    public unsafe partial struct InputMetrics
    {
        public float averageEventBytesPerFrame => totalUpdateCount > 0 ? (float)totalEventBytes / totalUpdateCount : 0f;
        public double averageLagTimePerEvent => totalEventCount > 0 ? totalEventLagTime / totalEventCount : 0.0;
        public double averageProcessingTimePerEvent => totalEventCount > 0 ? totalEventProcessingTime / totalEventCount : 0.0;
        public int currentControlCount { get; set; }
        public int currentLayoutCount { get; set; }
        public int currentNumDevices { get; set; }
        public int currentStateSizeInBytes { get; set; }
        public int maxNumDevices { get; set; }
        public int maxStateSizeInBytes { get; set; }
        public int totalEventBytes { get; set; }
        public int totalEventCount { get; set; }
        public double totalEventLagTime { get; set; }
        public double totalEventProcessingTime { get; set; }
        public int totalUpdateCount { get; set; }
    }
}
