using System;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.U2D.Common.UTess;
#if ENABLE_SPRITESHAPE_BURST
using Unity.Burst;
#endif

namespace UnityEngine.U2D
{
    internal enum SpriteShapeGeneratorResult
    {
        ErrorDefaultQuadCreated = -5,
        ErrorNativeDataOverflow = -4,
        ErrorSpritesWrongBorder = -3,
        ErrorSpritesTightPacked = -2,
        ErrorVertexLimitReached = -1,
        Success = 0
    }

    internal struct SpriteShapeGeneratorStats
    {
        public SpriteShapeGeneratorResult status;
    }

    internal struct AngleRangeData
    {
        public float start;
        public float end;
        public int order;
        public int spriteStart;
        public int spriteCount;
    }

    internal struct SpriteMetaInfo
    {
        public float4 uvRect;      // uMin, vMin, uMax, vMax
        public float4 border;      // left, bottom, right, top (pixels)
        public float2 rectSize;    // width, height (pixels)
        public float2 pivotNorm;   // pivot / rectSize in [0, 1]
        public float pixelsPerUnit;
        public byte flags;         // bit 0: valid, bit 1: tightPacked, bit 2: badBorder

        public bool isValid => (flags & 1) != 0;
        public bool isTightPacked => (flags & 2) != 0;
        public bool hasBadBorder => (flags & 4) != 0;
    }

#if ENABLE_SPRITESHAPE_BURST
    [BurstCompile]
#endif
    internal struct SpriteShapeGenerator : IJob
    {
        private const int k_MaxVertices = 65536;
        private const float k_Epsilon = 1e-5f;

        // Inputs
        [ReadOnly] public NativeArray<ShapeControlPoint> m_ControlPoints;
        [ReadOnly] public NativeArray<SpriteShapeMetaData> m_MetaData;
        [ReadOnly] public NativeArray<int> m_CornerModes;
        [ReadOnly] public NativeArray<AngleRangeData> m_AngleRanges;
        [ReadOnly] public NativeArray<int> m_AngleRangeSprites;
        [ReadOnly] public NativeArray<SpriteMetaInfo> m_SpriteInfos;
        [ReadOnly] public NativeArray<int> m_CornerSpriteIndices; // length 8, -1 if none

        public float4x4 m_Transform;
        public float2 m_FillTexSize;
        public float m_FillPixelsPerUnit;
        public float m_StretchTiling;
        public float m_AngleThreshold;
        public float m_BorderPivot;
        public int m_SplineDetail;
        public int m_ColliderDetail;
        public float m_ColliderOffset;
        public int m_ShadowDetail;
        public float m_ShadowOffset;
        public int m_EdgeSpriteCount;
        public byte m_Flags;
        // m_Flags bits:
        // 0: carpet (!isOpenEnded)
        // 1: smartSprite
        // 2: adaptiveUV
        // 3: spriteBorders
        // 4: stretchUV
        // 5: worldSpaceUV
        // 6: enableTangents
        // 7: useUTess2D
        public byte m_ExtraFlags;
        // m_ExtraFlags bits:
        // 0: hasFillTexture
        // 1: useFallbackTess
        // 2: needCollider
        // 3: needShadow

        // Outputs (owned by SpriteShapeRenderer or SpriteShapeController)
        public NativeArray<ushort> m_IndexArray;
        public NativeSlice<Vector3> m_PosArray;
        public NativeSlice<Vector2> m_Uv0Array;
        public NativeSlice<Vector4> m_TanArray;
        public NativeArray<SpriteShapeSegment> m_GeomArray;
        public NativeArray<Bounds> m_Bounds;
        public NativeArray<float2> m_ColliderData;
        public NativeArray<float2> m_ShadowData;
        public NativeArray<SpriteShapeGeneratorStats> m_Stats;

        private bool IsCarpet => (m_Flags & 1) != 0;
        private bool IsSmartSprite => (m_Flags & 2) != 0;
        private bool IsAdaptiveUV => (m_Flags & 4) != 0;
        private bool UseSpriteBorders => (m_Flags & 8) != 0;
        private bool IsStretchUV => (m_Flags & 16) != 0;
        private bool IsWorldSpaceUV => (m_Flags & 32) != 0;
        private bool EnableTangents => (m_Flags & 64) != 0;
        private bool UseUTess2D => (m_Flags & 128) != 0;
        private bool HasFillTexture => (m_ExtraFlags & 1) != 0;
        private bool UseFallbackTess => (m_ExtraFlags & 2) != 0;
        private bool NeedCollider => (m_ExtraFlags & 4) != 0;
        private bool NeedShadow => (m_ExtraFlags & 8) != 0;

        public void Execute()
        {
            var stats = new SpriteShapeGeneratorStats { status = SpriteShapeGeneratorResult.Success };
            int cpCount = m_ControlPoints.Length;

            // Zero all segments upfront so unused trailing segments are clean
            var emptySeg = default(SpriteShapeSegment);
            for (int i = 0; i < m_GeomArray.Length; i++)
                m_GeomArray[i] = emptySeg;

            if (cpCount < 2 || m_GeomArray.Length == 0)
            {
                if (m_Bounds.IsCreated && m_Bounds.Length > 0)
                    m_Bounds[0] = new Bounds(Vector3.zero, Vector3.zero);
                WriteEmptyContour(m_ColliderData);
                WriteEmptyContour(m_ShadowData);
                if (m_Stats.IsCreated && m_Stats.Length > 0)
                    m_Stats[0] = stats;
                return;
            }

            bool isClosed = IsCarpet && cpCount >= 3;
            int segCount = isClosed ? cpCount : cpCount - 1;
            int splineDetail = math.max(2, m_SplineDetail);

            var segSprites = new NativeArray<int>(segCount, Allocator.Temp);
            var cornerKinds = new NativeArray<byte>(cpCount, Allocator.Temp);
            var cornerSprites = new NativeArray<int>(cpCount, Allocator.Temp);
            var cornerTypes = new NativeArray<byte>(cpCount, Allocator.Temp);
            var cornerIsInner = new NativeArray<byte>(cpCount, Allocator.Temp);

            try
            {
                // 1. Resolve AngleRange -> edge sprite for each spline segment
                ResolveSegmentSprites(cpCount, segCount, segSprites);

                // 2. Classify corners at each control point
                ClassifyCorners(cpCount, isClosed, segSprites, cornerKinds, cornerSprites, cornerTypes, cornerIsInner);

                int vertCursor = 0;
                int indexCursor = 0;
                int maxVerts = math.min(m_PosArray.Length, k_MaxVertices);
                int maxIndices = m_IndexArray.Length;
                int geomCursor = 1; // Segment 0 is reserved for Fill

                float2 minB = new float2(float.PositiveInfinity, float.PositiveInfinity);
                float2 maxB = new float2(float.NegativeInfinity, float.NegativeInfinity);

                for (int i = 0; i < cpCount; i++)
                {
                    float2 p = new float2(m_ControlPoints[i].position.x, m_ControlPoints[i].position.y);
                    minB = math.min(minB, p);
                    maxB = math.max(maxB, p);
                }

                // 3. Fill tessellation (closed shapes with fill texture)
                int fillVertCount = 0;
                if (isClosed && HasFillTexture)
                {
                    GenerateFill(
                        cpCount,
                        splineDetail,
                        segSprites,
                        ref vertCursor,
                        ref indexCursor,
                        maxVerts,
                        maxIndices,
                        ref minB,
                        ref maxB,
                        ref stats,
                        out fillVertCount);
                }

                // 4. Edge strips: merge contiguous control-point runs sharing the same sprite
                //    (breaking only on sprite change, Automatic corner quads, or open spline ends)
                GenerateMergedEdgeRuns(
                    cpCount,
                    segCount,
                    isClosed,
                    splineDetail,
                    segSprites,
                    cornerKinds,
                    cornerIsInner,
                    ref vertCursor,
                    ref indexCursor,
                    maxVerts,
                    maxIndices,
                    ref geomCursor,
                    ref minB,
                    ref maxB,
                    ref stats);

                // 5. Corner quads (Corner.Automatic with assigned corner sprite)
                for (int i = 0; i < cpCount; i++)
                {
                    if (cornerKinds[i] != 1)
                        continue;

                    int cSprite = cornerSprites[i];
                    if (cSprite < 0 || cSprite >= m_SpriteInfos.Length)
                        continue;

                    var sp = m_SpriteInfos[cSprite];
                    if (!sp.isValid)
                        continue;

                    if (geomCursor >= m_GeomArray.Length)
                        break;

                    GenerateCornerQuad(
                        i,
                        cpCount,
                        cSprite,
                        in sp,
                        (CornerType)cornerTypes[i],
                        segSprites,
                        cornerIsInner[i] != 0,
                        ref vertCursor,
                        ref indexCursor,
                        maxVerts,
                        maxIndices,
                        ref geomCursor,
                        ref minB,
                        ref maxB,
                        ref stats);
                }

                // 6. Finalize bounds and StretchUV (if enabled)
                if (!math.all(math.isfinite(minB)) || !math.all(math.isfinite(maxB)))
                {
                    minB = float2.zero;
                    maxB = float2.zero;
                }

                float2 center2 = 0.5f * (minB + maxB);
                float2 size2 = maxB - minB;
                var finalBounds = new Bounds(
                    new Vector3(center2.x, center2.y, 0f),
                    new Vector3(size2.x, size2.y, 0f));

                if (m_Bounds.IsCreated && m_Bounds.Length > 0)
                    m_Bounds[0] = finalBounds;

                if (IsStretchUV && fillVertCount > 0)
                {
                    float invW = size2.x > k_Epsilon ? (m_StretchTiling / size2.x) : 0f;
                    float invH = size2.y > k_Epsilon ? (m_StretchTiling / size2.y) : 0f;
                    for (int v = 0; v < fillVertCount; v++)
                    {
                        Vector3 p = m_PosArray[v];
                        m_Uv0Array[v] = new Vector2((p.x - minB.x) * invW, (p.y - minB.y) * invH);
                    }
                }

                // 7. Collider & shadow contours
                if (NeedCollider && m_ColliderData.IsCreated && m_ColliderData.Length >= 2)
                {
                    GenerateOffsetContour(cpCount, isClosed, math.max(2, m_ColliderDetail), m_ColliderOffset, segSprites, m_ColliderData);
                }
                else
                {
                    WriteEmptyContour(m_ColliderData);
                }

                if (NeedShadow && m_ShadowData.IsCreated && m_ShadowData.Length >= 2)
                {
                    GenerateOffsetContour(cpCount, isClosed, math.max(2, m_ShadowDetail), m_ShadowOffset, segSprites, m_ShadowData);
                }
                else
                {
                    WriteEmptyContour(m_ShadowData);
                }

                if (m_Stats.IsCreated && m_Stats.Length > 0)
                    m_Stats[0] = stats;
            }
            finally
            {
                segSprites.Dispose();
                cornerKinds.Dispose();
                cornerSprites.Dispose();
                cornerTypes.Dispose();
                cornerIsInner.Dispose();
            }
        }

