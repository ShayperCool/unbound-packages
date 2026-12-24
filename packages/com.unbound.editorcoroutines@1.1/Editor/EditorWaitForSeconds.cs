// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Unbound Contributors

namespace Unity.EditorCoroutines.Editor
{
    /// <summary>
    /// Suspends an <see cref="EditorCoroutine"/> for a specified duration in seconds,
    /// measured against <see cref="UnityEditor.EditorApplication.timeSinceStartup"/>.
    /// </summary>
    public class EditorWaitForSeconds
    {
        /// <summary>
        /// Duration in seconds to wait.
        /// </summary>
        public float WaitTime { get; }

        /// <summary>
        /// Creates a yield token that suspends an Editor coroutine for <paramref name="time"/> seconds.
        /// </summary>
        /// <param name="time">The duration in seconds to wait.</param>
        public EditorWaitForSeconds(float time)
        {
            WaitTime = time;
        }
    }
}
