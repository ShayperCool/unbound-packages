// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.Threading;

namespace Unity.Android.Logcat
{
    internal class AndroidLogcatDispatcher
    {
        private struct AsyncWorkItem
        {
            internal IAndroidLogcatTaskInput Input;
            internal Func<IAndroidLogcatTaskInput, IAndroidLogcatTaskResult> AsyncAction;
            internal Action<IAndroidLogcatTaskResult> IntegrateAction;
        }

        private struct IntegrateWorkItem
        {
            internal IAndroidLogcatTaskResult Result;
            internal Action<IAndroidLogcatTaskResult> IntegrateAction;
        }

        private const int kShutdownTimeoutMs = 5000;

        private static int s_MainThreadId;

        private readonly AndroidLogcatRuntimeBase m_Runtime;
        private readonly object m_WorkLock = new object();
        private readonly Queue<AsyncWorkItem> m_WorkQueue = new Queue<AsyncWorkItem>();
        private readonly object m_IntegrateLock = new object();
        private readonly Queue<IntegrateWorkItem> m_IntegrateQueue = new Queue<IntegrateWorkItem>();
        private readonly List<IntegrateWorkItem> m_DrainBuffer = new List<IntegrateWorkItem>();

        private AutoResetEvent m_WakeEvent;
        private ManualResetEvent m_WorkerExitedEvent;
        private volatile bool m_Running;
        private int m_AsyncOperationsInQueue;
        private int m_AsyncOperationsExecuted;
        private int m_PendingIntegrateCount;

        internal static bool isMainThread => Thread.CurrentThread.ManagedThreadId == s_MainThreadId;

        internal int AsyncOperationsInQueue => Volatile.Read(ref m_AsyncOperationsInQueue);
        internal int AsyncOperationsExecuted => Volatile.Read(ref m_AsyncOperationsExecuted);
        internal bool IsRunning => m_Running;

        internal AndroidLogcatDispatcher(AndroidLogcatRuntimeBase runtime)
        {
            m_Runtime = runtime ?? throw new ArgumentNullException(nameof(runtime));
        }

        internal void Initialize()
        {
            if (m_Running)
                throw new InvalidOperationException("AndroidLogcatDispatcher is already initialized.");

            s_MainThreadId = Thread.CurrentThread.ManagedThreadId;
            m_WakeEvent = new AutoResetEvent(false);
            m_WorkerExitedEvent = new ManualResetEvent(false);
            m_Running = true;
            m_Runtime.Update += IntegrateMainThread;

            if (!ThreadPool.QueueUserWorkItem(WorkerLoop))
            {
                m_Running = false;
                m_Runtime.Update -= IntegrateMainThread;
                m_WakeEvent.Dispose();
                m_WorkerExitedEvent.Dispose();
                m_WakeEvent = null;
                m_WorkerExitedEvent = null;
                throw new InvalidOperationException("Failed to queue AndroidLogcatDispatcher background worker.");
            }
        }

        internal void Shutdown()
        {
            if (!m_Running)
                return;

            m_Runtime.Update -= IntegrateMainThread;
            m_Running = false;

            var wake = m_WakeEvent;
            wake?.Set();

            var exited = m_WorkerExitedEvent;
            bool stoppedCleanly = exited == null || exited.WaitOne(kShutdownTimeoutMs);

            lock (m_WorkLock)
            {
                m_WorkQueue.Clear();
                Volatile.Write(ref m_AsyncOperationsInQueue, 0);
            }

            lock (m_IntegrateLock)
            {
                m_IntegrateQueue.Clear();
                Volatile.Write(ref m_PendingIntegrateCount, 0);
            }

            m_DrainBuffer.Clear();

            wake?.Dispose();
            exited?.Dispose();
            m_WakeEvent = null;
            m_WorkerExitedEvent = null;

            if (!stoppedCleanly)
                throw new TimeoutException($"AndroidLogcatDispatcher worker failed to terminate within {kShutdownTimeoutMs} ms.");
        }

        internal void Schedule(
            IAndroidLogcatTaskInput taskData,
            Func<IAndroidLogcatTaskInput, IAndroidLogcatTaskResult> asyncAction,
            bool synchronous)
        {
            Schedule(taskData, asyncAction, null, synchronous);
        }