        private static void WriteEmptyContour(NativeArray<float2> dst)
        {
            if (!dst.IsCreated || dst.Length < 2)
                return;
            dst[0] = float2.zero;
            dst[1] = float2.zero;
        }

        private static float SlopeAngle2D(float2 start, float2 end)
        {
            float2 d = start - end;
            float lenSq = math.lengthsq(d);
            if (lenSq < 1e-12f)
                return 0f;
            float2 dir = d * math.rsqrt(lenSq);
            float dot = math.clamp(dir.y, -1f, 1f);
            float angle = math.degrees(math.acos(dot));
            if (angle == 0f)
                return 0f;
            return dir.x > 0f ? angle : -angle;
        }

        private static float Repeat360(float value)
        {
            float r = value - math.floor(value / 360f) * 360f;
            return r < 0f ? r + 360f : r;
        }

        private static float2 EvalBezier2D(float2 p0, float2 p1, float2 p2, float2 p3, float t)
        {
            float s = 1f - t;
            float s2 = s * s;
            float t2 = t * t;
            return (s2 * s) * p0 + (3f * s2 * t) * p1 + (3f * s * t2) * p2 + (t2 * t) * p3;
        }

        private static float2 LeftPerpNormalized(float2 v)
        {
            float lenSq = math.lengthsq(v);
            if (lenSq < 1e-12f)
                return new float2(0f, 1f);
            float inv = math.rsqrt(lenSq);
            return new float2(-v.y * inv, v.x * inv);
        }

        private static bool LineIntersect2D(float2 p1, float2 d1, float2 p2, float2 d2, out float2 intersection)
        {
            float denom = d1.x * d2.y - d1.y * d2.x;
            if (math.abs(denom) < 1e-6f)
            {
                intersection = 0.5f * (p1 + p2);
                return false;
            }
            float2 diff = p2 - p1;
            float t = (diff.x * d2.y - diff.y * d2.x) / denom;
            intersection = p1 + d1 * t;
            return true;
        }

        private void ResolveSegmentSprites(int cpCount, int segCount, NativeArray<int> segSprites)
        {
            int rangeCount = m_AngleRanges.Length;
            for (int s = 0; s < segCount; s++)
            {
                segSprites[s] = -1;
                if (rangeCount == 0)
                    continue;

                int i0 = s;
                int i1 = (s + 1) % cpCount;
                float2 p0 = new float2(m_ControlPoints[i0].position.x, m_ControlPoints[i0].position.y);
                float2 p1 = new float2(m_ControlPoints[i1].position.x, m_ControlPoints[i1].position.y);
                float angle = SlopeAngle2D(p1, p0);

                // m_AngleRanges is sorted ascending by order; iterate high-to-low so higher order wins ties
                for (int r = rangeCount - 1; r >= 0; r--)
                {
                    var range = m_AngleRanges[r];
                    if (range.spriteCount <= 0)
                        continue;

                    float rStart = range.start;
                    float rEnd = range.end;
                    if (rStart > rEnd)
                    {
                        float tmp = rStart;
                        rStart = rEnd;
                        rEnd = tmp;
                    }

                    float span = rEnd - rStart;
                    // Outward-normal compass convention: +90 degree shift from edge travel direction
                    float shiftedStart = rStart + 90f;
                    float diff = Repeat360(angle - shiftedStart);
                    if (span >= 360f || diff <= span + 1e-4f)
                    {
                        int localSp = (int)m_MetaData[i0].spriteIndex;
                        if (localSp < 0 || localSp >= range.spriteCount)
                            localSp = 0;
                        segSprites[s] = m_AngleRangeSprites[range.spriteStart + localSp];
                        break;
                    }
                }
            }
        }

