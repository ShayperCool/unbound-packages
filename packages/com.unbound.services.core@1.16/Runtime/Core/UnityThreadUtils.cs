using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace Unity.Services.Core
{
    internal static class UnityThreadUtils
    {
        private static int s_UnityThreadId;
        private static SynchronizationContext s_UnitySyncContext;

        internal static int UnityThreadId => s_UnityThreadId;

        internal static SynchronizationContext UnitySyncContext => s_UnitySyncContext;

        internal static bool IsRunningOnUnityThread => Thread.CurrentThread.ManagedThreadId == s_UnityThreadId;

#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
#endif
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void CaptureUnityThreadInfo()
        {
            s_UnityThreadId = Thread.CurrentThread.ManagedThreadId;
            s_UnitySyncContext = SynchronizationContext.Current;
        }

        internal static Task PostAsync(Action action)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));
            var ctx = s_UnitySyncContext;
            if (ctx == null)
            {
                try
                {
                    action();
                    return Task.CompletedTask;
                }
                catch (Exception ex)
                {
                    return Task.FromException(ex);
                }
            }

            var tcs = new TaskCompletionSource<object>(TaskCreationOptions.RunContinuationsAsynchronously);
            ctx.Post(static state =>
            {
                var (cb, completion) = ((Action, TaskCompletionSource<object>))state;
                try
                {
                    cb();
                    completion.TrySetResult(null);
                }
                catch (Exception ex)
                {
                    completion.TrySetException(ex);
                }
            }, (action, tcs));
            return tcs.Task;
        }

        internal static Task PostAsync(Action<object> action, object state)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));
            var ctx = s_UnitySyncContext;
            if (ctx == null)
            {
                try
                {
                    action(state);
                    return Task.CompletedTask;
                }
                catch (Exception ex)
                {
                    return Task.FromException(ex);
                }
            }

            var tcs = new TaskCompletionSource<object>(TaskCreationOptions.RunContinuationsAsynchronously);
            ctx.Post(static boxed =>
            {
                var (cb, arg, completion) = ((Action<object>, object, TaskCompletionSource<object>))boxed;
                try
                {
                    cb(arg);
                    completion.TrySetResult(null);
                }
                catch (Exception ex)
                {
                    completion.TrySetException(ex);
                }
            }, (action, state, tcs));
            return tcs.Task;
        }

        internal static Task<T> PostAsync<T>(Func<T> action)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));
            var ctx = s_UnitySyncContext;
            if (ctx == null)
            {
                try
                {
                    return Task.FromResult(action());
                }
                catch (Exception ex)
                {
                    return Task.FromException<T>(ex);
                }
            }

            var tcs = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
            ctx.Post(static boxed =>
            {
                var (cb, completion) = ((Func<T>, TaskCompletionSource<T>))boxed;
                try
                {
                    completion.TrySetResult(cb());
                }
                catch (Exception ex)
                {
                    completion.TrySetException(ex);
                }
            }, (action, tcs));
            return tcs.Task;
        }

        internal static Task<T> PostAsync<T>(Func<object, T> action, object state)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));
            var ctx = s_UnitySyncContext;
            if (ctx == null)
            {
                try
                {
                    return Task.FromResult(action(state));
                }
                catch (Exception ex)
                {
                    return Task.FromException<T>(ex);
                }
            }

            var tcs = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
            ctx.Post(static boxed =>
            {
                var (cb, arg, completion) = ((Func<object, T>, object, TaskCompletionSource<T>))boxed;
                try
                {
                    completion.TrySetResult(cb(arg));
                }
                catch (Exception ex)
                {
                    completion.TrySetException(ex);
                }
            }, (action, state, tcs));
            return tcs.Task;
        }

        internal static void Send(Action action)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));
            var ctx = s_UnitySyncContext;
            if (ctx == null || IsRunningOnUnityThread)
            {
                action();
                return;
            }

            Exception captured = null;
            ctx.Send(_ =>
            {
                try
                {
                    action();
                }
                catch (Exception ex)
                {
                    captured = ex;
                }
            }, null);

            if (captured != null)
            {
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(captured).Throw();
            }
        }

        internal static void Send(Action<object> action, object state)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));
            var ctx = s_UnitySyncContext;
            if (ctx == null || IsRunningOnUnityThread)
            {
                action(state);
                return;
            }

            Exception captured = null;
            ctx.Send(arg =>
            {
                try
                {
                    action(arg);
                }
                catch (Exception ex)
                {
                    captured = ex;
                }
            }, state);

            if (captured != null)
            {
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(captured).Throw();
            }
        }

        internal static T Send<T>(Func<T> action)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));
            var ctx = s_UnitySyncContext;
            if (ctx == null || IsRunningOnUnityThread)
            {
                return action();
            }

            T result = default;
            Exception captured = null;
            ctx.Send(_ =>
            {
                try
                {
                    result = action();
                }
                catch (Exception ex)
                {
                    captured = ex;
                }
            }, null);

            if (captured != null)
            {
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(captured).Throw();
            }

            return result;
        }

        internal static T Send<T>(Func<object, T> action, object state)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));
            var ctx = s_UnitySyncContext;
            if (ctx == null || IsRunningOnUnityThread)
            {
                return action(state);
            }

            T result = default;
            Exception captured = null;
            ctx.Send(arg =>
            {
                try
                {
                    result = action(arg);
                }
                catch (Exception ex)
                {
                    captured = ex;
                }
            }, state);

            if (captured != null)
            {
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(captured).Throw();
            }

            return result;
        }
    }
}
