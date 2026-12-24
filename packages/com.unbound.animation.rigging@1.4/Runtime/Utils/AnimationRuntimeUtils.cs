using Unity.Collections;

namespace UnityEngine.Animations.Rigging
{
    public static class AnimationRuntimeUtils
    {
        private const float k_SqrEpsilon = 1e-8f;

        public static void SolveTwoBoneIK(
            AnimationStream stream,
            ReadWriteTransformHandle root,
            ReadWriteTransformHandle mid,
            ReadWriteTransformHandle tip,
            ReadOnlyTransformHandle target,
            ReadOnlyTransformHandle hint,
            float posWeight,
            float rotWeight,
            float hintWeight,
            AffineTransform targetOffset)
        {
            Vector3 aPosition = root.GetPosition(stream);
            Vector3 bPosition = mid.GetPosition(stream);
            Vector3 cPosition = tip.GetPosition(stream);
            Vector3 targetPos = target.GetPosition(stream);
            Quaternion targetRot = target.GetRotation(stream);

            Vector3 tPosition = Vector3.Lerp(cPosition, targetPos + targetOffset.translation, posWeight);
            Quaternion tRotation = Quaternion.Lerp(tip.GetRotation(stream), targetRot * targetOffset.rotation, rotWeight);
            bool hasHint = hint.IsValid(stream) && hintWeight > 0f;

            Vector3 ab = bPosition - aPosition;
            Vector3 bc = cPosition - bPosition;
            Vector3 ac = cPosition - aPosition;
            Vector3 at = tPosition - aPosition;

            float abLen = ab.magnitude;
            float bcLen = bc.magnitude;
            float acLen = ac.magnitude;
            float atLen = at.magnitude;

            float oldAbcAngle = TriangleAngle(acLen, abLen, bcLen);
            float newAbcAngle = TriangleAngle(atLen, abLen, bcLen);

            Vector3 axis = Vector3.Cross(ab, bc);
            if (axis.sqrMagnitude < k_SqrEpsilon)
            {
                axis = hasHint ? Vector3.Cross(hint.GetPosition(stream) - aPosition, bc) : Vector3.zero;
                if (axis.sqrMagnitude < k_SqrEpsilon)
                    axis = Vector3.Cross(at, bc);
                if (axis.sqrMagnitude < k_SqrEpsilon)
                    axis = Vector3.up;
            }
            axis = axis.normalized;

            float a = 0.5f * (oldAbcAngle - newAbcAngle);
            float sin = Mathf.Sin(a);
            float cos = Mathf.Cos(a);
            Quaternion deltaR = new Quaternion(axis.x * sin, axis.y * sin, axis.z * sin, cos);
            mid.SetRotation(stream, deltaR * mid.GetRotation(stream));

            cPosition = tip.GetPosition(stream);
            ac = cPosition - aPosition;
            if (ac.sqrMagnitude > k_SqrEpsilon && at.sqrMagnitude > k_SqrEpsilon)
            {
                root.SetRotation(stream, QuaternionExt.FromToRotation(ac, at) * root.GetRotation(stream));
            }

            if (hasHint)
            {
                bPosition = mid.GetPosition(stream);
                cPosition = tip.GetPosition(stream);
                ab = bPosition - aPosition;
                ac = cPosition - aPosition;
                float acSqrMag = ac.sqrMagnitude;
                if (acSqrMag > 0f)
                {
                    Vector3 acNorm = ac / Mathf.Sqrt(acSqrMag);
                    Vector3 ah = hint.GetPosition(stream) - aPosition;
                    Vector3 abProj = ab - acNorm * Vector3.Dot(ab, acNorm);
                    Vector3 ahProj = ah - acNorm * Vector3.Dot(ah, acNorm);

                    float maxReach = abLen + bcLen;
                    if (abProj.sqrMagnitude > (maxReach * maxReach * 0.001f) && ahProj.sqrMagnitude > 0f)
                    {
                        Quaternion hintR = QuaternionExt.FromToRotation(abProj, ahProj);
                        hintR.x *= hintWeight;
                        hintR.y *= hintWeight;
                        hintR.z *= hintWeight;
                        hintR = QuaternionExt.NormalizeSafe(hintR);
                        root.SetRotation(stream, hintR * root.GetRotation(stream));
                    }
                }
            }

            tip.SetRotation(stream, tRotation);
        }

        public static void InverseSolveTwoBoneIK(
            AnimationStream stream,
            ReadOnlyTransformHandle root,
            ReadOnlyTransformHandle mid,
            ReadOnlyTransformHandle tip,
            ReadWriteTransformHandle target,
            ReadWriteTransformHandle hint,
            float posWeight,
            float rotWeight,
            float hintWeight,
            AffineTransform targetOffset)
        {
            Vector3 rootPosition = root.GetPosition(stream);
            Vector3 midPosition = mid.GetPosition(stream);
            tip.GetGlobalTR(stream, out Vector3 tipPosition, out Quaternion tipRotation);
            target.GetGlobalTR(stream, out Vector3 targetPosition, out Quaternion targetRotation);

            bool isHintValid = hint.IsValid(stream);
            Vector3 hintPosition = isHintValid ? hint.GetPosition(stream) : Vector3.zero;

            InverseSolveTwoBoneIK(
                rootPosition, midPosition, tipPosition, tipRotation,
                ref targetPosition, ref targetRotation, ref hintPosition,
                isHintValid, posWeight, rotWeight, hintWeight, targetOffset);

            target.SetGlobalTR(stream, targetPosition, targetRotation);
            if (isHintValid)
                hint.SetPosition(stream, hintPosition);
        }

