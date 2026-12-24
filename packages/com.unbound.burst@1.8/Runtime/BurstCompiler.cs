// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Unity.Burst.LowLevel;

namespace Unity.Burst
{
    public static unsafe class BurstCompiler
    {
        public static readonly BurstCompilerOptions Options = new BurstCompilerOptions();

        private readonly struct StaticDelegateKey : IEquatable<StaticDelegateKey>
        {
            public readonly Type DelegateType;
            public readonly MethodInfo Method;

            public StaticDelegateKey(Type delegateType, MethodInfo method)
            {
                DelegateType = delegateType;
                Method = method;
            }

            public bool Equals(StaticDelegateKey other)
            {
                return ReferenceEquals(DelegateType, other.DelegateType) && ReferenceEquals(Method, other.Method);
            }

            public override bool Equals(object obj) => obj is StaticDelegateKey other && Equals(other);

            public override int GetHashCode() => HashCode.Combine(DelegateType, Method);
        }

        private sealed class PinnedFunctionPointer
        {
            public readonly Delegate Delegate;
            public readonly IntPtr Pointer;

            public PinnedFunctionPointer(Delegate del)
            {
                Delegate = del;
                Pointer = Marshal.GetFunctionPointerForDelegate(del);
            }
        }

        private static readonly ConcurrentDictionary<StaticDelegateKey, PinnedFunctionPointer> s_StaticDelegateCache =
            new ConcurrentDictionary<StaticDelegateKey, PinnedFunctionPointer>();

        private static readonly ConcurrentDictionary<IntPtr, Delegate> s_PtrToDelegate =
            new ConcurrentDictionary<IntPtr, Delegate>();

        public static bool IsEnabled => Options.IsEnabled;

        public static bool IsLoadAdditionalLibrarySupported()
        {
            return false;
        }

        public static void SetExecutionMode(BurstExecutionEnvironment mode)
        {
            BurstCompilerService.SetCurrentExecutionMode((uint)mode);
        }

        public static BurstExecutionEnvironment GetExecutionMode()
        {
            return (BurstExecutionEnvironment)BurstCompilerService.GetCurrentExecutionMode();
        }

        public static FunctionPointer<T> CompileFunctionPointer<T>(T delegateMethod) where T : class
        {
            if (delegateMethod == null)
            {
                throw new NullReferenceException("The delegate passed to BurstCompiler.CompileFunctionPointer cannot be null.");
            }

            if (delegateMethod is not Delegate del)
            {
                throw new ArgumentException($"Type '{typeof(T).FullName}' is not a delegate type.", nameof(delegateMethod));
            }

            Delegate[] invocationList = del.GetInvocationList();
            if (invocationList.Length > 1)
            {
                throw new ArgumentException("Multicast delegates are not supported by BurstCompiler.CompileFunctionPointer.", nameof(delegateMethod));
            }

            if (del.Target != null)
            {
                throw new ArgumentException("Only static method delegates are supported by BurstCompiler.CompileFunctionPointer.", nameof(delegateMethod));
            }

            IntPtr ptr = RegisterDelegate(typeof(T), del);
            return new FunctionPointer<T>(ptr);
        }

        private static IntPtr RegisterDelegate(Type delegateType, Delegate del)
        {
            var key = new StaticDelegateKey(delegateType, del.Method);
            PinnedFunctionPointer entry = s_StaticDelegateCache.GetOrAdd(key, _ =>
            {
                var pinned = new PinnedFunctionPointer(del);
                s_PtrToDelegate[pinned.Pointer] = pinned.Delegate;
                return pinned;
            });
            return entry.Pointer;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryGetRegisteredDelegate(IntPtr ptr, out Delegate del)
        {
            if (ptr == IntPtr.Zero)
            {
                del = null;
                return false;
            }
            return s_PtrToDelegate.TryGetValue(ptr, out del);
        }

        public static IntPtr CompileILPPMethod2(RuntimeMethodHandle burstMethodHandle)
        {
            if (burstMethodHandle.Value == IntPtr.Zero)
            {
                throw new ArgumentException("Invalid RuntimeMethodHandle.", nameof(burstMethodHandle));
            }
            return burstMethodHandle.Value;
        }

        public static void* GetILPPMethodFunctionPointer2(
            IntPtr ilppMethod,
            RuntimeMethodHandle managedMethodHandle,
            RuntimeTypeHandle delegateTypeHandle)
        {
            if (managedMethodHandle.Value == IntPtr.Zero || delegateTypeHandle.Value == IntPtr.Zero)
            {
                return (void*)ilppMethod;
            }

            MethodBase methodBase = MethodBase.GetMethodFromHandle(managedMethodHandle);
            Type delegateType = Type.GetTypeFromHandle(delegateTypeHandle);
            if (methodBase is MethodInfo methodInfo && delegateType != null)
            {
                Delegate del = Delegate.CreateDelegate(delegateType, methodInfo);
                return (void*)RegisterDelegate(delegateType, del);
            }

            return (void*)ilppMethod;
        }

        [Obsolete("This method will be removed in a future version of Burst")]
        public static IntPtr CompileILPPMethod(
            RuntimeMethodHandle burstMethodHandle,
            RuntimeMethodHandle managedMethodHandle,
            RuntimeTypeHandle delegateTypeHandle)
        {
            if (managedMethodHandle.Value != IntPtr.Zero && delegateTypeHandle.Value != IntPtr.Zero)
            {
                MethodBase methodBase = MethodBase.GetMethodFromHandle(managedMethodHandle);
                Type delegateType = Type.GetTypeFromHandle(delegateTypeHandle);
                if (methodBase is MethodInfo methodInfo && delegateType != null)
                {
                    Delegate del = Delegate.CreateDelegate(delegateType, methodInfo);
                    return RegisterDelegate(delegateType, del);
                }
            }
            return burstMethodHandle.Value;
        }

        [Obsolete("This method will be removed in a future version of Burst")]
        public static void* GetILPPMethodFunctionPointer(IntPtr ilppMethod)
        {
            return (void*)ilppMethod;
        }

        [Obsolete("This method will be removed in a future version of Burst")]
        public static void* CompileUnsafeStaticMethod(RuntimeMethodHandle handle)
        {
            throw new NotImplementedException("BurstCompiler.CompileUnsafeStaticMethod is not supported in managed-first execution.");
        }

#if UNITY_EDITOR
        internal sealed class DomainReloadStateSingleton : UnityEditor.ScriptableSingleton<DomainReloadStateSingleton>
        {
            public bool AlreadyLoaded;
            public bool IsScriptDebugInfoEnabled;
            public bool PackagesChanged;
        }
#endif
    }
}
