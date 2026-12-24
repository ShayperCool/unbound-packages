// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine
{
    [System.Serializable]
    public partial struct CinemachineInputAxisDriver
    {
        public float accelTime;
        public float decelTime;
        public float inputValue;
        public float multiplier;
        public string name;
    public bool Update(float deltaTime, ref Unity.Cinemachine.AxisBase axis) { return default; }
    public bool Update(float deltaTime, ref Unity.Cinemachine.AxisState axis) { return default; }
    public void Validate() { }
    }
}
