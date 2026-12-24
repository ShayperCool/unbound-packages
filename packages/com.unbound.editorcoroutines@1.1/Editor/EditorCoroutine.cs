// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Unbound Contributors

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Unity.EditorCoroutines.Editor
{
    /// <summary>
    /// Handle representing a scheduled Edit-mode coroutine driven by <see cref="EditorApplication.update"/>.
    /// </summary>
    public class EditorCoroutine
    {
        private enum WaitKind : byte
        {
            None = 0,
            WaitForSeconds = 1,
            AsyncOperation = 2,
            EditorCoroutine = 3,
        }

        internal enum QueueMembership : byte
        {
            None = 0,
            Active = 1,
            Pending = 2,
        }

        // Intrusive doubly-linked list links managed by EditorCoroutineScheduler (O(1), zero-alloc).
        internal EditorCoroutine _prev;
        internal EditorCoroutine _next;
        internal QueueMembership _membership;

        private readonly bool _hasOwner;
        private readonly WeakReference _ownerRef;

        private IEnumerator _currentRoutine;
        private Stack<IEnumerator> _parentStack;
        private bool _isStopped;
        private bool _isDone;
        private ulong _doneTick;

        private WaitKind _waitKind;
        private bool _waitTimerInitialized;
        private double _waitStartTime;
        private float _waitDuration;
        private AsyncOperation _waitAsyncOp;
        private EditorCoroutine _waitCoroutine;

        internal EditorCoroutine(IEnumerator routine)
        {
            _currentRoutine = routine;
            _hasOwner = false;
            _ownerRef = null;
        }

        internal EditorCoroutine(IEnumerator routine, object owner)
        {
            _currentRoutine = routine;
            _hasOwner = true;
            _ownerRef = owner != null ? new WeakReference(owner) : null;
        }

        internal bool HasOwner => _hasOwner;

        internal bool IsOwnedBy(object candidate)
        {
            return _hasOwner
                && _ownerRef != null
                && ReferenceEquals(_ownerRef.Target, candidate);
        }

        internal static EditorCoroutine StartOwnerless(IEnumerator routine)
        {
            var coroutine = new EditorCoroutine(routine);
            EditorCoroutineScheduler.Enqueue(coroutine);
            return coroutine;
        }

        internal static EditorCoroutine StartOwned(IEnumerator routine, object owner)
        {
            var coroutine = new EditorCoroutine(routine, owner);
            EditorCoroutineScheduler.Enqueue(coroutine);
            return coroutine;
        }

        internal void Stop()
        {
            if (_isStopped)
                return;

            _isStopped = true;
            EditorCoroutineScheduler.Remove(this);

            // Release strong references promptly without calling IDisposable.Dispose().
            _currentRoutine = null;
            if (_parentStack != null)
            {
                _parentStack.Clear();
                _parentStack = null;
            }
            ClearWait();
        }

        internal void Tick(ulong currentTick)
        {
            if (_isStopped)
                return;

            if (_hasOwner && (_ownerRef == null || ReferenceEquals(_ownerRef.Target, null)))
            {
                Stop();
                return;
            }

            switch (_waitKind)
            {
                case WaitKind.WaitForSeconds:
                {
                    double now = EditorApplication.timeSinceStartup;
                    if (!_waitTimerInitialized)
                    {
                        _waitStartTime = now;
                        _waitTimerInitialized = true;
                    }
                    if (!(now - _waitStartTime >= (double)_waitDuration))
                        return;
                    ClearWait();
                    break;
                }

                case WaitKind.AsyncOperation:
                    if (_waitAsyncOp != null && !_waitAsyncOp.isDone)
                        return;
                    ClearWait();
                    break;

                case WaitKind.EditorCoroutine:
                    if (_waitCoroutine != null && (!_waitCoroutine._isDone || _waitCoroutine._doneTick >= currentTick))
                        return;
                    ClearWait();
                    break;
            }

            while (true)
            {
                IEnumerator active = _currentRoutine;
                if (active == null)
                {
                    Complete(currentTick);
                    return;
                }

                bool moved;
                object yielded = null;
                try
                {
                    moved = active.MoveNext();
                    if (moved && !_isStopped)
                        yielded = active.Current;
                }
                catch
                {
                    if (!_isStopped)
                    {
                        if (_parentStack != null && _parentStack.Count > 0)
                        {
                            _currentRoutine = _parentStack.Pop();
                            ClearWait();
                        }
                        else
                        {
                            Complete(currentTick);
                        }
                    }
                    throw;
                }

                if (_isStopped)
                    return;

                if (moved)
                {
                    ProcessYielded(yielded);
                    return;
                }

                if (_parentStack != null && _parentStack.Count > 0)
                {
                    _currentRoutine = _parentStack.Pop();
                    continue;
                }

                Complete(currentTick);
                return;
            }
        }

        private void ProcessYielded(object yielded)
        {
            if (yielded == null)
                return;

            if (yielded is EditorWaitForSeconds waitForSeconds)
            {
                _waitKind = WaitKind.WaitForSeconds;
                _waitDuration = waitForSeconds.WaitTime;
                _waitTimerInitialized = false;
            }
            else if (yielded is EditorCoroutine childCoroutine)
            {
                _waitKind = WaitKind.EditorCoroutine;
                _waitCoroutine = childCoroutine;
            }
            else if (yielded is AsyncOperation asyncOp)
            {
                _waitKind = WaitKind.AsyncOperation;
                _waitAsyncOp = asyncOp;
            }
            else if (yielded is IEnumerator nested)
            {
                if (_parentStack == null)
                    _parentStack = new Stack<IEnumerator>(4);
                _parentStack.Push(_currentRoutine);
                _currentRoutine = nested;
            }
        }

        private void ClearWait()
        {
            _waitKind = WaitKind.None;
            _waitTimerInitialized = false;
            _waitStartTime = 0.0;
            _waitDuration = 0f;
            _waitAsyncOp = null;
            _waitCoroutine = null;
        }

        private void Complete(ulong currentTick)
        {
            _isDone = true;
            _doneTick = currentTick;
            Stop();
        }
    }

    /// <summary>
    /// Shared O(1) intrusive-list dispatcher backed by a single cached
    /// <see cref="EditorApplication.CallbackFunction"/> subscription.
    /// </summary>
    internal static class EditorCoroutineScheduler
    {
        private static readonly EditorApplication.CallbackFunction s_UpdateCallback = DispatchUpdate;

        private static EditorCoroutine s_ActiveHead;
        private static EditorCoroutine s_ActiveTail;
        private static EditorCoroutine s_PendingHead;
        private static EditorCoroutine s_PendingTail;
        private static EditorCoroutine s_NextCursor;

        private static int s_TotalCount;
        private static bool s_Subscribed;
        private static bool s_IsDispatching;
        private static ulong s_TickId;

        internal static void Enqueue(EditorCoroutine node)
        {
            if (s_IsDispatching)
                AppendPending(node);
            else
                AppendActive(node);

            s_TotalCount++;
            if (!s_Subscribed)
            {
                EditorApplication.update += s_UpdateCallback;
                s_Subscribed = true;
            }
        }

        internal static void Remove(EditorCoroutine node)
        {
            if (node._membership == EditorCoroutine.QueueMembership.Active)
            {
                if (ReferenceEquals(s_NextCursor, node))
                    s_NextCursor = node._next;

                Unlink(node, ref s_ActiveHead, ref s_ActiveTail);
                node._membership = EditorCoroutine.QueueMembership.None;
                s_TotalCount--;
            }
            else if (node._membership == EditorCoroutine.QueueMembership.Pending)
            {
                Unlink(node, ref s_PendingHead, ref s_PendingTail);
                node._membership = EditorCoroutine.QueueMembership.None;
                s_TotalCount--;
            }
            else
            {
                return;
            }

            if (!s_IsDispatching && s_TotalCount == 0 && s_Subscribed)
            {
                EditorApplication.update -= s_UpdateCallback;
                s_Subscribed = false;
            }
        }

        private static void DispatchUpdate()
        {
            if (s_IsDispatching)
                return;

            s_IsDispatching = true;
            ulong currentTick = ++s_TickId;
            try
            {
                EditorCoroutine current = s_ActiveHead;
                while (current != null)
                {
                    s_NextCursor = current._next;
                    try
                    {
                        current.Tick(currentTick);
                    }
                    catch (Exception ex)
                    {
                        Debug.LogException(ex);
                    }
                    current = s_NextCursor;
                }
            }
            finally
            {
                s_NextCursor = null;
                s_IsDispatching = false;
                SplicePendingToActive();
                if (s_TotalCount == 0 && s_Subscribed)
                {
                    EditorApplication.update -= s_UpdateCallback;
                    s_Subscribed = false;
                }
            }
        }

        private static void AppendActive(EditorCoroutine node)
        {
            node._prev = s_ActiveTail;
            node._next = null;
            if (s_ActiveTail != null)
                s_ActiveTail._next = node;
            else
                s_ActiveHead = node;
            s_ActiveTail = node;
            node._membership = EditorCoroutine.QueueMembership.Active;
        }

        private static void AppendPending(EditorCoroutine node)
        {
            node._prev = s_PendingTail;
            node._next = null;
            if (s_PendingTail != null)
                s_PendingTail._next = node;
            else
                s_PendingHead = node;
            s_PendingTail = node;
            node._membership = EditorCoroutine.QueueMembership.Pending;
        }

        private static void SplicePendingToActive()
        {
            EditorCoroutine node = s_PendingHead;
            if (node == null)
                return;

            s_PendingHead = null;
            s_PendingTail = null;

            while (node != null)
            {
                EditorCoroutine next = node._next;
                node._prev = null;
                node._next = null;
                AppendActive(node);
                node = next;
            }
        }

        private static void Unlink(
            EditorCoroutine node,
            ref EditorCoroutine head,
            ref EditorCoroutine tail)
        {
            EditorCoroutine prev = node._prev;
            EditorCoroutine next = node._next;

            if (prev != null)
                prev._next = next;
            else
                head = next;

            if (next != null)
                next._prev = prev;
            else
                tail = prev;

            node._prev = null;
            node._next = null;
        }
    }
}
