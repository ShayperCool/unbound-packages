// MIT License - Copyright (c) 2026 Unbound Contributors

using System;
using System.Runtime.CompilerServices;

namespace UnityEngine.TestTools.Utils
{
    public static class Utils
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool AreFloatsEqual(float expected, float actual, float epsilon)
        {
            if (expected == actual)
                return true;

            if (float.IsNaN(expected) || float.IsNaN(actual) || float.IsInfinity(expected) || float.IsInfinity(actual))
                return false;

            float absDiff = Math.Abs(actual - expected);
            if (expected == 0f || actual == 0f)
                return absDiff <= epsilon;

            float absExpected = Math.Abs(expected);
            float absActual = Math.Abs(actual);
            float maxAbs = absExpected > absActual ? absExpected : absActual;
            return (absDiff / maxAbs) <= epsilon;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool AreFloatsEqualAbsoluteError(float expected, float actual, float allowedAbsoluteError)
        {
            return Math.Abs(actual - expected) < allowedAbsoluteError;
        }

        public static GameObject CreatePrimitive(PrimitiveType type)
        {
            return GameObject.CreatePrimitive(type);
        }
    }
}