        internal void Schedule(
            IAndroidLogcatTaskInput taskData,
            Func<IAndroidLogcatTaskInput, IAndroidLogcatTaskResult> asyncAction,
            Action<IAndroidLogcatTaskResult> integrateAction,
            bool synchronous)
        {
            if (asyncAction == null)
                return;

            if (!m_Running)
            {
                AndroidLogcatInternalLog.Log("Ignoring task scheduled on a non-running AndroidLogcatDispatcher.");
                return;
            }

            if (synchronous)
            {
                Interlocked.Increment(ref m_AsyncOperationsExecuted);
                try
                {
                    var result = asyncAction(taskData);
                    integrateAction?.Invoke(result);
                }
                catch (Exception ex)
                {
                    AndroidLogcatInternalLog.Log($"Synchronous task execution failed: {ex.Message}");
                }
                return;
            }

            lock (m_WorkLock)
            {
                if (!m_Running)
                    return;

                m_WorkQueue.Enqueue(new AsyncWorkItem
                {
                    Input = taskData,
                    AsyncAction = asyncAction,
                    IntegrateAction = integrateAction
                });
                Interlocked.Increment(ref m_AsyncOperationsInQueue);
            }

            try
            {
                m_WakeEvent?.Set();
            }
            catch (ObjectDisposedException)
            {
                // Dispatcher shut down concurrently.
            }
        }

        private void WorkerLoop(object state)
        {
            try
            {
                while (m_Running)
                {
                    AsyncWorkItem item;
                    bool hasItem;
                    lock (m_WorkLock)
                    {
                        hasItem = m_WorkQueue.Count > 0;
                        if (hasItem)
                        {
                            item = m_WorkQueue.Dequeue();
                            Interlocked.Decrement(ref m_AsyncOperationsInQueue);
                        }
                        else
                        {
                            item = default;
                        }
                    }

                    if (!hasItem)
                    {
                        var wake = m_WakeEvent;
                        if (wake == null || !m_Running)
                            break;
                        try
                        {
                            wake.WaitOne(100);
                        }
                        catch (ObjectDisposedException)
                        {
                            break;
                        }
                        continue;
                    }

                    Interlocked.Increment(ref m_AsyncOperationsExecuted);
                    IAndroidLogcatTaskResult result = null;
                    bool failed = false;
                    try
                    {
                        result = item.AsyncAction(item.Input);
                    }
                    catch (ThreadAbortException)
                    {
                        throw;
                    }
                    catch (Exception ex)
                    {
                        failed = true;
                        AndroidLogcatInternalLog.Log($"Async task execution failed: {ex.Message}");
                    }

                    if (!failed && item.IntegrateAction != null && m_Running)
                    {
                        lock (m_IntegrateLock)
                        {
                            m_IntegrateQueue.Enqueue(new IntegrateWorkItem
                            {
                                Result = result,
                                IntegrateAction = item.IntegrateAction
                            });
                            Interlocked.Increment(ref m_PendingIntegrateCount);
                        }
                    }
                }
            }
            finally
            {
                try
                {
                    m_WorkerExitedEvent?.Set();
                }
                catch (ObjectDisposedException)
                {
                    // Already disposed.
                }
            }
        }

        private void IntegrateMainThread()
        {
            if (Volatile.Read(ref m_PendingIntegrateCount) == 0)
                return;

            m_DrainBuffer.Clear();
            lock (m_IntegrateLock)
            {
                while (m_IntegrateQueue.Count > 0)
                    m_DrainBuffer.Add(m_IntegrateQueue.Dequeue());
                Volatile.Write(ref m_PendingIntegrateCount, 0);
            }

            for (int i = 0; i < m_DrainBuffer.Count; i++)
            {
                var item = m_DrainBuffer[i];
                try
                {
                    item.IntegrateAction?.Invoke(item.Result);
                }
                catch (Exception ex)
                {
                    AndroidLogcatInternalLog.Log($"Task integration failed: {ex.Message}");
                }
            }

            m_DrainBuffer.Clear();
        }
    }
}
