using System;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace UnityEngine.U2D.IK
{
    [MovedFrom("UnityEngine.Experimental.U2D.IK")]
    public static class CCD2D
    {
        public static bool Solve(
            Vector3 targetPosition,
            Vector3 forward,
            int solverLimit,
            float tolerance,
            float velocity,
            ref Vector3[] positions)
        {
            if (positions == null || positions.Length < 2)
                return false;

            int last = positions.Length - 1;
            if (tolerance < 0f) tolerance = 0f;
            float sqrTol = tolerance * tolerance;
            if (velocity < 0f) velocity = 0f;
            else if (velocity > 1f) velocity = 1f;

            if (forward.sqrMagnitude < 1e-10f)
                return false;

            for (int iter = 0; iter < solverLimit; iter++)
            {
                if ((targetPosition - positions[last]).sqrMagnitude <= sqrTol)
                    break;

                for (int i = last - 1; i >= 0; i--)
                {
                    Vector3 pivot = positions[i];
                    float degrees = Vector3.SignedAngle(positions[last] - pivot, targetPosition - pivot, forward);
                    Quaternion rotation = Quaternion.AngleAxis(degrees * velocity, forward);
                    for (int j = i + 1; j <= last; j++)
                        positions[j] = pivot + rotation * (positions[j] - pivot);
                }
            }

            return true;
        }
    }
}
