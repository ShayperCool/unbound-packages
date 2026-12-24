using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Mathematics;
using UnityEngine.Rendering;
using UnityEngine.Splines.ExtrusionShapes;

namespace UnityEngine.Splines
{
    public static class SplineMesh
    {
        public interface ISplineVertexData
        {
            Vector3 position { get; set; }
            Vector3 normal { get; set; }
            Vector2 texture { get; set; }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct VertexData : ISplineVertexData
        {
            public Vector3 position { get; set; }
            public Vector3 normal { get; set; }
            public Vector2 texture { get; set; }
        }

        private static readonly VertexAttributeDescriptor[] s_VertexLayout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2)
        };

        private static readonly Circle s_DefaultCircle = new Circle();

        public static void GetVertexAndIndexCount(
            int sides,
            int segments,
            bool capped,
            bool closed,
            Vector2 range,
            out int vertexCount,
            out int indexCount)
        {
            bool isClosedLoop = closed && math.abs(range.y - range.x) >= 1f - 1e-4f;
            GetVertexAndIndexCount(sides, segments, capped, isClosedLoop, sides > 2, out vertexCount, out indexCount);
        }

        public static bool GetVertexAndIndexCount(
            int sides,
            int segments,
            bool capped,
            bool closed,
            bool closeRing,
            out int vertexCount,
            out int indexCount)
        {
            if (sides < 2 || segments < 2)
            {
                vertexCount = 0;
                indexCount = 0;
                return false;
            }

            int vertsPerRing = closeRing ? sides + 1 : sides;
            int quadsPerRing = closeRing ? sides : sides - 1;
            int ringCount = segments;

            vertexCount = vertsPerRing * ringCount;
            indexCount = quadsPerRing * (ringCount - 1) * 6;

            if (capped && !closed && closeRing)
            {
                // Start cap + end cap: each cap has 1 center vertex + sides perimeter vertices, sides triangles
                vertexCount += 2 * (sides + 1);
                indexCount += 2 * sides * 3;
            }

            return vertexCount > 0 && indexCount > 0;
        }

        public static void Extrude<T>(
            T spline,
            Mesh mesh,
            float radius,
            int sides,
            int segments,
            bool capped = true) where T : ISpline
        {
            Extrude(spline, mesh, radius, sides, segments, capped, new float2(0f, 1f));
        }

        public static void Extrude<T>(
            T spline,
            Mesh mesh,
            float radius,
            int sides,
            int segments,
            bool capped,
            float2 range) where T : ISpline
        {
            s_DefaultCircle.SideCount = math.max(2, sides);
            var settings = new ExtrudeSettings<Circle>(
                math.max(2, segments),
                capped,
                range,
                math.max(ExtrudeSettings<Circle>.MinRadius, radius),
                s_DefaultCircle);
            Extrude(spline, mesh, settings);
        }

        public static void Extrude<T, K>(
            T spline,
            Mesh mesh,
            float radius,
            int segments,
            bool capped,
            K shape)
            where T : ISpline
            where K : IExtrudeShape
        {
            Extrude(spline, mesh, radius, segments, capped, new float2(0f, 1f), shape);
        }

        public static void Extrude<T, K>(
            T spline,
            Mesh mesh,
            float radius,
            int segments,
            bool capped,
            float2 range,
            K shape)
            where T : ISpline
            where K : IExtrudeShape
        {
            var settings = new ExtrudeSettings<K>(
                math.max(2, segments),
                capped,
                range,
                math.max(ExtrudeSettings<K>.MinRadius, radius),
                shape);
            Extrude(spline, mesh, settings);
        }

        public static void Extrude<T>(
            IReadOnlyList<T> splines,
            Mesh mesh,
            float radius,
            int sides,
            float segmentsPerUnit,
            bool capped,
            float2 range) where T : ISpline
        {
            if (mesh == null)
                return;
            if (splines == null || splines.Count == 0)
            {
                mesh.Clear();
                return;
            }

            s_DefaultCircle.SideCount = math.max(2, sides);
            ExtrudeMultiple(splines, mesh, radius, segmentsPerUnit, capped, range, false, s_DefaultCircle);
        }

