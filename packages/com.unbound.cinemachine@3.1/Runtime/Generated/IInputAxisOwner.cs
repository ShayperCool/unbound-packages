// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine
{
    public partial interface IInputAxisOwner
    {
     void GetInputAxes(System.Collections.Generic.List<Unity.Cinemachine.IInputAxisOwner.AxisDescriptor> axes);

        public partial struct AxisDescriptor
        {
            public Unity.Cinemachine.IInputAxisOwner.AxisDescriptor.AxisGetter DrivenAxis;
            public Unity.Cinemachine.IInputAxisOwner.AxisDescriptor.Hints Hint;
            public string Name;

            public delegate ref Unity.Cinemachine.InputAxis AxisGetter();

            public enum Hints
            {
                Default = 0,
                X = 1,
                Y = 2,
            }
        }
    }
}
