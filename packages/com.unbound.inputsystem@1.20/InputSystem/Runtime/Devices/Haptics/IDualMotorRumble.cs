// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.Haptics
{
    public unsafe partial interface IDualMotorRumble : global::UnityEngine.InputSystem.Haptics.IHaptics
    {
        void SetMotorSpeeds(float lowFrequency, float highFrequency);
    }
}
