// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    public static partial class SwapCollectionExtensions
    {
        public static bool TrySwap<TValue>(this global::System.Collections.Generic.IList<TValue> list, int from, int to, out global::System.Exception error)
        {
            if (list == null) { error = new global::System.ArgumentNullException(nameof(list)); return false; }
            if (from < 0 || from >= list.Count) { error = new global::System.ArgumentOutOfRangeException(nameof(from)); return false; }
            if (to < 0 || to >= list.Count) { error = new global::System.ArgumentOutOfRangeException(nameof(to)); return false; }
            error = null;
            if (from != to)
            {
                var tmp = list[from];
                list[from] = list[to];
                list[to] = tmp;
            }
            return true;
        }
    }
}