        public static void InverseSolveTwoBoneIK(
            Vector3 rootPosition,
            Vector3 midPosition,
            Vector3 tipPosition,
            Quaternion tipRotation,
            ref Vector3 targetPosition,
            ref Quaternion targetRotation,
            ref Vector3 hintPosition,
            bool isHintValid,
            float posWeight,
            float rotWeight,
            float hintWeight,
            AffineTransform targetOffset)
        {
            targetPosition = posWeight > 0f ? tipPosition + targetOffset.translation : targetPosition;
            targetRotation = rotWeight > 0f ? tipRotation * targetOffset.rotation : targetRotation;

            if (isHintValid && hintWeight > 0f)
            {
                Vector3 ab = midPosition - rootPosition;
                Vector3 bc = tipPosition - midPosition;
                Vector3 ac = tipPosition - rootPosition;

                float acSqrLen = ac.sqrMagnitude;
                Vector3 proj = acSqrLen > k_SqrEpsilon
                    ? rootPosition + (Vector3.Dot(ab, ac) / acSqrLen) * ac
                    : rootPosition;

                Vector3 poleVec = midPosition - proj;
                float poleLen = poleVec.magnitude;
                Vector3 poleDir = poleLen > 0f ? poleVec / poleLen : Vector3.zero;
                hintPosition = proj + poleDir * (ab.magnitude + bc.magnitude);
            }
        }

        private static float TriangleAngle(float aLen, float aLen1, float aLen2)
        {
            float denom = 2f * aLen1 * aLen2;
            if (denom <= k_SqrEpsilon)
                return 0f;

            float c = Mathf.Clamp((aLen1 * aLen1 + aLen2 * aLen2 - aLen * aLen) / denom, -1f, 1f);
            return Mathf.Acos(c);
        }

        public static bool SolveFABRIK(
            ref NativeArray<Vector3> linkPositions,
            ref NativeArray<float> linkLengths,
            Vector3 target,
            float tolerance,
            float maxReach,
            int maxIterations)
        {
            int count = linkPositions.Length;
            if (count < 2)
                return false;

            int tipIndex = count - 1;
            Vector3 rootPos = linkPositions[0];
            float rootToTargetSqr = SqrDistance(rootPos, target);

            if (rootToTargetSqr > maxReach * maxReach)
            {
                Vector3 dir = (target - rootPos).normalized;
                for (int i = 1; i < count; i++)
                    linkPositions[i] = linkPositions[i - 1] + dir * linkLengths[i - 1];
                return true;
            }

            float sqrTolerance = tolerance * tolerance;
            float tipToTargetSqr = SqrDistance(linkPositions[tipIndex], target);
            if (tipToTargetSqr <= sqrTolerance)
                return false;

            int iter = 0;
            while (tipToTargetSqr > sqrTolerance && iter < maxIterations)
            {
                // Forward reaching (tip to root)
                linkPositions[tipIndex] = target;
                for (int i = tipIndex - 1; i >= 0; i--)
                {
                    Vector3 dir = (linkPositions[i] - linkPositions[i + 1]).normalized;
                    linkPositions[i] = linkPositions[i + 1] + dir * linkLengths[i];
                }

                // Backward reaching (root to tip)
                linkPositions[0] = rootPos;
                for (int i = 1; i < count; i++)
                {
                    Vector3 dir = (linkPositions[i] - linkPositions[i - 1]).normalized;
                    linkPositions[i] = linkPositions[i - 1] + dir * linkLengths[i - 1];
                }

                tipToTargetSqr = SqrDistance(linkPositions[tipIndex], target);
                iter++;
            }

            return true;
        }

        public static float SqrDistance(Vector3 lhs, Vector3 rhs)
        {
            return (rhs - lhs).sqrMagnitude;
        }

        public static float Square(float value)
        {
            return value * value;
        }

        public static Vector3 Lerp(Vector3 a, Vector3 b, Vector3 t)
        {
            return Vector3.Scale(a, Vector3.one - t) + Vector3.Scale(b, t);
        }

        public static float Select(float a, float b, float c)
        {
            return c > 0f ? b : a;
        }

        public static Vector3 Select(Vector3 a, Vector3 b, Vector3 c)
        {
            return new Vector3(
                Select(a.x, b.x, c.x),
                Select(a.y, b.y, c.y),
                Select(a.z, b.z, c.z));
        }

        public static Vector3 ProjectOnPlane(Vector3 vector, Vector3 planeNormal)
        {
            float sqrMag = Vector3.Dot(planeNormal, planeNormal);
            if (sqrMag <= 0f)
                return vector;
            return vector - planeNormal * (Vector3.Dot(vector, planeNormal) / sqrMag);
        }

        public static float Sum(NativeArray<float> floatBuffer)
        {
            int count = floatBuffer.Length;
            float sum = 0f;
            for (int i = 0; i < count; i++)
                sum += floatBuffer[i];
            return sum;
        }

        public static void PassThrough(AnimationStream stream, ReadWriteTransformHandle handle)
        {
            handle.GetLocalTRS(stream, out Vector3 position, out Quaternion rotation, out Vector3 scale);
            handle.SetLocalTRS(stream, position, rotation, scale, false);
        }
    }
}