        internal static void ExtrudeMultiple<T, K>(
            IReadOnlyList<T> splines,
            Mesh mesh,
            float radius,
            float segmentsPerUnit,
            bool capped,
            float2 range,
            bool flipNormals,
            K shape)
            where T : ISpline
            where K : IExtrudeShape
        {
            if (mesh == null)
                return;
            if (splines == null || splines.Count == 0 || shape == null)
            {
                mesh.Clear();
                return;
            }

            if (splines.Count == 1)
            {
                var sp = splines[0];
                if (sp == null || sp.Count < 2)
                {
                    mesh.Clear();
                    return;
                }
                float span = math.abs(range.y - range.x);
                int segs = math.clamp((int)math.ceil(sp.GetLength() * span * math.max(0.01f, segmentsPerUnit)), 2, 4096);
                var settings = new ExtrudeSettings<K>(segs, capped, range, radius, shape) { FlipNormals = flipNormals };
                Extrude(sp, mesh, settings);
                return;
            }

            int sides = math.max(2, shape.SideCount);
            bool closeRing = sides > 2;
            int totalVerts = 0;
            int totalIndices = 0;

            var segCounts = new int[splines.Count];
            var validFlags = new bool[splines.Count];
            float spanLen = math.abs(range.y - range.x);

            for (int i = 0; i < splines.Count; i++)
            {
                var sp = splines[i];
                if (sp == null || sp.Count < 2)
                    continue;
                int segs = math.clamp((int)math.ceil(sp.GetLength() * spanLen * math.max(0.01f, segmentsPerUnit)), 2, 4096);
                bool isClosedLoop = sp.Closed && spanLen >= 1f - 1e-4f;
                if (GetVertexAndIndexCount(sides, segs, capped, isClosedLoop, closeRing, out int vc, out int ic))
                {
                    segCounts[i] = segs;
                    validFlags[i] = true;
                    totalVerts += vc;
                    totalIndices += ic;
                }
            }

            if (totalVerts == 0 || totalIndices == 0)
            {
                mesh.Clear();
                return;
            }

            var meshDataArray = Mesh.AllocateWritableMeshData(1);
            var meshData = meshDataArray[0];
            bool use32 = totalVerts > ushort.MaxValue;
            meshData.SetVertexBufferParams(totalVerts, s_VertexLayout);
            meshData.SetIndexBufferParams(totalIndices, use32 ? IndexFormat.UInt32 : IndexFormat.UInt16);

            var vertices = meshData.GetVertexData<VertexData>();
            int vOff = 0;
            int iOff = 0;

            if (use32)
            {
                var indices = meshData.GetIndexData<uint>();
                for (int i = 0; i < splines.Count; i++)
                {
                    if (!validFlags[i])
                        continue;
                    var sp = splines[i];
                    var settings = new ExtrudeSettings<K>(segCounts[i], capped, range, radius, shape) { FlipNormals = flipNormals };
                    WriteExtrudedGeometry(sp, vertices, indices, ref vOff, ref iOff, settings, closeRing);
                }
            }
            else
            {
                var indices = meshData.GetIndexData<ushort>();
                for (int i = 0; i < splines.Count; i++)
                {
                    if (!validFlags[i])
                        continue;
                    var sp = splines[i];
                    var settings = new ExtrudeSettings<K>(segCounts[i], capped, range, radius, shape) { FlipNormals = flipNormals };
                    WriteExtrudedGeometry(sp, vertices, indices, ref vOff, ref iOff, settings, closeRing);
                }
            }

            meshData.subMeshCount = 1;
            meshData.SetSubMesh(0, new SubMeshDescriptor(0, totalIndices, MeshTopology.Triangles));
            Mesh.ApplyAndDisposeWritableMeshData(meshDataArray, mesh);
            mesh.RecalculateBounds();
        }

