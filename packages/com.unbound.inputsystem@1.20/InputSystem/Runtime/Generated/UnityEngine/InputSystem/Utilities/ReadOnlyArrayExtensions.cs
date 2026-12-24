// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.Utilities
{
    public static unsafe partial class ReadOnlyArrayExtensions
    {
        public static bool ContainsReference<TValue>(this global::UnityEngine.InputSystem.Utilities.ReadOnlyArray<TValue> array, TValue value) where TValue : class
        {
            return IndexOfReference(array, value) >= 0;
        }

        public static bool Contains<TValue>(this global::UnityEngine.InputSystem.Utilities.ReadOnlyArray<TValue> array, TValue value) where TValue : global::System.IComparable<TValue>
        {
            int count = array.Count;
            for (int i = 0; i < count; i++)
            {
                var elem = array[i];
                if (elem == null)
                {
                    if (value == null) return true;
                    continue;
                }
                if (elem.CompareTo(value) == 0)
                    return true;
            }
            return false;
        }

        public static int IndexOfReference<TValue>(this global::UnityEngine.InputSystem.Utilities.ReadOnlyArray<TValue> array, TValue value) where TValue : class
        {
            int count = array.Count;
            for (int i = 0; i < count; i++)
            {
                if (ReferenceEquals(array[i], value))
                    return i;
            }
            return -1;
        }
    }
}
