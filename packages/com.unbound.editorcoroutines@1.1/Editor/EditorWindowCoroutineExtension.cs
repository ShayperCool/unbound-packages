// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Unbound Contributors

using System;
using System.Collections;
using UnityEditor;
using UnityEngine;

namespace Unity.EditorCoroutines.Editor
{
    /// <summary>
    /// Extension methods for starting and stopping <see cref="EditorCoroutine"/> instances
    /// owned by an <see cref="EditorWindow"/>.
    /// </summary>
    public static class EditorWindowCoroutineExtension
    {
        /// <summary>
        /// Starts an Edit-mode coroutine owned by <paramref name="window"/>.
        /// </summary>
        /// <param name="window">The owning <see cref="EditorWindow"/>.</param>
        /// <param name="routine">The coroutine iterator to execute.</param>
        /// <returns>A handle representing the started coroutine.</returns>
        public static EditorCoroutine StartCoroutine(this EditorWindow window, IEnumerator routine)
        {
            if (routine == null)
                throw new ArgumentNullException(nameof(routine));

            return EditorCoroutineUtility.StartCoroutine(routine, window);
        }

        /// <summary>
        /// Stops an <see cref="EditorCoroutine"/> owned by <paramref name="window"/>.
        /// Logs an error and leaves the coroutine running if it is ownerless or owned by another object.
        /// </summary>
        /// <param name="window">The owning <see cref="EditorWindow"/>.</param>
        /// <param name="coroutine">The coroutine handle to stop.</param>
        public static void StopCoroutine(this EditorWindow window, EditorCoroutine coroutine)
        {
            if (coroutine == null)
            {
                Debug.LogAssertion("Provided EditorCoroutine handle is null.");
                return;
            }

            if (!coroutine.HasOwner)
            {
                Debug.LogError("Cannot stop an ownerless EditorCoroutine via EditorWindow.StopCoroutine; use EditorCoroutineUtility.StopCoroutine instead.");
                return;
            }

            if (window == null || !coroutine.IsOwnedBy(window))
            {
                Debug.LogError("Cannot stop EditorCoroutine because it is owned by another object.");
                return;
            }

            coroutine.Stop();
        }
    }
}