        private void ClassifyCorners(
            int cpCount,
            bool isClosed,
            NativeArray<int> segSprites,
            NativeArray<byte> cornerKinds,
            NativeArray<int> cornerSprites,
            NativeArray<byte> cornerTypes,
            NativeArray<byte> cornerIsInner)
        {
            for (int i = 0; i < cpCount; i++)
            {
                cornerKinds[i] = 0;
                cornerSprites[i] = -1;
                cornerTypes[i] = 0;
                cornerIsInner[i] = 0;

                if (!isClosed && (i == 0 || i == cpCount - 1))
                    continue;

                int cornerMode = m_CornerModes[i];
                if (cornerMode == (int)Corner.Disable)
                    continue;

                int prev = (i - 1 + cpCount) % cpCount;
                int next = (i + 1) % cpCount;

                int sIn = segSprites[prev];
                int sOut = segSprites[i];
                if (sIn < 0 || sOut < 0 || sIn >= m_SpriteInfos.Length || sOut >= m_SpriteInfos.Length)
                    continue;

                if (m_ControlPoints[prev].mode != 0 || m_ControlPoints[i].mode != 0 || m_ControlPoints[next].mode != 0)
                    continue;

                float hPrev = m_MetaData[prev].height;
                float hCurr = m_MetaData[i].height;
                float hNext = m_MetaData[next].height;
                if (math.abs(hPrev - hCurr) > 1e-4f || math.abs(hCurr - hNext) > 1e-4f)
                    continue;

                if (math.abs(m_SpriteInfos[sIn].pivotNorm.y - m_SpriteInfos[sOut].pivotNorm.y) > 1e-4f)
                    continue;

                float2 pPrev = new float2(m_ControlPoints[prev].position.x, m_ControlPoints[prev].position.y);
                float2 pCurr = new float2(m_ControlPoints[i].position.x, m_ControlPoints[i].position.y);
                float2 pNext = new float2(m_ControlPoints[next].position.x, m_ControlPoints[next].position.y);

                float2 dIn = pCurr - pPrev;
                float2 dOut = pNext - pCurr;
                float lenInSq = math.lengthsq(dIn);
                float lenOutSq = math.lengthsq(dOut);
                if (lenInSq < 1e-8f || lenOutSq < 1e-8f)
                    continue;

                float2 dirIn = dIn * math.rsqrt(lenInSq);
                float2 dirOut = dOut * math.rsqrt(lenOutSq);
                float cross = dirIn.x * dirOut.y - dirIn.y * dirOut.x;
                float dot = math.clamp(math.dot(dirIn, dirOut), -1f, 1f);
                float signedTurn = math.degrees(math.atan2(cross, dot));
                float absTurn = math.abs(signedTurn);

                bool angleOk = m_AngleThreshold >= 89.99f ||
                               (absTurn >= (90f - m_AngleThreshold) && absTurn <= (90f + m_AngleThreshold));
                if (!angleOk)
                    continue;

                bool isInner = signedTurn > 0f;
                cornerIsInner[i] = isInner ? (byte)1 : (byte)0;

                if (cornerMode == (int)Corner.Stretched || IsSmartSprite)
                {
                    cornerKinds[i] = 2; // Stretched miter
                    continue;
                }

                // Corner.Automatic: 8-way classification from incoming SlopeAngle + inner/outer turn sign
                float inAngle = SlopeAngle2D(pCurr, pPrev);
                CornerType ct;
                if (inAngle > -35f && inAngle < 35f)
                    ct = isInner ? CornerType.InnerTopRight : CornerType.OuterTopLeft;
                else if (inAngle >= 35f && inAngle <= 135f)
                    ct = isInner ? CornerType.InnerBottomRight : CornerType.OuterTopRight;
                else if (inAngle < -35f && inAngle > -135f)
                    ct = isInner ? CornerType.InnerTopLeft : CornerType.OuterBottomLeft;
                else
                    ct = isInner ? CornerType.InnerBottomLeft : CornerType.OuterBottomRight;

                int ctIdx = (int)ct;
                if (m_CornerSpriteIndices.IsCreated && ctIdx >= 0 && ctIdx < m_CornerSpriteIndices.Length)
                {
                    int cSp = m_CornerSpriteIndices[ctIdx];
                    if (cSp >= 0 && cSp < m_SpriteInfos.Length && m_SpriteInfos[cSp].isValid)
                    {
                        cornerKinds[i] = 1; // Automatic corner quad
                        cornerSprites[i] = cSp;
                        cornerTypes[i] = (byte)ctIdx;
                    }
                }
            }
        }

        private void GenerateFill(
            int cpCount,
            int splineDetail,
            NativeArray<int> segSprites,
            ref int vertCursor,
            ref int indexCursor,
            int maxVerts,
            int maxIndices,
            ref float2 minB,
            ref float2 maxB,
            ref SpriteShapeGeneratorStats stats,
            out int fillVertCount)
        {
            fillVertCount = 0;

            int maxContour = cpCount * splineDetail + 4;
            var rawContour = new NativeArray<float2>(maxContour, Allocator.Temp);
            var rawHeights = new NativeArray<float>(maxContour, Allocator.Temp);
            var rawEdgeH = new NativeArray<float>(maxContour, Allocator.Temp);

            int rawCount = 0;
            for (int s = 0; s < cpCount; s++)
            {
                int i0 = s;
                int i1 = (s + 1) % cpCount;
                var cp0 = m_ControlPoints[i0];
                var cp1 = m_ControlPoints[i1];
                float2 p0 = new float2(cp0.position.x, cp0.position.y);
                float2 p1 = new float2(cp1.position.x, cp1.position.y);
                float h0 = m_MetaData[i0].height;
                float h1 = m_MetaData[i1].height;

                float edgeWorldH = 1f;
                int spIdx = segSprites[s];
                if (spIdx >= 0 && spIdx < m_SpriteInfos.Length && m_SpriteInfos[spIdx].isValid)
                {
                    var sp = m_SpriteInfos[spIdx];
                    edgeWorldH = sp.rectSize.y / math.max(sp.pixelsPerUnit, 1e-4f);
                }

                bool isLinear = cp0.mode == 0 && cp1.mode == 0;
                if (isLinear)
                {
                    if (rawCount == 0 || math.lengthsq(rawContour[rawCount - 1] - p0) > 1e-8f)
                    {
                        rawContour[rawCount] = p0;
                        rawHeights[rawCount] = h0;
                        rawEdgeH[rawCount] = edgeWorldH;
                        rawCount++;
                    }
                }
                else
                {
                    float2 rt0 = p0 + new float2(cp0.rightTangent.x, cp0.rightTangent.y);
                    float2 lt1 = p1 + new float2(cp1.leftTangent.x, cp1.leftTangent.y);
                    float inv = 1f / splineDetail;
                    for (int k = 0; k < splineDetail; k++)
                    {
                        float t = k * inv;
                        float2 pt = EvalBezier2D(p0, rt0, lt1, p1, t);
                        if (rawCount == 0 || math.lengthsq(rawContour[rawCount - 1] - pt) > 1e-8f)
                        {
                            float st = t * t * (3f - 2f * t);
                            rawContour[rawCount] = pt;
                            rawHeights[rawCount] = math.lerp(h0, h1, st);
                            rawEdgeH[rawCount] = edgeWorldH;
                            rawCount++;
                        }
                    }
                }
            }

            while (rawCount > 2 && math.lengthsq(rawContour[rawCount - 1] - rawContour[0]) <= 1e-8f)
                rawCount--;

            if (rawCount < 3)
            {
                rawContour.Dispose();
                rawHeights.Dispose();
                rawEdgeH.Dispose();
                return;
            }

            var contour = new NativeArray<float2>(rawCount, Allocator.Temp);
            if (math.abs(m_BorderPivot) > 1e-5f)
            {
                for (int i = 0; i < rawCount; i++)
                {
                    float2 prev = rawContour[(i - 1 + rawCount) % rawCount];
                    float2 curr = rawContour[i];
                    float2 next = rawContour[(i + 1) % rawCount];
                    float2 n0 = LeftPerpNormalized(curr - prev);
                    float2 n1 = LeftPerpNormalized(next - curr);
                    float2 nAvg = n0 + n1;
                    float nLenSq = math.lengthsq(nAvg);
                    float2 n = nLenSq > 1e-8f ? nAvg * math.rsqrt(nLenSq) : n0;
                    float miterScale = math.clamp(1f / math.max(math.dot(n, n0), 0.35f), 1f, 2.5f);
                    contour[i] = curr + n * (m_BorderPivot * rawEdgeH[i] * rawHeights[i] * miterScale);
                }
            }
            else
            {
                for (int i = 0; i < rawCount; i++)
                    contour[i] = rawContour[i];
            }

            rawContour.Dispose();
            rawHeights.Dispose();
            rawEdgeH.Dispose();

            int outCapV = math.min(math.max(rawCount * 4, 64), 65535);
            int outCapI = math.min(math.max(rawCount * 12, 192), 196608);
            var outVerts = new NativeArray<float2>(outCapV, Allocator.Temp);
            var outIndices = new NativeArray<int>(outCapI, Allocator.Temp);
            var outEdges = new NativeArray<int2>(outCapV * 2, Allocator.Temp);

            int outVC = 0;
            int outIC = 0;

            try
            {
                // UTess with runPlanarGraph=true resolves both simple contours and offset self-intersections in O(N log N)
                bool useUTess = UseUTess2D && !UseFallbackTess;
                if (useUTess)
                {
                    var edges = new NativeArray<int2>(rawCount, Allocator.Temp);
                    for (int i = 0; i < rawCount; i++)
                        edges[i] = new int2(i, (i + 1) % rawCount);

                    UnityEngine.U2D.Common.UTess.ModuleHandle.Tessellate(
                        Allocator.Temp,
                        in contour,
                        in edges,
                        ref outVerts,
                        out outVC,
                        ref outIndices,
                        out outIC,
                        ref outEdges,
                        out _,
                        runPlanarGraph: true);

                    edges.Dispose();
                }

                if (outIC < 3 || outVC < 3)
                {
                    PlanarTessellator.TriangulatePolygon(
                        in contour,
                        rawCount,
                        ref outVerts,
                        out outVC,
                        ref outIndices,
                        out outIC);

                    if (useUTess && outIC < 3)
                        stats.status = SpriteShapeGeneratorResult.ErrorDefaultQuadCreated;
                }

                if (outVC >= 3 && outIC >= 3)
                {
                    if (vertCursor + outVC > maxVerts || indexCursor + outIC > maxIndices)
                    {
                        stats.status = SpriteShapeGeneratorResult.ErrorVertexLimitReached;
                    }
                    else
                    {
                        float ppu = math.max(m_FillPixelsPerUnit, 1e-4f);
                        float invWorldW = m_FillTexSize.x > 1e-4f ? (ppu / m_FillTexSize.x) : 1f;
                        float invWorldH = m_FillTexSize.y > 1e-4f ? (ppu / m_FillTexSize.y) : 1f;
                        bool worldUV = IsWorldSpaceUV;
                        bool stretchUV = IsStretchUV;
                        bool writeTan = EnableTangents && m_TanArray.Length >= vertCursor + outVC;
                        var fillTan = new Vector4(1f, 0f, 0f, -1f);

                        for (int v = 0; v < outVC; v++)
                        {
                            float2 p = outVerts[v];
                            minB = math.min(minB, p);
                            maxB = math.max(maxB, p);

                            m_PosArray[vertCursor + v] = new Vector3(p.x, p.y, 0f);
                            if (!stretchUV)
                            {
                                float2 uvSrc = p;
                                if (worldUV)
                                {
                                    float4 wp = math.mul(m_Transform, new float4(p.x, p.y, 0f, 1f));
                                    uvSrc = wp.xy;
                                }
                                m_Uv0Array[vertCursor + v] = new Vector2(uvSrc.x * invWorldW, uvSrc.y * invWorldH);
                            }
                            else
                            {
                                m_Uv0Array[vertCursor + v] = Vector2.zero;
                            }

                            if (writeTan)
                                m_TanArray[vertCursor + v] = fillTan;
                        }

                        for (int i = 0; i < outIC; i++)
                            m_IndexArray[indexCursor + i] = (ushort)outIndices[i];

                        m_GeomArray[0] = new SpriteShapeSegment
                        {
                            geomIndex = 0,
                            spriteIndex = -1,
                            vertexCount = outVC,
                            indexCount = outIC
                        };

                        fillVertCount = outVC;
                        vertCursor += outVC;
                        indexCursor += outIC;
                    }
                }
            }
            finally
            {
                contour.Dispose();
                outVerts.Dispose();
                outIndices.Dispose();
                outEdges.Dispose();
            }
        }

