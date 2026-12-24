// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections;
using UnityEngine;

namespace UnityEditor.Recorder
{
    [ExecuteInEditMode]
    internal class _FrameRequestComponent : MonoBehaviour
    {
        public Action FrameReadyCallback;
        private bool m_LoopRunning;

        private void OnEnable()
        {
            if (Application.isPlaying && !m_LoopRunning)
                StartCoroutine(EndOfFrameLoop());
        }

        private void OnDisable()
        {
            m_LoopRunning = false;
            StopAllCoroutines();
        }

        private IEnumerator EndOfFrameLoop()
        {
            m_LoopRunning = true;
            var waitEof = new WaitForEndOfFrame();
            while (m_LoopRunning && enabled)
            {
                yield return waitEof;
                FrameReadyCallback?.Invoke();
            }
        }
    }
}
