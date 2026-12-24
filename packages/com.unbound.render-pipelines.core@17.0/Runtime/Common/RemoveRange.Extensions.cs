// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    public static partial class RemoveRangeExtensions
    {
        public static bool TryRemoveElementsInRange<TValue>(this global::System.Collections.Generic.IList<TValue> list, int index, int count, out global::System.Exception error)
        {
            if (list == null) { error = new global::System.ArgumentNullException(nameof(list)); return false; }
            if (index < 0 || count < 0 || index > list.Count || count > list.Count - index) { error = new global::System.ArgumentOutOfRangeException(nameof(index)); return false; }
            error = null;
            for (int i = index + count - 1; i >= index; i--)
                list.RemoveAt(i);
            return true;
        }
    }
}