        public static bool Extrude<T, K>(T spline, Mesh mesh, ExtrudeSettings<K> settings)
            where T : ISpline
            where K : IExtrudeShape
        {
            if (mesh == null || spline == null || spline.Count < 2 || settings.Shape == null)
                return false;

            int sides = settings.SideCount;
            int segments = settings.SegmentCount;
            bool closeRing = sides > 2;
            float span = math.abs(settings.Range.y - settings.Range.x);
            bool isClosedLoop = spline.Closed && span >= 1f - 1e-4f;

            if (!GetVertexAndIndexCount(sides, segments, settings.CapEnds, isClosedLoop, closeRing, out int vertexCount, out int indexCount))
                return false;

            var meshDataArray = Mesh.AllocateWritableMeshData(1);
            var meshData = meshDataArray[0];
            bool use32 = vertexCount > ushort.MaxValue;

            meshData.SetVertexBufferParams(vertexCount, s_VertexLayout);
            meshData.SetIndexBufferParams(indexCount, use32 ? IndexFormat.UInt32 : IndexFormat.UInt16);

            var vertices = meshData.GetVertexData<VertexData>();
            int vOff = 0;
            int iOff = 0;

            if (use32)
            {
                var indices = meshData.GetIndexData<uint>();
                WriteExtrudedGeometry(spline, vertices, indices, ref vOff, ref iOff, settings, closeRing);
            }
            else
            {
                var indices = meshData.GetIndexData<ushort>();
                WriteExtrudedGeometry(spline, vertices, indices, ref vOff, ref iOff, settings, closeRing);
            }

            meshData.subMeshCount = 1;
            meshData.SetSubMesh(0, new SubMeshDescriptor(0, indexCount, MeshTopology.Triangles));
            Mesh.ApplyAndDisposeWritableMeshData(meshDataArray, mesh);
            mesh.RecalculateBounds();
            return true;
        }

        public static void Extrude<TSplineType, TVertexType, TIndexType>(
            TSplineType spline,
            NativeArray<TVertexType> vertices,
            NativeArray<TIndexType> indices,
            float radius,
            int sides,
            int segments,
            bool capped,
            float2 range)
            where TSplineType : ISpline
            where TVertexType : struct, ISplineVertexData
            where TIndexType : struct
        {
            if (sides < 2)
                throw new ArgumentOutOfRangeException(nameof(sides), "Sides must be at least 2.");
            if (segments < 2)
                throw new ArgumentOutOfRangeException(nameof(segments), "Segments must be at least 2.");
            if (typeof(TIndexType) != typeof(ushort) && typeof(TIndexType) != typeof(uint))
                throw new ArgumentException("Index buffer element type must be UInt16 (ushort) or UInt32 (uint).", nameof(indices));

            bool closeRing = sides > 2;
            float span = math.abs(range.y - range.x);
            bool isClosedLoop = spline != null && spline.Closed && span >= 1f - 1e-4f;

            GetVertexAndIndexCount(sides, segments, capped, isClosedLoop, closeRing, out int reqVerts, out int reqIndices);
            if (vertices.Length < reqVerts)
                throw new ArgumentOutOfRangeException(nameof(vertices), $"Vertex buffer too small ({vertices.Length} < {reqVerts}).");
            if (indices.Length < reqIndices)
                throw new ArgumentOutOfRangeException(nameof(indices), $"Index buffer too small ({indices.Length} < {reqIndices}).");

            var circle = new Circle { SideCount = sides };
            var settings = new ExtrudeSettings<Circle>(segments, capped, range, radius, circle);
            int vOff = 0;
            int iOff = 0;
            WriteExtrudedGeometry(spline, vertices, indices, ref vOff, ref iOff, settings, closeRing);
        }

        private static void WriteIndex<TIndexType>(NativeArray<TIndexType> indices, int pos, int value)
            where TIndexType : struct
        {
            if (typeof(TIndexType) == typeof(ushort))
            {
                ushort v = (ushort)value;
                indices[pos] = UnsafeUtility.As<ushort, TIndexType>(ref v);
            }
            else
            {
                uint v = (uint)value;
                indices[pos] = UnsafeUtility.As<uint, TIndexType>(ref v);
            }
        }

