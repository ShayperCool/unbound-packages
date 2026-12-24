// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

using System;
using UnityEngine;

namespace UnityEngine.Rendering
{
    public partial class HableCurve
    {
        public partial class Segment
        {
            public float offsetX;
            public float offsetY;
            public float scaleX;
            public float scaleY;
            public float lnA;
            public float B;

            public Segment() { }

            public float Eval(float x)
            {
                float x0 = (x - offsetX) * scaleX;
                float y0 = 0f;
                if (x0 > 0f)
                    y0 = Mathf.Exp(lnA + B * Mathf.Log(x0));
                return y0 * scaleY + offsetY;
            }
        }

        public partial class Uniforms
        {
            private readonly HableCurve parent;

            internal Uniforms(HableCurve parent)
            {
                this.parent = parent;
            }

            public Vector4 curve => new Vector4(parent.inverseWhitePoint, parent.x0, parent.x1, 0f);
            public Vector4 toeSegmentA => new Vector4(parent.segments[0].offsetX, parent.segments[0].offsetY, parent.segments[0].scaleX, parent.segments[0].scaleY);
            public Vector4 toeSegmentB => new Vector4(parent.segments[0].lnA, parent.segments[0].B, 0f, 0f);
            public Vector4 midSegmentA => new Vector4(parent.segments[1].offsetX, parent.segments[1].offsetY, parent.segments[1].scaleX, parent.segments[1].scaleY);
            public Vector4 midSegmentB => new Vector4(parent.segments[1].lnA, parent.segments[1].B, 0f, 0f);
            public Vector4 shoSegmentA => new Vector4(parent.segments[2].offsetX, parent.segments[2].offsetY, parent.segments[2].scaleX, parent.segments[2].scaleY);
            public Vector4 shoSegmentB => new Vector4(parent.segments[2].lnA, parent.segments[2].B, 0f, 0f);
        }

        public float whitePoint { get; private set; }
        public float inverseWhitePoint { get; private set; }
        public float x0 { get; private set; }
        public float x1 { get; private set; }

        public readonly Segment[] segments = new Segment[3];
        public readonly Uniforms uniforms;

        public HableCurve()
        {
            for (int i = 0; i < 3; i++)
                segments[i] = new Segment();
            uniforms = new Uniforms(this);
        }

        public float Eval(float x)
        {
            float normX = x * inverseWhitePoint;
            int index = (normX < x0) ? 0 : ((normX < x1) ? 1 : 2);
            return segments[index].Eval(normX);
        }

        public void Init(float toeStrength, float toeLength, float shoulderStrength, float shoulderLength, float shoulderAngle, float gamma)
        {
            // John Hable piecewise filmic curve construction
            float toeLen = Mathf.Pow(Mathf.Clamp01(toeLength), 2.2f);
            float toeStr = Mathf.Clamp01(toeStrength);
            float shoLen = Mathf.Clamp(shoulderLength, 1e-5f, 100f);
            float shoStr = Mathf.Max(0f, shoulderStrength);
            float shoAng = Mathf.Clamp01(shoulderAngle);

            float x0v = toeLen * 0.5f;
            float y0v = (1f - toeStr) * x0v;
            float remainingY = 1f - y0v;
            float initialW = x0v + remainingY;
            float y1Offset = (1f - shoLen) * remainingY;
            float x1v = x0v + y1Offset;
            float y1v = y0v + y1Offset;
            float extraW = Mathf.Pow(2f, shoStr) - 1f;
            float W = initialW + extraW;

            whitePoint = Mathf.Max(W, 1e-5f);
            inverseWhitePoint = 1f / whitePoint;

            float nx0 = x0v * inverseWhitePoint;
            float ny0 = y0v;
            float nx1 = x1v * inverseWhitePoint;
            float ny1 = y1v;
            float overshootX = (W * 2f) * shoAng * shoStr * inverseWhitePoint;
            float overshootY = 0.5f * shoAng * shoStr;

            x0 = nx0;
            x1 = nx1;

            // Mid segment (linear)
            float m = (nx1 > nx0) ? (ny1 - ny0) / (nx1 - nx0) : 1f;
            float b = ny0 - m * nx0;
            segments[1].offsetX = -(b / Mathf.Max(m, 1e-5f));
            segments[1].offsetY = 0f;
            segments[1].scaleX = 1f;
            segments[1].scaleY = 1f;
            segments[1].lnA = Mathf.Log(Mathf.Max(m, 1e-5f));
            segments[1].B = 1f;

            // Toe segment
            SolveAB(out float toeLnA, out float toeB, nx0, ny0, m);
            segments[0].offsetX = 0f;
            segments[0].offsetY = 0f;
            segments[0].scaleX = 1f;
            segments[0].scaleY = 1f;
            segments[0].lnA = toeLnA;
            segments[0].B = toeB;

            // Shoulder segment (flipped toe)
            float shoX0 = (1f + overshootX) - nx1;
            float shoY0 = (1f + overshootY) - ny1;
            SolveAB(out float shoLnA, out float shoB, shoX0, shoY0, m);
            segments[2].offsetX = 1f + overshootX;
            segments[2].offsetY = 1f + overshootY;
            segments[2].scaleX = -1f;
            segments[2].scaleY = -1f;
            segments[2].lnA = shoLnA;
            segments[2].B = shoB;

            // Apply gamma scale if non-unit
            if (Mathf.Abs(gamma - 1f) > 1e-5f)
            {
                float invG = 1f / Mathf.Max(gamma, 1e-5f);
                for (int i = 0; i < 3; i++)
                    segments[i].B *= invG;
            }
        }

        private static void SolveAB(out float lnA, out float B, float x0, float y0, float m)
        {
            if (x0 <= 1e-5f || y0 <= 1e-5f)
            {
                lnA = 0f;
                B = 1f;
                return;
            }
            B = (m * x0) / y0;
            lnA = Mathf.Log(y0) - B * Mathf.Log(x0);
        }
    }
}