        private void GenerateMergedEdgeRuns(
            int cpCount,
            int segCount,
            bool isClosed,
            int splineDetail,
            NativeArray<int> segSprites,
            NativeArray<byte> cornerKinds,
            NativeArray<byte> cornerIsInner,
            ref int vertCursor,
            ref int indexCursor,
            int maxVerts,
            int maxIndices,
            ref int geomCursor,
            ref float2 minB,
            ref float2 maxB,
            ref SpriteShapeGeneratorStats stats)
        {
            // Find a clean seam to start partitioning runs on closed splines (avoid splitting a contiguous run at index 0)
            int firstBreak = 0;
            bool isClosedSingleRun = false;
            if (isClosed)
            {
                bool foundBreak = false;
                for (int s = 0; s < segCount; s++)
                {
                    int prevSeg = (s - 1 + segCount) % segCount;
                    if (segSprites[s] != segSprites[prevSeg] || cornerKinds[s] == 1)
                    {
                        firstBreak = s;
                        foundBreak = true;
                        break;
                    }
                }
                isClosedSingleRun = !foundBreak && segSprites[0] >= 0;
            }

            if (isClosedSingleRun)
            {
                int spIdx = segSprites[0];
                if (spIdx >= 0 && spIdx < m_SpriteInfos.Length && m_SpriteInfos[spIdx].isValid && geomCursor < m_GeomArray.Length)
                {
                    var sp = m_SpriteInfos[spIdx];
                    CheckSpriteWarnings(in sp, ref stats);
                    GenerateEdgeRun(
                        0,
                        segCount,
                        true,
                        cpCount,
                        splineDetail,
                        spIdx,
                        in sp,
                        segSprites,
                        cornerKinds,
                        cornerIsInner,
                        ref vertCursor,
                        ref indexCursor,
                        maxVerts,
                        maxIndices,
                        ref geomCursor,
                        ref minB,
                        ref maxB,
                        ref stats);
                }
                return;
            }

            int visited = 0;
            while (visited < segCount)
            {
                int runStart = (firstBreak + visited) % segCount;
                int spIdx = segSprites[runStart];
                int runLen = 1;

                while (visited + runLen < segCount)
                {
                    int nextSeg = (firstBreak + visited + runLen) % segCount;
                    int joinCp = nextSeg; // control point between (nextSeg-1) and nextSeg
                    if (segSprites[nextSeg] != spIdx || cornerKinds[joinCp] == 1)
                        break;
                    runLen++;
                }

                visited += runLen;

                if (spIdx < 0 || spIdx >= m_SpriteInfos.Length)
                    continue;

                var sp = m_SpriteInfos[spIdx];
                if (!sp.isValid)
                    continue;

                CheckSpriteWarnings(in sp, ref stats);

                if (geomCursor >= m_GeomArray.Length)
                    break;

                GenerateEdgeRun(
                    runStart,
                    runLen,
                    false,
                    cpCount,
                    splineDetail,
                    spIdx,
                    in sp,
                    segSprites,
                    cornerKinds,
                    cornerIsInner,
                    ref vertCursor,
                    ref indexCursor,
                    maxVerts,
                    maxIndices,
                    ref geomCursor,
                    ref minB,
                    ref maxB,
                    ref stats);
            }
        }

        private void CheckSpriteWarnings(in SpriteMetaInfo sp, ref SpriteShapeGeneratorStats stats)
        {
            if (sp.isTightPacked && stats.status == SpriteShapeGeneratorResult.Success)
                stats.status = SpriteShapeGeneratorResult.ErrorSpritesTightPacked;
            if (UseSpriteBorders && sp.hasBadBorder && stats.status == SpriteShapeGeneratorResult.Success)
                stats.status = SpriteShapeGeneratorResult.ErrorSpritesWrongBorder;
        }

