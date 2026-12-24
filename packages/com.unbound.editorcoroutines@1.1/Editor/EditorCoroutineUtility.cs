// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Unbound Contributors

using System;
using System.Collections;
using UnityEngine;

namespace Unity.EditorCoroutines.Editor
{
    /// <summary>
    /// Entry points for starting and stopping Edit-mode coroutines.
    /// </summary>
    public static class EditorCoroutineUtility
    {
        /// <summary>
        /// Starts an Edit-mode coroutine bound to <paramref name="owner"/> via a weak reference.
        /// The coroutine stops automatically if <paramref name="owner"/> is garbage collected.
        /// </summary>
        /// <param name="routine">The coroutine iterator to execute.</param>
        /// <param name="owner">The managing owner object.</param>
        /// <returns>A handle representing the started coroutine.</returns>
        public static EditorCoroutine StartCoroutine(IEnumerator routine, object owner)
        {
            if (routine == null)
                throw new ArgumentNullException(nameof(routine));

            return EditorCoroutine.StartOwned(routine, owner);
        }

        /// <summary>
        /// Starts an ownerless Edit-mode coroutine that runs until completion or explicit stop.
        /// </summary>
        /// <param name="routine">The coroutine iterator to execute.</param>
        /// <returns>A handle representing the started coroutine.</returns>
        public static EditorCoroutine StartCoroutineOwnerless(IEnumerator routine)
        {
            if (routine == null)
                throw new ArgumentNullException(nameof(routine));

            return EditorCoroutine.StartOwnerless(routine);
        }

        /// <summary>
        /// Stops the given <see cref="EditorCoroutine"/> immediately.
        /// </summary>
        /// <param name="coroutine">The coroutine handle to stop.</param>
        public static void StopCoroutine(EditorCoroutine coroutine)
        {
            if (coroutine == null)
            {
                Debug.LogAssertion("EditorCoroutine handle is null.");
                return;
            }

            coroutine.Stop();
        }
    }
}
