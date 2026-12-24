// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
#if CINEMACHINE_UNITY_INPUTSYSTEM
namespace Unity.Cinemachine
{
    public partial class CinemachineInputProvider : UnityEngine.MonoBehaviour, Unity.Cinemachine.AxisState.IInputAxisProvider
    {
        public bool AutoEnableInputs;
        public int PlayerIndex;
        public UnityEngine.InputSystem.InputActionReference XYAxis;
        public UnityEngine.InputSystem.InputActionReference ZAxis;
        public CinemachineInputProvider() { }
    public virtual float GetAxisValue(int axis) { return default; }
    protected virtual void OnDisable() { }
    protected UnityEngine.InputSystem.InputAction ResolveForPlayer(int axis, UnityEngine.InputSystem.InputActionReference actionRef) { return default; }
    }
}
#endif
