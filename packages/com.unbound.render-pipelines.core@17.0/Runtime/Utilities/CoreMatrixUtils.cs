// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

using System;
using UnityEngine;

namespace UnityEngine.Rendering
{
    public static partial class CoreMatrixUtils
    {
        public static void MatrixTimesTranslation(ref Matrix4x4 inOutMatrix, Vector3 translation)
        {
            inOutMatrix.m03 += inOutMatrix.m00 * translation.x + inOutMatrix.m01 * translation.y + inOutMatrix.m02 * translation.z;
            inOutMatrix.m13 += inOutMatrix.m10 * translation.x + inOutMatrix.m11 * translation.y + inOutMatrix.m12 * translation.z;
            inOutMatrix.m23 += inOutMatrix.m20 * translation.x + inOutMatrix.m21 * translation.y + inOutMatrix.m22 * translation.z;
            inOutMatrix.m33 += inOutMatrix.m30 * translation.x + inOutMatrix.m31 * translation.y + inOutMatrix.m32 * translation.z;
        }

        public static void TranslationTimesMatrix(ref Matrix4x4 inOutMatrix, Vector3 translation)
        {
            inOutMatrix.m00 += translation.x * inOutMatrix.m30;
            inOutMatrix.m01 += translation.x * inOutMatrix.m31;
            inOutMatrix.m02 += translation.x * inOutMatrix.m32;
            inOutMatrix.m03 += translation.x * inOutMatrix.m33;
            inOutMatrix.m10 += translation.y * inOutMatrix.m30;
            inOutMatrix.m11 += translation.y * inOutMatrix.m31;
            inOutMatrix.m12 += translation.y * inOutMatrix.m32;
            inOutMatrix.m13 += translation.y * inOutMatrix.m33;
            inOutMatrix.m20 += translation.z * inOutMatrix.m30;
            inOutMatrix.m21 += translation.z * inOutMatrix.m31;
            inOutMatrix.m22 += translation.z * inOutMatrix.m32;
            inOutMatrix.m23 += translation.z * inOutMatrix.m33;
        }

        public static Matrix4x4 MultiplyPerspectiveMatrix(Matrix4x4 perspective, Matrix4x4 rhs)
        {
            Matrix4x4 result = default;
            result.m00 = perspective.m00 * rhs.m00;
            result.m01 = perspective.m00 * rhs.m01;
            result.m02 = perspective.m00 * rhs.m02;
            result.m03 = perspective.m00 * rhs.m03;

            result.m10 = perspective.m11 * rhs.m10;
            result.m11 = perspective.m11 * rhs.m11;
            result.m12 = perspective.m11 * rhs.m12;
            result.m13 = perspective.m11 * rhs.m13;

            result.m20 = perspective.m22 * rhs.m20 + perspective.m23 * rhs.m30;
            result.m21 = perspective.m22 * rhs.m21 + perspective.m23 * rhs.m31;
            result.m22 = perspective.m22 * rhs.m22 + perspective.m23 * rhs.m32;
            result.m23 = perspective.m22 * rhs.m23 + perspective.m23 * rhs.m33;

            result.m30 = perspective.m32 * rhs.m20;
            result.m31 = perspective.m32 * rhs.m21;
            result.m32 = perspective.m32 * rhs.m22;
            result.m33 = perspective.m32 * rhs.m23;
            return result;
        }

        public static Matrix4x4 MultiplyOrthoMatrix(Matrix4x4 ortho, Matrix4x4 rhs, bool centered)
        {
            Matrix4x4 result = default;
            result.m00 = ortho.m00 * rhs.m00;
            result.m01 = ortho.m00 * rhs.m01;
            result.m02 = ortho.m00 * rhs.m02;
            result.m03 = ortho.m00 * rhs.m03;

            result.m10 = ortho.m11 * rhs.m10;
            result.m11 = ortho.m11 * rhs.m11;
            result.m12 = ortho.m11 * rhs.m12;
            result.m13 = ortho.m11 * rhs.m13;

            result.m20 = ortho.m22 * rhs.m20;
            result.m21 = ortho.m22 * rhs.m21;
            result.m22 = ortho.m22 * rhs.m22;
            result.m23 = ortho.m22 * rhs.m23 + ortho.m23;

            if (!centered)
            {
                result.m03 += ortho.m03;
                result.m13 += ortho.m13;
            }

            result.m30 = 0.0f;
            result.m31 = 0.0f;
            result.m32 = 0.0f;
            result.m33 = 1.0f;
            return result;
        }

        public static Matrix4x4 MultiplyProjectionMatrix(Matrix4x4 projMatrix, Matrix4x4 rhs, bool orthoCentered)
        {
            // Orthographic projection has m33 == 1 and m32 == 0; perspective has m33 == 0.
            // General fallback handles oblique/custom projections accurately.
            if (projMatrix.m33 == 1.0f && projMatrix.m30 == 0.0f && projMatrix.m31 == 0.0f && projMatrix.m32 == 0.0f &&
                projMatrix.m01 == 0.0f && projMatrix.m02 == 0.0f && projMatrix.m10 == 0.0f && projMatrix.m12 == 0.0f &&
                projMatrix.m20 == 0.0f && projMatrix.m21 == 0.0f)
            {
                return MultiplyOrthoMatrix(projMatrix, rhs, orthoCentered);
            }

            if (projMatrix.m33 == 0.0f && projMatrix.m30 == 0.0f && projMatrix.m31 == 0.0f &&
                projMatrix.m01 == 0.0f && projMatrix.m02 == 0.0f && projMatrix.m03 == 0.0f &&
                projMatrix.m10 == 0.0f && projMatrix.m12 == 0.0f && projMatrix.m13 == 0.0f &&
                projMatrix.m20 == 0.0f && projMatrix.m21 == 0.0f)
            {
                return MultiplyPerspectiveMatrix(projMatrix, rhs);
            }

            return projMatrix * rhs;
        }
    }
}
