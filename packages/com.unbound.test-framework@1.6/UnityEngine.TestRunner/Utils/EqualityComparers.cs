// MIT License - Copyright (c) 2026 Unbound Contributors

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace UnityEngine.TestTools.Utils
{
    public class FloatEqualityComparer : IEqualityComparer<float>
    {
        private const float DefaultError = 0.0001f;
        private static readonly FloatEqualityComparer s_Instance = new FloatEqualityComparer(DefaultError);
        private readonly float m_AllowedError;

        public static FloatEqualityComparer Instance => s_Instance;

        public FloatEqualityComparer(float allowedError)
        {
            m_AllowedError = allowedError;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(float expected, float actual)
        {
            return Utils.AreFloatsEqual(expected, actual, m_AllowedError);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetHashCode(float value)
        {
            return 0;
        }
    }

    public class Vector2EqualityComparer : IEqualityComparer<Vector2>
    {
        private const float DefaultError = 0.0001f;
        private static readonly Vector2EqualityComparer s_Instance = new Vector2EqualityComparer(DefaultError);
        private readonly float m_AllowedError;

        public static Vector2EqualityComparer Instance => s_Instance;

        public Vector2EqualityComparer(float error)
        {
            m_AllowedError = error;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(Vector2 expected, Vector2 actual)
        {
            return Utils.AreFloatsEqual(expected.x, actual.x, m_AllowedError)
                && Utils.AreFloatsEqual(expected.y, actual.y, m_AllowedError);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetHashCode(Vector2 vec2)
        {
            return 0;
        }
    }

    public class Vector2ComparerWithEqualsOperator : IEqualityComparer<Vector2>
    {
        private static readonly Vector2ComparerWithEqualsOperator s_Instance = new Vector2ComparerWithEqualsOperator();

        public static Vector2ComparerWithEqualsOperator Instance => s_Instance;

        private Vector2ComparerWithEqualsOperator()
        {
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(Vector2 expected, Vector2 actual)
        {
            return expected == actual;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetHashCode(Vector2 vec2)
        {
            return 0;
        }
    }

    public class Vector3EqualityComparer : IEqualityComparer<Vector3>
    {
        private const float DefaultError = 0.0001f;
        private static readonly Vector3EqualityComparer s_Instance = new Vector3EqualityComparer(DefaultError);
        private readonly float m_AllowedError;

        public static Vector3EqualityComparer Instance => s_Instance;

        public Vector3EqualityComparer(float allowedError)
        {
            m_AllowedError = allowedError;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(Vector3 expected, Vector3 actual)
        {
            return Utils.AreFloatsEqual(expected.x, actual.x, m_AllowedError)
                && Utils.AreFloatsEqual(expected.y, actual.y, m_AllowedError)
                && Utils.AreFloatsEqual(expected.z, actual.z, m_AllowedError);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetHashCode(Vector3 vec3)
        {
            return 0;
        }
    }

    public class Vector3ComparerWithEqualsOperator : IEqualityComparer<Vector3>
    {
        private static readonly Vector3ComparerWithEqualsOperator s_Instance = new Vector3ComparerWithEqualsOperator();

        public static Vector3ComparerWithEqualsOperator Instance => s_Instance;

        private Vector3ComparerWithEqualsOperator()
        {
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(Vector3 expected, Vector3 actual)
        {
            return expected == actual;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetHashCode(Vector3 vec3)
        {
            return 0;
        }
    }

    public class Vector4EqualityComparer : IEqualityComparer<Vector4>
    {
        private const float DefaultError = 0.0001f;
        private static readonly Vector4EqualityComparer s_Instance = new Vector4EqualityComparer(DefaultError);
        private readonly float m_AllowedError;

        public static Vector4EqualityComparer Instance => s_Instance;

        public Vector4EqualityComparer(float allowedError)
        {
            m_AllowedError = allowedError;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(Vector4 expected, Vector4 actual)
        {
            return Utils.AreFloatsEqual(expected.x, actual.x, m_AllowedError)
                && Utils.AreFloatsEqual(expected.y, actual.y, m_AllowedError)
                && Utils.AreFloatsEqual(expected.z, actual.z, m_AllowedError)
                && Utils.AreFloatsEqual(expected.w, actual.w, m_AllowedError);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetHashCode(Vector4 vec4)
        {
            return 0;
        }
    }

    public class Vector4ComparerWithEqualsOperator : IEqualityComparer<Vector4>
    {
        private static readonly Vector4ComparerWithEqualsOperator s_Instance = new Vector4ComparerWithEqualsOperator();

        public static Vector4ComparerWithEqualsOperator Instance => s_Instance;

        private Vector4ComparerWithEqualsOperator()
        {
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(Vector4 expected, Vector4 actual)
        {
            return expected == actual;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetHashCode(Vector4 vec4)
        {
            return 0;
        }
    }

    public class ColorEqualityComparer : IEqualityComparer<Color>
    {
        private const float DefaultError = 0.01f;
        private static readonly ColorEqualityComparer s_Instance = new ColorEqualityComparer(DefaultError);
        private readonly float m_AllowedError;

        public static ColorEqualityComparer Instance => s_Instance;

        public ColorEqualityComparer(float error)
        {
            m_AllowedError = error;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(Color expected, Color actual)
        {
            return Utils.AreFloatsEqual(expected.r, actual.r, m_AllowedError)
                && Utils.AreFloatsEqual(expected.g, actual.g, m_AllowedError)
                && Utils.AreFloatsEqual(expected.b, actual.b, m_AllowedError)
                && Utils.AreFloatsEqual(expected.a, actual.a, m_AllowedError);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetHashCode(Color color)
        {
            return 0;
        }
    }

    public class QuaternionEqualityComparer : IEqualityComparer<Quaternion>
    {
        private const float DefaultError = 0.00001f;
        private static readonly QuaternionEqualityComparer s_Instance = new QuaternionEqualityComparer(DefaultError);
        private readonly float m_AllowedError;

        public static QuaternionEqualityComparer Instance => s_Instance;

        public QuaternionEqualityComparer(float allowedError)
        {
            m_AllowedError = allowedError;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(Quaternion expected, Quaternion actual)
        {
            float dot = expected.x * actual.x + expected.y * actual.y + expected.z * actual.z + expected.w * actual.w;
            return Math.Abs(dot) > 1f - m_AllowedError;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetHashCode(Quaternion quaternion)
        {
            return 0;
        }
    }
}
