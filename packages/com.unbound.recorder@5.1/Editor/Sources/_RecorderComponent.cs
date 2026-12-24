// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections;
using UnityEngine;

namespace UnityEditor.Recorder
{
    [ExecuteInEditMode]
    internal class RecorderComponent : MonoBehaviour
    {
        public bool deferredStartRecording;

        [NonSerialized]
        public Func<bool> ShouldRequestFrameCb;

        [NonSerialized]
        public Action FrameReadyCb;

        [NonSerialized]
        internal Action PrepareFrameCb;

        [NonSerialized]
        internal Action OnDestroyCb;

        private bool m_FramePrepared;
        private Coroutine m_CaptureCoroutine;

        private void OnEnable()
        {
            if (Application.isPlaying && m_CaptureCoroutine == null)
                m_CaptureCoroutine = StartCoroutine(CaptureEndOfFrameLoop());
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying)
                return;

            if (ShouldRequestFrameCb != null && !ShouldRequestFrameCb())
                return;

            PrepareFrameCb?.Invoke();
            m_FramePrepared = true;
        }

        private IEnumerator CaptureEndOfFrameLoop()
        {
            var waitEof = new WaitForEndOfFrame();
            while (enabled)
            {
                yield return waitEof;
                if (ShouldRequestFrameCb != null && !ShouldRequestFrameCb())
                    continue;

                if (!m_FramePrepared)
                    PrepareFrameCb?.Invoke();
                m_FramePrepared = false;
                FrameReadyCb?.Invoke();
            }
        }

        private void OnDisable()
        {
            if (m_CaptureCoroutine != null)
            {
                StopCoroutine(m_CaptureCoroutine);
                m_CaptureCoroutine = null;
            }
        }

        private void OnDestroy()
        {
            OnDestroyCb?.Invoke();
        }
    }
}