        private static void WriteExtrudedGeometry<TSplineType, TVertexType, TIndexType, TShape>(
            TSplineType spline,
            NativeArray<TVertexType> vertices,
            NativeArray<TIndexType> indices,
            ref int vOffset,
            ref int iOffset,
            ExtrudeSettings<TShape> settings,
            bool closeRing)
            where TSplineType : ISpline
            where TVertexType : struct, ISplineVertexData
            where TIndexType : struct
            where TShape : IExtrudeShape
        {
            TShape shape = settings.Shape;
            int sides = settings.SideCount;
            int segments = settings.SegmentCount;
            float radius = settings.Radius;
            float2 range = settings.Range;
            bool flip = settings.FlipNormals;
            float span = math.abs(range.y - range.x);
            bool isClosedLoop = spline.Closed && span >= 1f - 1e-4f;

            shape.Setup(spline, segments);

            int vertsPerRing = closeRing ? sides + 1 : sides;
            int quadsPerRing = closeRing ? sides : sides - 1;
            int baseVertex = vOffset;
            float invSegs = 1f / (segments - 1);
            float invSides = closeRing ? 1f / sides : 1f / math.max(1, sides - 1);
            float normalSign = flip ? -1f : 1f;

            float3 firstPos = float3.zero;
            float3 firstForward = new float3(0f, 0f, 1f);
            float3 firstRight = new float3(1f, 0f, 0f);
            float3 firstUp = new float3(0f, 1f, 0f);

            float3 lastPos = float3.zero;
            float3 lastForward = new float3(0f, 0f, 1f);
            float3 lastRight = new float3(1f, 0f, 0f);
            float3 lastUp = new float3(0f, 1f, 0f);

            for (int seg = 0; seg < segments; seg++)
            {
                float segRatio = seg * invSegs;
                float t = math.lerp(range.x, range.y, segRatio);

                spline.Evaluate(t, out float3 center, out float3 tangent, out float3 upVec);
                float3 forward = MathUtility.SafeNormalize(tangent, new float3(0f, 0f, 1f));
                float3 up = MathUtility.Orthogonalize(upVec, forward);
                float3 right = MathUtility.SafeNormalize(math.cross(up, forward), new float3(1f, 0f, 0f));

                shape.SetSegment(seg, t, center, forward, up);

                if (seg == 0)
                {
                    firstPos = center;
                    firstForward = forward;
                    firstRight = right;
                    firstUp = up;
                }
                if (seg == segments - 1)
                {
                    lastPos = center;
                    lastForward = forward;
                    lastRight = right;
                    lastUp = up;
                }

                for (int s = 0; s < vertsPerRing; s++)
                {
                    int shapeIdx = s % sides;
                    float2 p2 = shape.GetPosition(t, shapeIdx);
                    float3 offset = right * (p2.x * radius) + up * (p2.y * radius);
                    float3 nrm;
                    if (closeRing)
                    {
                        nrm = MathUtility.SafeNormalize(offset, up) * normalSign;
                    }
                    else
                    {
                        nrm = up * normalSign;
                    }

                    var vert = default(TVertexType);
                    vert.position = new Vector3(center.x + offset.x, center.y + offset.y, center.z + offset.z);
                    vert.normal = new Vector3(nrm.x, nrm.y, nrm.z);
                    vert.texture = new Vector2(s * invSides, segRatio);
                    vertices[vOffset++] = vert;
                }
            }

            // Connect rings with triangles
            for (int seg = 0; seg < segments - 1; seg++)
            {
                int row0 = baseVertex + seg * vertsPerRing;
                int row1 = row0 + vertsPerRing;
                for (int q = 0; q < quadsPerRing; q++)
                {
                    int a = row0 + q;
                    int b = row0 + q + 1;
                    int c = row1 + q;
                    int d = row1 + q + 1;

                    if (!flip)
                    {
                        WriteIndex(indices, iOffset++, a);
                        WriteIndex(indices, iOffset++, b);
                        WriteIndex(indices, iOffset++, c);

                        WriteIndex(indices, iOffset++, b);
                        WriteIndex(indices, iOffset++, d);
                        WriteIndex(indices, iOffset++, c);
                    }
                    else
                    {
                        WriteIndex(indices, iOffset++, a);
                        WriteIndex(indices, iOffset++, c);
                        WriteIndex(indices, iOffset++, b);

                        WriteIndex(indices, iOffset++, b);
                        WriteIndex(indices, iOffset++, c);
                        WriteIndex(indices, iOffset++, d);
                    }
                }
            }

            // Optional start & end caps
            if (settings.CapEnds && !isClosedLoop && closeRing)
            {
                // Start cap
                float3 startCapNormal = -firstForward * normalSign;
                int startCenterIdx = vOffset;
                var startCenterVert = default(TVertexType);
                startCenterVert.position = new Vector3(firstPos.x, firstPos.y, firstPos.z);
                startCenterVert.normal = new Vector3(startCapNormal.x, startCapNormal.y, startCapNormal.z);
                startCenterVert.texture = new Vector2(0.5f, 0.5f);
                vertices[vOffset++] = startCenterVert;

                int startRingBase = vOffset;
                for (int s = 0; s < sides; s++)
                {
                    float2 p2 = shape.GetPosition(range.x, s);
                    float3 offset = firstRight * (p2.x * radius) + firstUp * (p2.y * radius);
                    var v = default(TVertexType);
                    v.position = new Vector3(firstPos.x + offset.x, firstPos.y + offset.y, firstPos.z + offset.z);
                    v.normal = new Vector3(startCapNormal.x, startCapNormal.y, startCapNormal.z);
                    v.texture = new Vector2(p2.x * 0.5f + 0.5f, p2.y * 0.5f + 0.5f);
                    vertices[vOffset++] = v;
                }

                for (int s = 0; s < sides; s++)
                {
                    int cur = startRingBase + s;
                    int next = startRingBase + ((s + 1) % sides);
                    if (!flip)
                    {
                        WriteIndex(indices, iOffset++, startCenterIdx);
                        WriteIndex(indices, iOffset++, next);
                        WriteIndex(indices, iOffset++, cur);
                    }
                    else
                    {
                        WriteIndex(indices, iOffset++, startCenterIdx);
                        WriteIndex(indices, iOffset++, cur);
                        WriteIndex(indices, iOffset++, next);
                    }
                }

                // End cap
                float3 endCapNormal = lastForward * normalSign;
                int endCenterIdx = vOffset;
                var endCenterVert = default(TVertexType);
                endCenterVert.position = new Vector3(lastPos.x, lastPos.y, lastPos.z);
                endCenterVert.normal = new Vector3(endCapNormal.x, endCapNormal.y, endCapNormal.z);
                endCenterVert.texture = new Vector2(0.5f, 0.5f);
                vertices[vOffset++] = endCenterVert;

                int endRingBase = vOffset;
                for (int s = 0; s < sides; s++)
                {
                    float2 p2 = shape.GetPosition(range.y, s);
                    float3 offset = lastRight * (p2.x * radius) + lastUp * (p2.y * radius);
                    var v = default(TVertexType);
                    v.position = new Vector3(lastPos.x + offset.x, lastPos.y + offset.y, lastPos.z + offset.z);
                    v.normal = new Vector3(endCapNormal.x, endCapNormal.y, endCapNormal.z);
                    v.texture = new Vector2(p2.x * 0.5f + 0.5f, p2.y * 0.5f + 0.5f);
                    vertices[vOffset++] = v;
                }

                for (int s = 0; s < sides; s++)
                {
                    int cur = endRingBase + s;
                    int next = endRingBase + ((s + 1) % sides);
                    if (!flip)
                    {
                        WriteIndex(indices, iOffset++, endCenterIdx);
                        WriteIndex(indices, iOffset++, cur);
                        WriteIndex(indices, iOffset++, next);
                    }
                    else
                    {
                        WriteIndex(indices, iOffset++, endCenterIdx);
                        WriteIndex(indices, iOffset++, next);
                        WriteIndex(indices, iOffset++, cur);
                    }
                }
            }
        }
    }
}
