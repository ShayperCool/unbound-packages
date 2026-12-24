using System;

namespace UnityEngine.Rendering.PostProcessing
{
    public class HableCurve
    {
        class Segment
        {
            public float offsetX;
            public float offsetY;
            public float scaleX;
            public float scaleY;
            public float lnA;
            public float B;

            public float Eval(float x)
            {
                float x0 = (x - offsetX) * scaleX;
                float y0 = 0f;
                if (x0 > 0f)
                    y0 = Mathf.Exp(lnA + B * Mathf.Log(x0));
                return y0 * scaleY + offsetY;
            }
        }

        public class Uniforms
        {
            readonly HableCurve parent;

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

        float x0;
        float x1;
        readonly Segment[] segments = new Segment[3];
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
            int index = normX < x0 ? 0 : (normX < x1 ? 1 : 2);
            return segments[index].Eval(normX);
        }

        public void Init(float toeStrength, float toeLength, float shoulderStrength, float shoulderLength, float shoulderAngle, float gamma)
        {
            toeLength = Mathf.Pow(Mathf.Clamp01(toeLength), 2.2f);
            toeStrength = Mathf.Clamp01(toeStrength);
            shoulderAngle = Mathf.Clamp01(shoulderAngle);
            shoulderStrength = Mathf.Clamp(shoulderStrength, 1e-5f, 1f - 1e-5f);
            shoulderLength = Mathf.Max(0f, shoulderLength);
            gamma = Mathf.Max(1e-5f, gamma);

            float lx0 = toeLength * 0.5f;
            float ly0 = (1f - toeStrength) * lx0;
            float remainingY = 1f - ly0;
            float initialW = lx0 + remainingY;
            float y1Offset = (1f - shoulderStrength) * remainingY;
            float lx1 = lx0 + y1Offset;
            float ly1 = ly0 + y1Offset;
            float extraW = RuntimeUtilities.Exp2(shoulderLength) - 1f;
            float W = initialW + extraW;

            whitePoint = W;
            inverseWhitePoint = 1f / W;

            float overshootX = (W * 2f) * shoulderAngle * shoulderStrength;
            float overshootY = 0.5f * shoulderAngle * shoulderStrength;

            float invW = 1f / W;
            float nx0 = lx0 * invW;
            float nx1 = lx1 * invW;
            float novershootX = overshootX * invW;

            x0 = nx0;
            x1 = nx1;

            AsSlopeIntercept(out float m, out float b, nx0, nx1, ly0, ly1);
            float y0g = Mathf.Pow(m * nx0 + b, gamma);
            float y1g = Mathf.Pow(m * nx1 + b, gamma);

            float m0 = EvalDerivativeLinearGamma(m, b, gamma, nx0);
            float m1 = EvalDerivativeLinearGamma(m, b, gamma, nx1);

            // Toe segment [0, x0]
            var toe = segments[0];
            toe.offsetX = 0f;
            toe.offsetY = 0f;
            toe.scaleX = 1f;
            toe.scaleY = 1f;
            SolveAB(out toe.lnA, out toe.B, nx0, y0g, m0);

            // Mid segment [x0, x1]
            var mid = segments[1];
            mid.offsetX = -b / m;
            mid.offsetY = 0f;
            mid.scaleX = 1f;
            mid.scaleY = 1f;
            mid.lnA = gamma * Mathf.Log(m);
            mid.B = gamma;

            // Shoulder segment [x1, 1 + overshoot]
            var sho = segments[2];
            float shoOx = 1f + novershootX;
            float shoOy = 1f + overshootY;
            sho.offsetX = shoOx;
            sho.offsetY = shoOy;
            sho.scaleX = -1f;
            sho.scaleY = -1f;
            SolveAB(out sho.lnA, out sho.B, shoOx - nx1, shoOy - y1g, m1);

            // Normalize so Eval(whitePoint) == 1.0
            float scale = segments[2].Eval(1f);
            float invScale = scale > 0f ? 1f / scale : 1f;
            for (int i = 0; i < 3; i++)
            {
                segments[i].offsetY *= invScale;
                segments[i].scaleY *= invScale;
            }
        }

        static void SolveAB(out float lnA, out float B, float x0, float y0, float m)
        {
            B = (m * x0) / Mathf.Max(y0, 1e-6f);
            lnA = Mathf.Log(Mathf.Max(y0, 1e-6f)) - B * Mathf.Log(Mathf.Max(x0, 1e-6f));
        }

        static void AsSlopeIntercept(out float m, out float b, float x0, float x1, float y0, float y1)
        {
            float dy = y1 - y0;
            float dx = x1 - x0;
            m = dx == 0f ? 1f : dy / dx;
            b = y0 - x0 * m;
        }

        static float EvalDerivativeLinearGamma(float m, float b, float g, float x)
        {
            return g * m * Mathf.Pow(Mathf.Max(m * x + b, 1e-6f), g - 1f);
        }
    }
}