        private void GenerateEdgeRun(
            int startSeg,
            int runSegCount,
            bool isClosedLoop,
            int cpCount,
            int splineDetail,
            int flatSpriteIdx,
            in SpriteMetaInfo sp,
            NativeArray<int> segSprites,
            NativeArray<byte> cornerKinds,
            NativeArray<byte> cornerIsInner,
            ref int vertCursor,
            ref int indexCursor,
            int maxVerts,
            int maxIndices,
            ref int geomCursor,
            ref float2 minB,
            ref float2 maxB,
            ref SpriteShapeGeneratorStats stats)
        {
            int maxSamples = runSegCount * splineDetail + 2;
            var pts = new NativeArray<float2>(maxSamples, Allocator.Temp);
            var hts = new NativeArray<float>(maxSamples, Allocator.Temp);
            var outRail = new NativeArray<float2>(maxSamples, Allocator.Temp);
            var inRail = new NativeArray<float2>(maxSamples, Allocator.Temp);
            var arcLen = new NativeArray<float>(maxSamples, Allocator.Temp);

            try
            {
                int sampleCount = 0;
                for (int r = 0; r < runSegCount; r++)
                {
                    int s = (startSeg + r) % cpCount;
                    int i0 = s;
                    int i1 = (s + 1) % cpCount;
                    var cp0 = m_ControlPoints[i0];
                    var cp1 = m_ControlPoints[i1];
                    float2 p0 = new float2(cp0.position.x, cp0.position.y);
                    float2 p1 = new float2(cp1.position.x, cp1.position.y);
                    float h0 = m_MetaData[i0].height;
                    float h1 = m_MetaData[i1].height;

                    bool isLinear = cp0.mode == 0 && cp1.mode == 0;
                    int steps = isLinear ? 1 : splineDetail;
                    int endK = (r == runSegCount - 1) ? steps : (steps - 1);
                    float inv = 1f / steps;

                    float2 rt0 = p0 + new float2(cp0.rightTangent.x, cp0.rightTangent.y);
                    float2 lt1 = p1 + new float2(cp1.leftTangent.x, cp1.leftTangent.y);

                    for (int k = 0; k <= endK; k++)
                    {
                        float t = k * inv;
                        float2 pt = isLinear ? math.lerp(p0, p1, t) : EvalBezier2D(p0, rt0, lt1, p1, t);
                        float h = math.lerp(h0, h1, isLinear ? t : (t * t * (3f - 2f * t)));

                        if (sampleCount > 0 && k == 0 && math.lengthsq(pts[sampleCount - 1] - pt) < 1e-8f)
                            continue;

                        pts[sampleCount] = pt;
                        hts[sampleCount] = h;
                        sampleCount++;
                    }
                }

                if (sampleCount < 2)
                    return;

                float ppu = math.max(sp.pixelsPerUnit, 1e-4f);
                float baseWorldH = sp.rectSize.y / ppu;
                float baseWorldW = math.max(sp.rectSize.x / ppu, 1e-4f);
                float py = sp.pivotNorm.y;

                // Compute smooth / mitered outer & inner rails across the entire contiguous run
                for (int k = 0; k < sampleCount; k++)
                {
                    float wh = baseWorldH * hts[k];
                    float extOut = wh * (1f - py);
                    float extIn = wh * py;

                    bool hasPrev = k > 0 || isClosedLoop;
                    bool hasNext = k < sampleCount - 1 || isClosedLoop;

                    if (hasPrev && hasNext)
                    {
                        float2 pPrev = k > 0 ? pts[k - 1] : pts[sampleCount - 2];
                        float2 pCurr = pts[k];
                        float2 pNext = k < sampleCount - 1 ? pts[k + 1] : pts[1];

                        float2 dIn = math.normalizesafe(pCurr - pPrev);
                        float2 dOut = math.normalizesafe(pNext - pCurr);
                        float2 nIn = LeftPerpNormalized(dIn);
                        float2 nOut = LeftPerpNormalized(dOut);

                        float dotDir = math.dot(dIn, dOut);
                        if (dotDir < 0.9995f && dotDir > -0.95f)
                        {
                            // Exact miter join prevents V-cracks at interior linear/gentle bends
                            float maxMiter = wh * 2.5f;
                            if (LineIntersect2D(pCurr + nIn * extOut, dIn, pCurr + nOut * extOut, dOut, out float2 vOut) &&
                                math.lengthsq(vOut - pCurr) <= maxMiter * maxMiter)
                            {
                                outRail[k] = vOut;
                            }
                            else
                            {
                                float2 nAvg = math.normalizesafe(nIn + nOut, nIn);
                                outRail[k] = pCurr + nAvg * extOut;
                            }

                            if (LineIntersect2D(pCurr - nIn * extIn, dIn, pCurr - nOut * extIn, dOut, out float2 vIn) &&
                                math.lengthsq(vIn - pCurr) <= maxMiter * maxMiter)
                            {
                                inRail[k] = vIn;
                            }
                            else
                            {
                                float2 nAvg = math.normalizesafe(nIn + nOut, nIn);
                                inRail[k] = pCurr - nAvg * extIn;
                            }
                        }
                        else
                        {
                            float2 nAvg = math.normalizesafe(nIn + nOut, nIn);
                            outRail[k] = pCurr + nAvg * extOut;
                            inRail[k] = pCurr - nAvg * extIn;
                        }
                    }
                    else
                    {
                        float2 tang = (k == 0) ? (pts[1] - pts[0]) : (pts[k] - pts[k - 1]);
                        float2 n = LeftPerpNormalized(tang);
                        outRail[k] = pts[k] + n * extOut;
                        inRail[k] = pts[k] - n * extIn;
                    }
                }

                // Apply corner trimming / mitering at run start and run end (when not a closed single loop)
                if (!isClosedLoop)
                {
                    int startCp = startSeg % cpCount;
                    int endSeg = (startSeg + runSegCount - 1) % cpCount;
                    int endCp = (endSeg + 1) % cpCount;

                    // Start endpoint trimming / mitering
                    byte ckStart = cornerKinds[startCp];
                    if (ckStart == 1 || ckStart == 2)
                    {
                        float2 segVec = pts[1] - pts[0];
                        float segLen = math.length(segVec);
                        if (segLen > 1e-5f)
                        {
                            float2 segDir = segVec / segLen;
                            float2 segNorm = LeftPerpNormalized(segDir);
                            float wh0 = baseWorldH * hts[0];
                            int prevCp = (startCp - 1 + cpCount) % cpCount;
                            float2 pPrev = new float2(m_ControlPoints[prevCp].position.x, m_ControlPoints[prevCp].position.y);
                            float2 inDir = math.normalizesafe(pts[0] - pPrev);
                            float2 inNorm = LeftPerpNormalized(inDir);
                            float inWH = GetEdgeWorldHeight(segSprites[prevCp], hts[0], baseWorldH);

                            LineIntersect2D(
                                pts[0] + inNorm * (inWH * (1f - py)), inDir,
                                pts[0] + segNorm * (wh0 * (1f - py)), segDir,
                                out float2 vOuter);
                            LineIntersect2D(
                                pts[0] - inNorm * (inWH * py), inDir,
                                pts[0] - segNorm * (wh0 * py), segDir,
                                out float2 vInner);

                            if (ckStart == 1)
                            {
                                bool isInner = cornerIsInner[startCp] != 0;
                                float2 pivotPt = isInner ? vOuter : vInner;
                                float trim = math.clamp(math.dot(pivotPt - pts[0], segDir), 0f, segLen * 0.45f);
                                pts[0] = pts[0] + segDir * trim;
                                outRail[0] = pts[0] + segNorm * (wh0 * (1f - py));
                                inRail[0] = pts[0] - segNorm * (wh0 * py);
                            }
                            else
                            {
                                float maxMiter = wh0 * 3f;
                                if (math.lengthsq(vOuter - pts[0]) <= maxMiter * maxMiter)
                                    outRail[0] = vOuter;
                                if (math.lengthsq(vInner - pts[0]) <= maxMiter * maxMiter)
                                    inRail[0] = vInner;
                            }
                        }
                    }

                    // End endpoint trimming / mitering
                    byte ckEnd = cornerKinds[endCp];
                    if (ckEnd == 1 || ckEnd == 2)
                    {
                        int last = sampleCount - 1;
                        float2 segVec = pts[last] - pts[last - 1];
                        float segLen = math.length(segVec);
                        if (segLen > 1e-5f)
                        {
                            float2 segDir = segVec / segLen;
                            float2 segNorm = LeftPerpNormalized(segDir);
                            float wh1 = baseWorldH * hts[last];
                            int nextCp = (endCp + 1) % cpCount;
                            float2 pNext = new float2(m_ControlPoints[nextCp].position.x, m_ControlPoints[nextCp].position.y);
                            float2 outDir = math.normalizesafe(pNext - pts[last]);
                            float2 outNorm = LeftPerpNormalized(outDir);
                            float outWH = GetEdgeWorldHeight(segSprites[endCp], hts[last], baseWorldH);

                            LineIntersect2D(
                                pts[last] + segNorm * (wh1 * (1f - py)), segDir,
                                pts[last] + outNorm * (outWH * (1f - py)), outDir,
                                out float2 vOuter);
                            LineIntersect2D(
                                pts[last] - segNorm * (wh1 * py), segDir,
                                pts[last] - outNorm * (outWH * py), outDir,
                                out float2 vInner);

                            if (ckEnd == 1)
                            {
                                bool isInner = cornerIsInner[endCp] != 0;
                                float2 pivotPt = isInner ? vOuter : vInner;
                                float trim = math.clamp(math.dot(pts[last] - pivotPt, segDir), 0f, segLen * 0.45f);
                                pts[last] = pts[last] - segDir * trim;
                                outRail[last] = pts[last] + segNorm * (wh1 * (1f - py));
                                inRail[last] = pts[last] - segNorm * (wh1 * py);
                            }
                            else
                            {
                                float maxMiter = wh1 * 3f;
                                if (math.lengthsq(vOuter - pts[last]) <= maxMiter * maxMiter)
                                    outRail[last] = vOuter;
                                if (math.lengthsq(vInner - pts[last]) <= maxMiter * maxMiter)
                                    inRail[last] = vInner;
                            }
                        }
                    }
                }

                // Compute cumulative arc length
                arcLen[0] = 0f;
                for (int k = 1; k < sampleCount; k++)
                    arcLen[k] = arcLen[k - 1] + math.length(pts[k] - pts[k - 1]);

                float totalLen = arcLen[sampleCount - 1];
                if (totalLen < 1e-5f)
                    return;

                float uMin = sp.uvRect.x;
                float vMin = sp.uvRect.y;
                float uMax = sp.uvRect.z;
                float vMax = sp.uvRect.w;

                // Closed continuous loop has no open ends so skip 9-slice end caps on closed loops
                bool hasBorders = !isClosedLoop && UseSpriteBorders && !sp.hasBadBorder && (sp.border.x > 0f || sp.border.z > 0f);
                float leftCapW = hasBorders ? (sp.border.x / ppu) : 0f;
                float rightCapW = hasBorders ? (sp.border.z / ppu) : 0f;
                float uLeft = hasBorders ? math.lerp(uMin, uMax, sp.border.x / math.max(sp.rectSize.x, 1e-4f)) : uMin;
                float uRight = hasBorders ? math.lerp(uMin, uMax, (sp.rectSize.x - sp.border.z) / math.max(sp.rectSize.x, 1e-4f)) : uMax;
                float midSpriteW = hasBorders
                    ? math.max((sp.rectSize.x - sp.border.x - sp.border.z) / ppu, 1e-4f)
                    : baseWorldW;

                int segVertStart = vertCursor;
                int segIdxStart = indexCursor;

                if (hasBorders && totalLen > 1e-5f)
                {
                    float capSum = leftCapW + rightCapW;
                    float effLeft = capSum > totalLen ? (leftCapW * (totalLen / capSum)) : leftCapW;
                    float effRight = capSum > totalLen ? (rightCapW * (totalLen / capSum)) : rightCapW;
                    float midStart = effLeft;
                    float midEnd = math.max(effLeft, totalLen - effRight);

                    if (effLeft > 1e-5f)
                    {
                        EmitRailSubSpan(
                            pts, inRail, outRail, arcLen, sampleCount,
                            0f, effLeft, uMin, uLeft, vMin, vMax,
                            segVertStart, ref vertCursor, ref indexCursor, maxVerts, maxIndices,
                            ref minB, ref maxB, ref stats);
                    }

                    if (midEnd - midStart > 1e-5f)
                    {
                        EmitTiledRailSpan(
                            pts, inRail, outRail, arcLen, sampleCount,
                            midStart, midEnd, midSpriteW, uLeft, uRight, vMin, vMax,
                            segVertStart, ref vertCursor, ref indexCursor, maxVerts, maxIndices,
                            ref minB, ref maxB, ref stats);
                    }

                    if (effRight > 1e-5f)
                    {
                        EmitRailSubSpan(
                            pts, inRail, outRail, arcLen, sampleCount,
                            midEnd, totalLen, uRight, uMax, vMin, vMax,
                            segVertStart, ref vertCursor, ref indexCursor, maxVerts, maxIndices,
                            ref minB, ref maxB, ref stats);
                    }
                }
                else
                {
                    EmitTiledRailSpan(
                        pts, inRail, outRail, arcLen, sampleCount,
                        0f, totalLen, baseWorldW, uMin, uMax, vMin, vMax,
                        segVertStart, ref vertCursor, ref indexCursor, maxVerts, maxIndices,
                        ref minB, ref maxB, ref stats);
                }

                int emittedVerts = vertCursor - segVertStart;
                int emittedIndices = indexCursor - segIdxStart;
                if (emittedVerts > 0 && emittedIndices > 0)
                {
                    m_GeomArray[geomCursor] = new SpriteShapeSegment
                    {
                        geomIndex = geomCursor,
                        spriteIndex = flatSpriteIdx,
                        vertexCount = emittedVerts,
                        indexCount = emittedIndices
                    };
                    geomCursor++;
                }
            }
            finally
            {
                pts.Dispose();
                hts.Dispose();
                outRail.Dispose();
                inRail.Dispose();
                arcLen.Dispose();
            }
        }

