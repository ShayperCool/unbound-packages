// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using Unity.Burst;

namespace Unity.Networking.Transport
{
    public struct TransportFunctionPointer<T> where T : Delegate
    {
        public readonly FunctionPointer<T> Ptr;

        public TransportFunctionPointer(T executeDelegate)
        {
            Ptr = executeDelegate != null
                ? BurstCompiler.CompileFunctionPointer(executeDelegate)
                : default;
        }

        [Obsolete("Constructing TransportFunctionPointer from an existing FunctionPointer is deprecated. Construct from the delegate itself instead.")]
        public TransportFunctionPointer(FunctionPointer<T> pointer)
        {
            Ptr = pointer;
        }

        [Obsolete("TransportFunctionPointer.Burst is deprecated. Use the constructor that takes a delegate instead.", false)]
        public static TransportFunctionPointer<T> Burst(T burstCompilableDelegate)
        {
            return new TransportFunctionPointer<T>(burstCompilableDelegate);
        }

        [Obsolete("TransportFunctionPointer.Managed is deprecated. Managed delegates will eventually be unsupported.", false)]
        public static TransportFunctionPointer<T> Managed(T managedDelegate)
        {
            return new TransportFunctionPointer<T>(managedDelegate);
        }
    }
}
