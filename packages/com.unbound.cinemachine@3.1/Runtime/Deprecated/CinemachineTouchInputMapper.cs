// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine
{
    public partial class CinemachineTouchInputMapper : UnityEngine.MonoBehaviour
    {
        public float TouchSensitivityX;
        public float TouchSensitivityY;
        public string TouchXInputMapTo;
        public string TouchYInputMapTo;
        public CinemachineTouchInputMapper() { }
    }
}