        private void EmitTiledRailSpan(
            NativeArray<float2> pts,
            NativeArray<float2> inRail,
            NativeArray<float2> outRail,
            NativeArray<float> arcLen,
            int sampleCount,
            float spanStart,
            float spanEnd,
            float tileWorldW,
            float u0,
            float u1,
            float vMin,
            float vMax,
            int segVertStart,
            ref int vertCursor,
            ref int indexCursor,
            int maxVerts,
            int maxIndices,
            ref float2 minB,
            ref float2 maxB,
            ref SpriteShapeGeneratorStats stats)
        {
            float spanLen = spanEnd - spanStart;
            if (spanLen <= 1e-5f)
                return;

            float effTileW = math.max(tileWorldW, 1e-4f);
            int tileCount;
            if (IsAdaptiveUV)
            {
                tileCount = math.max(1, (int)math.round(spanLen / effTileW));
                effTileW = spanLen / tileCount;
            }
            else
            {
                tileCount = math.max(1, (int)math.ceil(spanLen / effTileW));
            }

            if (tileCount > 2048)
            {
                tileCount = 2048;
                effTileW = spanLen / tileCount;
            }

            for (int t = 0; t < tileCount; t++)
            {
                float s0 = spanStart + t * effTileW;
                float s1 = math.min(spanEnd, s0 + effTileW);
                if (s1 - s0 <= 1e-5f)
                    continue;
                float frac = (s1 - s0) / effTileW;
                float tileU1 = math.lerp(u0, u1, math.saturate(frac));

                EmitRailSubSpan(
                    pts, inRail, outRail, arcLen, sampleCount,
                    s0, s1, u0, tileU1, vMin, vMax,
                    segVertStart, ref vertCursor, ref indexCursor, maxVerts, maxIndices,
                    ref minB, ref maxB, ref stats);
            }
        }

        private void EmitRailSubSpan(
            NativeArray<float2> pts,
            NativeArray<float2> inRail,
            NativeArray<float2> outRail,
            NativeArray<float> arcLen,
            int sampleCount,
            float sStart,
            float sEnd,
            float uStart,
            float uEnd,
            float vMin,
            float vMax,
            int segVertStart,
            ref int vertCursor,
            ref int indexCursor,
            int maxVerts,
            int maxIndices,
            ref float2 minB,
            ref float2 maxB,
            ref SpriteShapeGeneratorStats stats)
        {
            float spanLen = sEnd - sStart;
            if (spanLen <= 1e-5f)
                return;

            // Count interior samples upfront so vertex AND index headroom are validated atomically
            int interiorCount = 0;
            for (int k = 1; k < sampleCount - 1; k++)
            {
                float d = arcLen[k];
                if (d > sStart + 1e-5f && d < sEnd - 1e-5f)
                    interiorCount++;
            }

            int pairCount = interiorCount + 2;
            int neededVerts = pairCount * 2;
            int neededIndices = (pairCount - 1) * 6;
            if (vertCursor + neededVerts > maxVerts || indexCursor + neededIndices > maxIndices)
            {
                stats.status = SpriteShapeGeneratorResult.ErrorVertexLimitReached;
                return;
            }

            int localStripStart = vertCursor - segVertStart;
            bool writeTan = EnableTangents && m_TanArray.Length >= vertCursor + neededVerts;

            SampleRailAt(pts, inRail, outRail, arcLen, sampleCount, sStart, out float2 inPrev, out float2 outPrev, out float2 dirPrev);
            WritePair(inPrev, outPrev, uStart, vMin, vMax, dirPrev, writeTan, ref vertCursor, ref minB, ref maxB);

            for (int k = 1; k < sampleCount - 1; k++)
            {
                float d = arcLen[k];
                if (d <= sStart + 1e-5f || d >= sEnd - 1e-5f)
                    continue;

                float u = math.lerp(uStart, uEnd, (d - sStart) / spanLen);
                float2 dir = math.normalizesafe(pts[k + 1] - pts[k - 1], dirPrev);
                WritePair(inRail[k], outRail[k], u, vMin, vMax, dir, writeTan, ref vertCursor, ref minB, ref maxB);
            }

            SampleRailAt(pts, inRail, outRail, arcLen, sampleCount, sEnd, out float2 inEnd, out float2 outEnd, out float2 dirEnd);
            WritePair(inEnd, outEnd, uEnd, vMin, vMax, dirEnd, writeTan, ref vertCursor, ref minB, ref maxB);

            int quadCount = pairCount - 1;
            for (int q = 0; q < quadCount; q++)
            {
                int b = localStripStart + q * 2;
                m_IndexArray[indexCursor++] = (ushort)(b + 0);
                m_IndexArray[indexCursor++] = (ushort)(b + 1);
                m_IndexArray[indexCursor++] = (ushort)(b + 3);
                m_IndexArray[indexCursor++] = (ushort)(b + 0);
                m_IndexArray[indexCursor++] = (ushort)(b + 3);
                m_IndexArray[indexCursor++] = (ushort)(b + 2);
            }
        }

