// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine
{
    [UnityEngine.DisallowMultipleComponent]
    [UnityEngine.ExecuteAlways]
    public partial class CinemachineDollyCart : UnityEngine.MonoBehaviour
    {
        public Unity.Cinemachine.CinemachinePathBase m_Path;
        [UnityEngine.Serialization.FormerlySerializedAs("m_CurrentDistance")]
        public float m_Position;
        public Unity.Cinemachine.CinemachinePathBase.PositionUnits m_PositionUnits;
        [UnityEngine.Serialization.FormerlySerializedAs("m_Velocity")]
        public float m_Speed;
        public Unity.Cinemachine.CinemachineDollyCart.UpdateMethod m_UpdateMethod;
        public CinemachineDollyCart() { }

        public enum UpdateMethod
        {
            Update = 0,
            FixedUpdate = 1,
            LateUpdate = 2,
        }
    }
}
