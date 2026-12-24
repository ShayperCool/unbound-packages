// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591
using UnityEngine.InputSystem.Layouts;

namespace UnityEngine.InputSystem
{
    [InputControlLayout(isGenericTypeOfDevice = true)]
    public unsafe partial class Sensor : InputDevice
    {
        private float m_SamplingFrequency = 60f;

        public float samplingFrequency
        {
            get => m_SamplingFrequency;
            set => m_SamplingFrequency = value;
        }

        public Sensor() { }
    }
}