        private void WritePair(
            float2 inPt,
            float2 outPt,
            float u,
            float vMin,
            float vMax,
            float2 dir,
            bool writeTan,
            ref int vertCursor,
            ref float2 minB,
            ref float2 maxB)
        {
            minB = math.min(minB, math.min(inPt, outPt));
            maxB = math.max(maxB, math.max(inPt, outPt));

            m_PosArray[vertCursor] = new Vector3(inPt.x, inPt.y, 0f);
            m_Uv0Array[vertCursor] = new Vector2(u, vMin);
            m_PosArray[vertCursor + 1] = new Vector3(outPt.x, outPt.y, 0f);
            m_Uv0Array[vertCursor + 1] = new Vector2(u, vMax);

            if (writeTan)
            {
                var tan = new Vector4(dir.x, dir.y, 0f, -1f);
                m_TanArray[vertCursor] = tan;
                m_TanArray[vertCursor + 1] = tan;
            }

            vertCursor += 2;
        }

        private static void SampleRailAt(
            NativeArray<float2> pts,
            NativeArray<float2> inRail,
            NativeArray<float2> outRail,
            NativeArray<float> arcLen,
            int sampleCount,
            float dist,
            out float2 inPt,
            out float2 outPt,
            out float2 dir)
        {
            if (dist <= arcLen[0])
            {
                inPt = inRail[0];
                outPt = outRail[0];
                dir = math.normalizesafe(pts[1] - pts[0], new float2(1f, 0f));
                return;
            }

            int last = sampleCount - 1;
            if (dist >= arcLen[last])
            {
                inPt = inRail[last];
                outPt = outRail[last];
                dir = math.normalizesafe(pts[last] - pts[last - 1], new float2(1f, 0f));
                return;
            }

            int lo = 0;
            int hi = last;
            while (lo + 1 < hi)
            {
                int mid = (lo + hi) >> 1;
                if (arcLen[mid] <= dist)
                    lo = mid;
                else
                    hi = mid;
            }

            float segD = arcLen[hi] - arcLen[lo];
            float t = segD > 1e-6f ? math.saturate((dist - arcLen[lo]) / segD) : 0f;
            inPt = math.lerp(inRail[lo], inRail[hi], t);
            outPt = math.lerp(outRail[lo], outRail[hi], t);
            dir = math.normalizesafe(pts[hi] - pts[lo], new float2(1f, 0f));
        }

        private float GetEdgeWorldHeight(int spriteIdx, float cpHeight, float fallbackWorldH)
        {
            if (spriteIdx >= 0 && spriteIdx < m_SpriteInfos.Length && m_SpriteInfos[spriteIdx].isValid)
            {
                var s = m_SpriteInfos[spriteIdx];
                return (s.rectSize.y / math.max(s.pixelsPerUnit, 1e-4f)) * cpHeight;
            }
            return fallbackWorldH * cpHeight;
        }

        private void GenerateCornerQuad(
            int cpIndex,
            int cpCount,
            int cornerSpriteIdx,
            in SpriteMetaInfo cornerSp,
            CornerType cornerType,
            NativeArray<int> segSprites,
            bool isInner,
            ref int vertCursor,
            ref int indexCursor,
            int maxVerts,
            int maxIndices,
            ref int geomCursor,
            ref float2 minB,
            ref float2 maxB,
            ref SpriteShapeGeneratorStats stats)
        {
            if (vertCursor + 4 > maxVerts || indexCursor + 6 > maxIndices)
            {
                stats.status = SpriteShapeGeneratorResult.ErrorVertexLimitReached;
                return;
            }

            int prev = (cpIndex - 1 + cpCount) % cpCount;
            int next = (cpIndex + 1) % cpCount;

            float2 pPrev = new float2(m_ControlPoints[prev].position.x, m_ControlPoints[prev].position.y);
            float2 pCurr = new float2(m_ControlPoints[cpIndex].position.x, m_ControlPoints[cpIndex].position.y);
            float2 pNext = new float2(m_ControlPoints[next].position.x, m_ControlPoints[next].position.y);

            float2 dirIn = math.normalizesafe(pCurr - pPrev);
            float2 dirOut = math.normalizesafe(pNext - pCurr);
            float2 nIn = LeftPerpNormalized(dirIn);
            float2 nOut = LeftPerpNormalized(dirOut);

            float h = m_MetaData[cpIndex].height;
            float fallbackH = cornerSp.rectSize.y / math.max(cornerSp.pixelsPerUnit, 1e-4f);
            float whIn = GetEdgeWorldHeight(segSprites[prev], h, fallbackH);
            float whOut = GetEdgeWorldHeight(segSprites[cpIndex], h, fallbackH);

            int sIn = segSprites[prev];
            float py = (sIn >= 0 && sIn < m_SpriteInfos.Length && m_SpriteInfos[sIn].isValid)
                ? m_SpriteInfos[sIn].pivotNorm.y
                : 0.5f;

            LineIntersect2D(
                pCurr + nIn * (whIn * (1f - py)), dirIn,
                pCurr + nOut * (whOut * (1f - py)), dirOut,
                out float2 vOuter);
            LineIntersect2D(
                pCurr - nIn * (whIn * py), dirIn,
                pCurr - nOut * (whOut * py), dirOut,
                out float2 vInner);

            float2 q0, q1, q2, q3;
            if (!isInner)
            {
                float trimIn = math.dot(pCurr - vInner, dirIn);
                float trimOut = math.dot(vInner - pCurr, dirOut);
                float2 pInTrim = pCurr - dirIn * trimIn;
                float2 pOutTrim = pCurr + dirOut * trimOut;
                q0 = pInTrim + nIn * (whIn * (1f - py));
                q1 = vOuter;
                q2 = pOutTrim + nOut * (whOut * (1f - py));
                q3 = vInner;
            }
            else
            {
                float trimIn = math.dot(pCurr - vOuter, dirIn);
                float trimOut = math.dot(vOuter - pCurr, dirOut);
                float2 pInTrim = pCurr - dirIn * trimIn;
                float2 pOutTrim = pCurr + dirOut * trimOut;
                q0 = pInTrim - nIn * (whIn * py);
                q1 = vOuter;
                q2 = pOutTrim - nOut * (whOut * py);
                q3 = vInner;
            }

            minB = math.min(minB, math.min(math.min(q0, q1), math.min(q2, q3)));
            maxB = math.max(maxB, math.max(math.max(q0, q1), math.max(q2, q3)));

            // Map quad vertices to world-upright BL/TL/TR/BR UVs for all 8 CornerTypes
            Vector2 uvBL = new Vector2(cornerSp.uvRect.x, cornerSp.uvRect.y);
            Vector2 uvTL = new Vector2(cornerSp.uvRect.x, cornerSp.uvRect.w);
            Vector2 uvTR = new Vector2(cornerSp.uvRect.z, cornerSp.uvRect.w);
            Vector2 uvBR = new Vector2(cornerSp.uvRect.z, cornerSp.uvRect.y);

            Vector2 uv0, uv1, uv2, uv3;
            switch (cornerType)
            {
                case CornerType.OuterTopLeft:
                case CornerType.InnerBottomRight:
                    // q0=BL, q1=TL, q2=TR, q3=BR
                    uv0 = uvBL; uv1 = uvTL; uv2 = uvTR; uv3 = uvBR;
                    break;
                case CornerType.OuterTopRight:
                case CornerType.InnerBottomLeft:
                    // q0=TL, q1=TR, q2=BR, q3=BL
                    uv0 = uvTL; uv1 = uvTR; uv2 = uvBR; uv3 = uvBL;
                    break;
                case CornerType.OuterBottomRight:
                case CornerType.InnerTopLeft:
                    // q0=TR, q1=BR, q2=BL, q3=TL
                    uv0 = uvTR; uv1 = uvBR; uv2 = uvBL; uv3 = uvTL;
                    break;
                case CornerType.OuterBottomLeft:
                case CornerType.InnerTopRight:
                default:
                    // q0=BR, q1=BL, q2=TL, q3=TR
                    uv0 = uvBR; uv1 = uvBL; uv2 = uvTL; uv3 = uvTR;
                    break;
            }

            m_PosArray[vertCursor + 0] = new Vector3(q0.x, q0.y, 0f);
            m_PosArray[vertCursor + 1] = new Vector3(q1.x, q1.y, 0f);
            m_PosArray[vertCursor + 2] = new Vector3(q2.x, q2.y, 0f);
            m_PosArray[vertCursor + 3] = new Vector3(q3.x, q3.y, 0f);

            m_Uv0Array[vertCursor + 0] = uv0;
            m_Uv0Array[vertCursor + 1] = uv1;
            m_Uv0Array[vertCursor + 2] = uv2;
            m_Uv0Array[vertCursor + 3] = uv3;

            if (EnableTangents && m_TanArray.Length >= vertCursor + 4)
            {
                var tan = new Vector4(1f, 0f, 0f, -1f);
                m_TanArray[vertCursor + 0] = tan;
                m_TanArray[vertCursor + 1] = tan;
                m_TanArray[vertCursor + 2] = tan;
                m_TanArray[vertCursor + 3] = tan;
            }

            m_IndexArray[indexCursor + 0] = 0;
            m_IndexArray[indexCursor + 1] = 1;
            m_IndexArray[indexCursor + 2] = 2;
            m_IndexArray[indexCursor + 3] = 0;
            m_IndexArray[indexCursor + 4] = 2;
            m_IndexArray[indexCursor + 5] = 3;

            m_GeomArray[geomCursor] = new SpriteShapeSegment
            {
                geomIndex = geomCursor,
                spriteIndex = cornerSpriteIdx,
                vertexCount = 4,
                indexCount = 6
            };

            vertCursor += 4;
            indexCursor += 6;
            geomCursor++;
        }

