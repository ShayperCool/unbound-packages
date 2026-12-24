using System;
using UnityEngine;

namespace Unity.Cinemachine
{
    public static partial class Damper
    {
        public const float kNegligibleResidual = 0.01f;
        private const float kLogNegligibleResidual = -4.605170185988091f; // ln(0.01)

        private static float DecayConstant(float time, float residual)
        {
            return Mathf.Log(1f / residual) / time;
        }

        private static float DecayingRemainder(float initial, float decayConstant, float deltaTime)
        {
            return initial / Mathf.Exp(decayConstant * deltaTime);
        }

        public static float Damp(float initial, float dampTime, float deltaTime)
        {
            if (deltaTime <= 0f)
                return 0f;
            if (dampTime < 0.0001f || Mathf.Abs(initial) < 0.0001f)
                return initial;
            float factor = 1f - Mathf.Exp(kLogNegligibleResidual * deltaTime / dampTime);
            return initial * factor;
        }

        public static Vector3 Damp(Vector3 initial, Vector3 dampTime, float deltaTime)
        {
            if (deltaTime <= 0f)
                return Vector3.zero;
            if (dampTime.x == dampTime.y && dampTime.y == dampTime.z)
                return Damp(initial, dampTime.x, deltaTime);
            return new Vector3(
                Damp(initial.x, dampTime.x, deltaTime),
                Damp(initial.y, dampTime.y, deltaTime),
                Damp(initial.z, dampTime.z, deltaTime));
        }

        public static Vector3 Damp(Vector3 initial, float dampTime, float deltaTime)
        {
            if (deltaTime <= 0f)
                return Vector3.zero;
            if (dampTime < 0.0001f)
                return initial;
            float factor = 1f - Mathf.Exp(kLogNegligibleResidual * deltaTime / dampTime);
            return initial * factor;
        }
    }
}
