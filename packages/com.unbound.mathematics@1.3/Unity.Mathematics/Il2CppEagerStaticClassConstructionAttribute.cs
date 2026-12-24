// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
using System;

namespace Unity.IL2CPP.CompilerServices
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, Inherited = false, AllowMultiple = false)]
    internal class Il2CppEagerStaticClassConstructionAttribute : Attribute
    {
    }
}