        private void GenerateOffsetContour(
            int cpCount,
            bool isClosed,
            int detail,
            float offset,
            NativeArray<int> segSprites,
            NativeArray<float2> output)
        {
            int segCount = isClosed ? cpCount : cpCount - 1;
            int maxRaw = segCount * detail + 2;
            var rawPts = new NativeArray<float2>(maxRaw, Allocator.Temp);
            var rawOff = new NativeArray<float>(maxRaw, Allocator.Temp);
            var offsetPts = new NativeArray<float2>(maxRaw, Allocator.Temp);

            try
            {
                int rawCount = 0;
                for (int s = 0; s < segCount; s++)
                {
                    int i0 = s;
                    int i1 = (s + 1) % cpCount;
                    var cp0 = m_ControlPoints[i0];
                    var cp1 = m_ControlPoints[i1];
                    float2 p0 = new float2(cp0.position.x, cp0.position.y);
                    float2 p1 = new float2(cp1.position.x, cp1.position.y);
                    float h0 = m_MetaData[i0].height;
                    float h1 = m_MetaData[i1].height;

                    float edgeH = 1f;
                    int spIdx = segSprites[s];
                    if (spIdx >= 0 && spIdx < m_SpriteInfos.Length && m_SpriteInfos[spIdx].isValid)
                    {
                        var sp = m_SpriteInfos[spIdx];
                        edgeH = sp.rectSize.y / math.max(sp.pixelsPerUnit, 1e-4f);
                    }

                    bool isLinear = cp0.mode == 0 && cp1.mode == 0;
                    int steps = isLinear ? 1 : detail;
                    int limit = (!isClosed && s == segCount - 1) ? steps + 1 : steps;
                    float inv = 1f / steps;

                    float2 rt0 = p0 + new float2(cp0.rightTangent.x, cp0.rightTangent.y);
                    float2 lt1 = p1 + new float2(cp1.leftTangent.x, cp1.leftTangent.y);

                    for (int k = 0; k < limit; k++)
                    {
                        float t = k * inv;
                        float2 pt = isLinear ? math.lerp(p0, p1, t) : EvalBezier2D(p0, rt0, lt1, p1, t);
                        float h = math.lerp(h0, h1, isLinear ? t : (t * t * (3f - 2f * t)));

                        if (rawCount == 0 || math.lengthsq(rawPts[rawCount - 1] - pt) > 1e-8f)
                        {
                            rawPts[rawCount] = pt;
                            rawOff[rawCount] = offset * edgeH * h;
                            rawCount++;
                        }
                    }
                }

                if (isClosed)
                {
                    while (rawCount > 2 && math.lengthsq(rawPts[rawCount - 1] - rawPts[0]) <= 1e-8f)
                        rawCount--;
                }

                if (rawCount < 2)
                {
                    WriteEmptyContour(output);
                    return;
                }

                for (int i = 0; i < rawCount; i++)
                {
                    float off = rawOff[i];
                    if (math.abs(off) <= 1e-6f)
                    {
                        offsetPts[i] = rawPts[i];
                        continue;
                    }

                    if (!isClosed && i == 0)
                    {
                        float2 n = LeftPerpNormalized(rawPts[1] - rawPts[0]);
                        offsetPts[i] = rawPts[i] + n * off;
                    }
                    else if (!isClosed && i == rawCount - 1)
                    {
                        float2 n = LeftPerpNormalized(rawPts[i] - rawPts[i - 1]);
                        offsetPts[i] = rawPts[i] + n * off;
                    }
                    else
                    {
                        float2 prev = rawPts[(i - 1 + rawCount) % rawCount];
                        float2 curr = rawPts[i];
                        float2 next = rawPts[(i + 1) % rawCount];
                        float2 n0 = LeftPerpNormalized(curr - prev);
                        float2 n1 = LeftPerpNormalized(next - curr);
                        float2 nAvg = n0 + n1;
                        float lenSq = math.lengthsq(nAvg);
                        float2 n = lenSq > 1e-8f ? nAvg * math.rsqrt(lenSq) : n0;
                        float miter = math.clamp(1f / math.max(math.dot(n, n0), 0.35f), 1f, 2.5f);
                        offsetPts[i] = curr + n * (off * miter);
                    }
                }

                int maxOut = math.min(output.Length - 2, short.MaxValue - 1);
                int outCount = 0;

                for (int i = 0; i < rawCount && outCount < maxOut; i++)
                {
                    float2 curr = offsetPts[i];
                    if (outCount > 0 && math.lengthsq(curr - output[outCount - 1]) < 1e-8f)
                        continue;

                    if (outCount >= 2)
                    {
                        float2 a = output[outCount - 2];
                        float2 b = output[outCount - 1];
                        float2 ab = b - a;
                        float2 ac = curr - a;
                        float cross = math.abs(ab.x * ac.y - ab.y * ac.x);
                        float len = math.length(ac);
                        if (len > 1e-5f && cross < 1e-4f * len && math.dot(ab, curr - b) > 0f)
                        {
                            output[outCount - 1] = curr;
                            continue;
                        }
                    }

                    output[outCount++] = curr;
                }

                int minValid = isClosed ? 3 : 2;
                if (outCount < minValid)
                {
                    outCount = math.min(rawCount, maxOut);
                    for (int i = 0; i < outCount; i++)
                        output[i] = offsetPts[i];
                }

                output[outCount] = float2.zero;
                output[outCount + 1] = float2.zero;
            }
            finally
            {
                rawPts.Dispose();
                rawOff.Dispose();
                offsetPts.Dispose();
            }
        }
    }
}
