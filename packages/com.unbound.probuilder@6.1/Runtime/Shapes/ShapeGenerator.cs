using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.ProBuilder
{
    public static class ShapeGenerator
    {
        public static ProBuilderMesh CreateShape(ShapeType shape, PivotLocation pivotType = PivotLocation.Center)
        {
            switch (shape)
            {
                case ShapeType.Cube: return GenerateCube(pivotType, Vector3.one);
                case ShapeType.Stair: return GenerateStair(pivotType, new Vector3(2f, 2.5f, 4f), 5, true);
                case ShapeType.CurvedStair: return GenerateCurvedStair(pivotType, 2f, 2.5f, 2f, 180f, 8, true);
                case ShapeType.Prism: return GeneratePrism(pivotType, Vector3.one);
                case ShapeType.Cylinder: return GenerateCylinder(pivotType, 8, 0.5f, 1f, 0, 1);
                case ShapeType.Plane: return GeneratePlane(pivotType, 10f, 10f, 3, 3, Axis.Up);
                case ShapeType.Door: return GenerateDoor(pivotType, 4f, 4f, 1f, 1f, 0.5f);
                case ShapeType.Pipe: return GeneratePipe(pivotType, 1f, 2f, 0.2f, 8, 1);
                case ShapeType.Cone: return GenerateCone(pivotType, 1f, 2f, 8);
                case ShapeType.Sprite: return GeneratePlane(pivotType, 1f, 1f, 0, 0, Axis.Backward);
                case ShapeType.Arch: return GenerateArch(pivotType, 180f, 2f, 0.5f, 1f, 6, true, true, true, true, true);
                case ShapeType.Sphere: return GenerateIcosahedron(pivotType, 0.5f, 2, true, false);
                case ShapeType.Torus: return GenerateTorus(pivotType, 12, 16, 1f, 0.3f, true, 360f, 360f, false);
                default: return GenerateCube(pivotType, Vector3.one);
            }
        }

        internal static void ApplyPivotAndBuild(ProBuilderMesh pb, List<Vector3> positions, List<Face> faces, PivotLocation pivotType, bool manualUvs = false)
        {
            if (positions.Count > 0)
            {
                var bounds = Math.GetBounds(positions);
                Vector3 shift = pivotType == PivotLocation.Center ? -bounds.center : -positions[0];
                if (shift.sqrMagnitude > 1e-10f)
                {
                    for (int i = 0; i < positions.Count; i++)
                        positions[i] += shift;
                }
            }

            if (manualUvs)
            {
                for (int i = 0; i < faces.Count; i++)
                    faces[i].manualUV = true;
            }

            var posArr = positions.ToArray();
            var faceArr = faces.ToArray();
            pb.positionsInternal = posArr;
            pb.facesInternal = faceArr;
            pb.sharedVerticesInternal = SharedVertex.GetSharedVerticesWithPositions(posArr);
            pb.ToMesh();
            pb.Refresh();
        }

        // Helper: append a CW quad (a, b, c, d) where normal = Cross(b-a, c-a)
        internal static void AddQuad(List<Vector3> pos, List<Face> faces, Vector3 a, Vector3 b, Vector3 c, Vector3 d, int smoothingGroup = 0)
        {
            if (Math.TriangleArea(a, b, c) < 1e-7f && Math.TriangleArea(a, c, d) < 1e-7f)
                return;
            int idx = pos.Count;
            pos.Add(a);
            pos.Add(b);
            pos.Add(c);
            pos.Add(d);
            var f = new Face(new[] { idx, idx + 1, idx + 2, idx, idx + 2, idx + 3 })
            {
                smoothingGroup = smoothingGroup
            };
            faces.Add(f);
        }

        internal static void AddTriangle(List<Vector3> pos, List<Face> faces, Vector3 a, Vector3 b, Vector3 c, int smoothingGroup = 0)
        {
            if (Math.TriangleArea(a, b, c) < 1e-7f)
                return;
            int idx = pos.Count;
            pos.Add(a);
            pos.Add(b);
            pos.Add(c);
            var f = new Face(new[] { idx, idx + 1, idx + 2 })
            {
                smoothingGroup = smoothingGroup
            };
            faces.Add(f);
        }

        internal static void BuildCubeGeometry(List<Vector3> pos, List<Face> faces, Vector3 size)
        {
            float hx = Mathf.Max(1e-4f, Mathf.Abs(size.x)) * 0.5f;
            float hy = Mathf.Max(1e-4f, Mathf.Abs(size.y)) * 0.5f;
            float hz = Mathf.Max(1e-4f, Mathf.Abs(size.z)) * 0.5f;

            Vector3 p000 = new Vector3(-hx, -hy, -hz);
            Vector3 p100 = new Vector3( hx, -hy, -hz);
            Vector3 p110 = new Vector3( hx,  hy, -hz);
            Vector3 p010 = new Vector3(-hx,  hy, -hz);
            Vector3 p001 = new Vector3(-hx, -hy,  hz);
            Vector3 p101 = new Vector3( hx, -hy,  hz);
            Vector3 p111 = new Vector3( hx,  hy,  hz);
            Vector3 p011 = new Vector3(-hx,  hy,  hz);

            // Front (-Z): normal (0, 0, -1)
            AddQuad(pos, faces, p000, p010, p110, p100);
            // Back (+Z): normal (0, 0, +1)
            AddQuad(pos, faces, p101, p111, p011, p001);
            // Left (-X): normal (-1, 0, 0)
            AddQuad(pos, faces, p001, p011, p010, p000);
            // Right (+X): normal (+1, 0, 0)
            AddQuad(pos, faces, p100, p110, p111, p101);
            // Top (+Y): normal (0, +1, 0)
            AddQuad(pos, faces, p010, p011, p111, p110);
            // Bottom (-Y): normal (0, -1, 0)
            AddQuad(pos, faces, p001, p000, p100, p101);
        }

        public static ProBuilderMesh GenerateCube(PivotLocation pivotType, Vector3 size)
        {
            var pb = ProBuilderMesh.Create();
            pb.gameObject.name = "Cube";
            var pos = new List<Vector3>(24);
            var faces = new List<Face>(6);
            BuildCubeGeometry(pos, faces, size);
            ApplyPivotAndBuild(pb, pos, faces, pivotType);
            return pb;
        }

        internal static void BuildPrismGeometry(List<Vector3> pos, List<Face> faces, Vector3 size)
        {
            float hx = Mathf.Max(1e-4f, Mathf.Abs(size.x)) * 0.5f;
            float hy = Mathf.Max(1e-4f, Mathf.Abs(size.y)) * 0.5f;
            float hz = Mathf.Max(1e-4f, Mathf.Abs(size.z)) * 0.5f;

            Vector3 fl = new Vector3(-hx, -hy, -hz);
            Vector3 fr = new Vector3( hx, -hy, -hz);
            Vector3 ft = new Vector3( 0f,  hy, -hz);
            Vector3 bl = new Vector3(-hx, -hy,  hz);
            Vector3 br = new Vector3( hx, -hy,  hz);
            Vector3 bt = new Vector3( 0f,  hy,  hz);

            // Front (-Z) & Back (+Z) triangles
            AddTriangle(pos, faces, fl, ft, fr);
            AddTriangle(pos, faces, br, bt, bl);
            // Bottom (-Y)
            AddQuad(pos, faces, bl, fl, fr, br);
            // Left slope
            AddQuad(pos, faces, bl, bt, ft, fl);
            // Right slope
            AddQuad(pos, faces, fr, ft, bt, br);
        }

        public static ProBuilderMesh GeneratePrism(PivotLocation pivotType, Vector3 size)
        {
            var pb = ProBuilderMesh.Create();
            pb.gameObject.name = "Prism";
            var pos = new List<Vector3>(18);
            var faces = new List<Face>(5);
            BuildPrismGeometry(pos, faces, size);
            ApplyPivotAndBuild(pb, pos, faces, pivotType);
            return pb;
        }

        internal static void BuildPlaneGeometry(List<Vector3> pos, List<Face> faces, float width, float height, int widthCuts, int heightCuts, Axis axis)
        {
            int cols = System.Math.Max(1, widthCuts + 1);
            int rows = System.Math.Max(1, heightCuts + 1);
            float w = Mathf.Max(1e-4f, Mathf.Abs(width));
            float h = Mathf.Max(1e-4f, Mathf.Abs(height));

            Vector3 uDir, vDir;
            switch (axis)
            {
                case Axis.Right: uDir = Vector3.forward; vDir = Vector3.up; break;
                case Axis.Left: uDir = Vector3.back; vDir = Vector3.up; break;
                case Axis.Down: uDir = Vector3.right; vDir = Vector3.back; break;
                case Axis.Forward: uDir = Vector3.left; vDir = Vector3.up; break;
                case Axis.Backward: uDir = Vector3.right; vDir = Vector3.up; break;
                case Axis.Up:
                default: uDir = Vector3.right; vDir = Vector3.forward; break;
            }

            for (int r = 0; r < rows; r++)
            {
                float v0 = ((float)r / rows - 0.5f) * h;
                float v1 = ((float)(r + 1) / rows - 0.5f) * h;
                for (int c = 0; c < cols; c++)
                {
                    float u0 = ((float)c / cols - 0.5f) * w;
                    float u1 = ((float)(c + 1) / cols - 0.5f) * w;

                    Vector3 p00 = uDir * u0 + vDir * v0;
                    Vector3 p10 = uDir * u1 + vDir * v0;
                    Vector3 p11 = uDir * u1 + vDir * v1;
                    Vector3 p01 = uDir * u0 + vDir * v1;
                    // CW when viewed from +normal: p00 -> p01 -> p11 -> p10 gives Cross(vDir, uDir)
                    // Check: for Axis.Up (uDir=right, vDir=forward), Cross(forward, right) = +up!
                    AddQuad(pos, faces, p00, p01, p11, p10);
                }
            }
        }

        public static ProBuilderMesh GeneratePlane(PivotLocation pivotType, float width, float height, int widthCuts, int heightCuts, Axis axis)
        {
            var pb = ProBuilderMesh.Create();
            pb.gameObject.name = "Plane";
            int quadCount = System.Math.Max(1, widthCuts + 1) * System.Math.Max(1, heightCuts + 1);
            var pos = new List<Vector3>(quadCount * 4);
            var faces = new List<Face>(quadCount);
            BuildPlaneGeometry(pos, faces, width, height, widthCuts, heightCuts, axis);
            ApplyPivotAndBuild(pb, pos, faces, pivotType);
            return pb;
        }

        internal static void BuildCylinderGeometry(List<Vector3> pos, List<Face> faces, int axisDivisions, float radius, float height, int heightCuts, int smoothing)
        {
            int sides = System.Math.Max(3, axisDivisions);
            int rings = System.Math.Max(1, heightCuts + 1);
            float r = Mathf.Max(1e-4f, Mathf.Abs(radius));
            float h = Mathf.Max(1e-4f, Mathf.Abs(height));
            int sg = smoothing < 0 ? 1 : smoothing;

            var ringX = new float[sides];
            var ringZ = new float[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = (2f * Mathf.PI * i) / sides;
                ringX[i] = Mathf.Cos(a) * r;
                ringZ[i] = Mathf.Sin(a) * r;
            }

            // Side quads (angle increases CCW from +X to +Z, so outward normal points radially out)
            for (int y = 0; y < rings; y++)
            {
                float y0 = ((float)y / rings - 0.5f) * h;
                float y1 = ((float)(y + 1) / rings - 0.5f) * h;
                for (int i = 0; i < sides; i++)
                {
                    int next = (i + 1) % sides;
                    Vector3 b0 = new Vector3(ringX[i], y0, ringZ[i]);
                    Vector3 b1 = new Vector3(ringX[next], y0, ringZ[next]);
                    Vector3 t1 = new Vector3(ringX[next], y1, ringZ[next]);
                    Vector3 t0 = new Vector3(ringX[i], y1, ringZ[i]);
                    // Outward normal: Cross(b1-b0, t0-b0) points outward? Check i=0(1,0,0), next=(0,0,1):
                    // b1-b0 = (-1,0,1), t0-b0 = (0,1,0). Cross((-1,0,1),(0,1,0)) = (-1,0,-1) INWARD!
                    // So CW outward is (b0, t0, t1, b1) -> Cross((0,1,0), (-1,0,1)) = (+1,0,+1) OUTWARD!
                    AddQuad(pos, faces, b0, t0, t1, b1, sg);
                }
            }

            // Top cap (+Y) and Bottom cap (-Y) as triangle fans inside single faces or individual tris
            float topY = h * 0.5f;
            float botY = -h * 0.5f;

            // Top cap face
            int topCenter = pos.Count;
            pos.Add(new Vector3(0f, topY, 0f));
            var topIdx = new int[sides * 3];
            for (int i = 0; i < sides; i++)
                pos.Add(new Vector3(ringX[i], topY, ringZ[i]));
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                // Cross(p_next - center, p_i - center) -> for (0,0,1) x (1,0,0) = (0,+1,0) = +Y!
                topIdx[i * 3] = topCenter;
                topIdx[i * 3 + 1] = topCenter + 1 + next;
                topIdx[i * 3 + 2] = topCenter + 1 + i;
            }
            faces.Add(new Face(topIdx) { smoothingGroup = 0 });

            // Bottom cap face
            int botCenter = pos.Count;
            pos.Add(new Vector3(0f, botY, 0f));
            var botIdx = new int[sides * 3];
            for (int i = 0; i < sides; i++)
                pos.Add(new Vector3(ringX[i], botY, ringZ[i]));
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                botIdx[i * 3] = botCenter;
                botIdx[i * 3 + 1] = botCenter + 1 + i;
                botIdx[i * 3 + 2] = botCenter + 1 + next;
            }
            faces.Add(new Face(botIdx) { smoothingGroup = 0 });
        }

        public static ProBuilderMesh GenerateCylinder(PivotLocation pivotType, int axisDivisions, float radius, float height, int heightCuts, int smoothing = -1)
        {
            var pb = ProBuilderMesh.Create();
            pb.gameObject.name = "Cylinder";
            var pos = new List<Vector3>();
            var faces = new List<Face>();
            BuildCylinderGeometry(pos, faces, axisDivisions, radius, height, heightCuts, smoothing);
            ApplyPivotAndBuild(pb, pos, faces, pivotType);
            return pb;
        }

        internal static void BuildConeGeometry(List<Vector3> pos, List<Face> faces, float radius, float height, int subdivAxis, bool smooth = true)
        {
            int sides = System.Math.Max(3, subdivAxis);
            float r = Mathf.Max(1e-4f, Mathf.Abs(radius));
            float h = Mathf.Max(1e-4f, Mathf.Abs(height));
            float botY = -h * 0.5f;
            float topY = h * 0.5f;
            int sg = smooth ? 1 : 0;

            Vector3 apex = new Vector3(0f, topY, 0f);
            var ring = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = (2f * Mathf.PI * i) / sides;
                ring[i] = new Vector3(Mathf.Cos(a) * r, botY, Mathf.Sin(a) * r);
            }

            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                AddTriangle(pos, faces, ring[i], apex, ring[next], sg);
            }

            // Bottom cap
            int botCenter = pos.Count;
            pos.Add(new Vector3(0f, botY, 0f));
            for (int i = 0; i < sides; i++) pos.Add(ring[i]);
            var botIdx = new int[sides * 3];
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                botIdx[i * 3] = botCenter;
                botIdx[i * 3 + 1] = botCenter + 1 + i;
                botIdx[i * 3 + 2] = botCenter + 1 + next;
            }
            faces.Add(new Face(botIdx) { smoothingGroup = 0 });
        }

        public static ProBuilderMesh GenerateCone(PivotLocation pivotType, float radius, float height, int subdivAxis)
        {
            var pb = ProBuilderMesh.Create();
            pb.gameObject.name = "Cone";
            var pos = new List<Vector3>();
            var faces = new List<Face>();
            BuildConeGeometry(pos, faces, radius, height, subdivAxis);
            ApplyPivotAndBuild(pb, pos, faces, pivotType);
            return pb;
        }

        internal static void BuildIcosahedronGeometry(List<Vector3> pos, List<Face> faces, float radius, int subdivisions, bool smooth = true)
        {
            float r = Mathf.Max(1e-4f, Mathf.Abs(radius));
            int subs = Math.Clamp(subdivisions, 0, 4);
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;

            var baseVerts = new Vector3[]
            {
                new Vector3(-1,  t,  0).normalized, new Vector3( 1,  t,  0).normalized,
                new Vector3(-1, -t,  0).normalized, new Vector3( 1, -t,  0).normalized,
                new Vector3( 0, -1,  t).normalized, new Vector3( 0,  1,  t).normalized,
                new Vector3( 0, -1, -t).normalized, new Vector3( 0,  1, -t).normalized,
                new Vector3( t,  0, -1).normalized, new Vector3( t,  0,  1).normalized,
                new Vector3(-t,  0, -1).normalized, new Vector3(-t,  0,  1).normalized
            };

            // 20 outward CW triangles
            int[] baseTris =
            {
                0, 5, 11,  0, 1, 5,   0, 7, 1,   0, 10, 7,  0, 11, 10,
                1, 9, 5,   5, 4, 11,  11, 2, 10, 10, 6, 7,  7, 8, 1,
                3, 4, 9,   3, 2, 4,   3, 6, 2,   3, 8, 6,   3, 9, 8,
                4, 5, 9,   2, 11, 4,  6, 10, 2,  8, 7, 6,   9, 1, 8
            };

            var tris = new List<(Vector3 a, Vector3 b, Vector3 c)>(20);
            for (int i = 0; i < baseTris.Length; i += 3)
            {
                var a = baseVerts[baseTris[i]];
                var b = baseVerts[baseTris[i + 1]];
                var c = baseVerts[baseTris[i + 2]];
                // Guarantee outward normal
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c) < 0f)
                    tris.Add((a, c, b));
                else
                    tris.Add((a, b, c));
            }

            for (int s = 0; s < subs; s++)
            {
                var next = new List<(Vector3, Vector3, Vector3)>(tris.Count * 4);
                for (int i = 0; i < tris.Count; i++)
                {
                    var (a, b, c) = tris[i];
                    Vector3 ab = ((a + b) * 0.5f).normalized;
                    Vector3 bc = ((b + c) * 0.5f).normalized;
                    Vector3 ca = ((c + a) * 0.5f).normalized;
                    next.Add((a, ab, ca));
                    next.Add((b, bc, ab));
                    next.Add((c, ca, bc));
                    next.Add((ab, bc, ca));
                }
                tris = next;
            }

            int sg = smooth ? 1 : 0;
            for (int i = 0; i < tris.Count; i++)
            {
                var (a, b, c) = tris[i];
                AddTriangle(pos, faces, a * r, b * r, c * r, sg);
            }
        }

        public static ProBuilderMesh GenerateIcosahedron(PivotLocation pivotType, float radius, int subdivisions, bool weldVertices = true, bool manualUvs = true)
        {
            var pb = ProBuilderMesh.Create();
            pb.gameObject.name = "Sphere";
            var pos = new List<Vector3>();
            var faces = new List<Face>();
            BuildIcosahedronGeometry(pos, faces, radius, subdivisions, smooth: true);
            ApplyPivotAndBuild(pb, pos, faces, pivotType, manualUvs: false);
            if (manualUvs)
            {
                for (int i = 0; i < pb.facesInternal.Length; i++)
                    pb.facesInternal[i].manualUV = true;
            }
            return pb;
        }

        internal static void BuildTorusGeometry(
            List<Vector3> pos, List<Face> faces,
            int rows, int columns, float innerRadius, float outerRadius,
            bool smooth, float horizontalCircumference, float verticalCircumference)
        {
            int rSegs = System.Math.Max(3, rows);
            int cSegs = System.Math.Max(3, columns);
            float tubeR = Mathf.Max(1e-3f, Mathf.Abs(outerRadius));
            float majorR = Mathf.Max(tubeR + 1e-3f, Mathf.Abs(innerRadius));
            float hSpan = Mathf.Clamp(horizontalCircumference, 1f, 360f) * Mathf.Deg2Rad;
            float vSpan = Mathf.Clamp(verticalCircumference, 1f, 360f) * Mathf.Deg2Rad;
            int sg = smooth ? 1 : 0;

            Vector3 Eval(int c, int r)
            {
                float u = (float)c / cSegs * hSpan;
                float v = (float)r / rSegs * vSpan;
                float cosU = Mathf.Cos(u), sinU = Mathf.Sin(u);
                float cosV = Mathf.Cos(v), sinV = Mathf.Sin(v);
                float ringR = majorR + tubeR * cosV;
                return new Vector3(ringR * cosU, tubeR * sinV, ringR * sinU);
            }

            for (int c = 0; c < cSegs; c++)
            {
                for (int r = 0; r < rSegs; r++)
                {
                    Vector3 p00 = Eval(c, r);
                    Vector3 p10 = Eval(c + 1, r);
                    Vector3 p11 = Eval(c + 1, r + 1);
                    Vector3 p01 = Eval(c, r + 1);
                    // Verify outward winding away from ring center
                    float uMid = ((c + 0.5f) / cSegs) * hSpan;
                    Vector3 ringCenter = new Vector3(majorR * Mathf.Cos(uMid), 0f, majorR * Mathf.Sin(uMid));
                    Vector3 quadCenter = (p00 + p10 + p11 + p01) * 0.25f;
                    if (Vector3.Dot(Vector3.Cross(p01 - p00, p11 - p00), quadCenter - ringCenter) >= 0f)
                        AddQuad(pos, faces, p00, p01, p11, p10, sg);
                    else
                        AddQuad(pos, faces, p00, p10, p11, p01, sg);
                }
            }
        }

        public static ProBuilderMesh GenerateTorus(
            PivotLocation pivotType, int rows, int columns,
            float innerRadius, float outerRadius, bool smooth,
            float horizontalCircumference, float verticalCircumference, bool manualUvs = false)
        {
            var pb = ProBuilderMesh.Create();
            pb.gameObject.name = "Torus";
            var pos = new List<Vector3>();
            var faces = new List<Face>();
            BuildTorusGeometry(pos, faces, rows, columns, innerRadius, outerRadius, smooth, horizontalCircumference, verticalCircumference);
            ApplyPivotAndBuild(pb, pos, faces, pivotType, manualUvs: false);
            if (manualUvs)
            {
                for (int i = 0; i < pb.facesInternal.Length; i++)
                    pb.facesInternal[i].manualUV = true;
            }
            return pb;
        }

        internal static void BuildArchGeometry(
            List<Vector3> pos, List<Face> faces,
            float angle, float radius, float width, float depth, int radialCuts,
            bool insideFaces, bool outsideFaces, bool frontFaces, bool backFaces, bool endCaps, bool smooth = false)
        {
            int segs = System.Math.Max(2, radialCuts);
            float angRad = Mathf.Clamp(angle, 1f, 360f) * Mathf.Deg2Rad;
            float outerR = Mathf.Max(0.01f, Mathf.Abs(radius));
            float thick = Mathf.Clamp(Mathf.Abs(width), 0.005f, outerR * 0.95f);
            float innerR = outerR - thick;
            float hz = Mathf.Max(0.01f, Mathf.Abs(depth)) * 0.5f;
            int sg = smooth ? 1 : 0;

            for (int i = 0; i < segs; i++)
            {
                float a0 = (float)i / segs * angRad;
                float a1 = (float)(i + 1) / segs * angRad;
                float c0 = Mathf.Cos(a0), s0 = Mathf.Sin(a0);
                float c1 = Mathf.Cos(a1), s1 = Mathf.Sin(a1);

                Vector3 fi0 = new Vector3(innerR * c0, innerR * s0, -hz);
                Vector3 fo0 = new Vector3(outerR * c0, outerR * s0, -hz);
                Vector3 fi1 = new Vector3(innerR * c1, innerR * s1, -hz);
                Vector3 fo1 = new Vector3(outerR * c1, outerR * s1, -hz);

                Vector3 bi0 = new Vector3(innerR * c0, innerR * s0,  hz);
                Vector3 bo0 = new Vector3(outerR * c0, outerR * s0,  hz);
                Vector3 bi1 = new Vector3(innerR * c1, innerR * s1,  hz);
                Vector3 bo1 = new Vector3(outerR * c1, outerR * s1,  hz);

                if (frontFaces) AddQuad(pos, faces, fi0, fi1, fo1, fo0);
                if (backFaces)  AddQuad(pos, faces, bo0, bo1, bi1, bi0);
                if (outsideFaces) AddQuad(pos, faces, fo0, fo1, bo1, bo0, sg);
                if (insideFaces)  AddQuad(pos, faces, bi0, bi1, fi1, fi0, sg);

                if (endCaps && angRad < 2f * Mathf.PI - 1e-3f)
                {
                    if (i == 0) AddQuad(pos, faces, fi0, fo0, bo0, bi0);
                    if (i == segs - 1) AddQuad(pos, faces, fo1, fi1, bi1, bo1);
                }
            }
        }

        public static ProBuilderMesh GenerateArch(
            PivotLocation pivotType, float angle, float radius, float width, float depth, int radialCuts,
            bool insideFaces, bool outsideFaces, bool frontFaces, bool backFaces, bool endCaps)
        {
            var pb = ProBuilderMesh.Create();
            pb.gameObject.name = "Arch";
            var pos = new List<Vector3>();
            var faces = new List<Face>();
            BuildArchGeometry(pos, faces, angle, radius, width, depth, radialCuts, insideFaces, outsideFaces, frontFaces, backFaces, endCaps);
            ApplyPivotAndBuild(pb, pos, faces, pivotType);
            return pb;
        }

        internal static void BuildStairGeometry(List<Vector3> pos, List<Face> faces, Vector3 size, int steps, bool buildSides)
        {
            int n = System.Math.Max(1, steps);
            float w = Mathf.Max(1e-3f, Mathf.Abs(size.x));
            float h = Mathf.Max(1e-3f, Mathf.Abs(size.y));
            float d = Mathf.Max(1e-3f, Mathf.Abs(size.z));
            float stepH = h / n;
            float stepD = d / n;
            float hx = w * 0.5f;

            for (int i = 0; i < n; i++)
            {
                float y0 = i * stepH;
                float y1 = (i + 1) * stepH;
                float z0 = i * stepD;
                float z1 = (i + 1) * stepD;

                // Riser (-Z face)
                AddQuad(pos, faces, new Vector3(-hx, y0, z0), new Vector3(-hx, y1, z0), new Vector3(hx, y1, z0), new Vector3(hx, y0, z0));
                // Tread (+Y face)
                AddQuad(pos, faces, new Vector3(-hx, y1, z0), new Vector3(-hx, y1, z1), new Vector3(hx, y1, z1), new Vector3(hx, y1, z0));

                if (buildSides)
                {
                    // Left (-X) & Right (+X) step sides down to y=0
                    AddQuad(pos, faces, new Vector3(-hx, 0f, z1), new Vector3(-hx, y1, z1), new Vector3(-hx, y1, z0), new Vector3(-hx, 0f, z0));
                    AddQuad(pos, faces, new Vector3( hx, 0f, z0), new Vector3( hx, y1, z0), new Vector3( hx, y1, z1), new Vector3( hx, 0f, z1));
                }
            }

            if (buildSides)
            {
                // Back (+Z) & Bottom (-Y)
                AddQuad(pos, faces, new Vector3(hx, 0f, d), new Vector3(hx, h, d), new Vector3(-hx, h, d), new Vector3(-hx, 0f, d));
                AddQuad(pos, faces, new Vector3(-hx, 0f, d), new Vector3(-hx, 0f, 0f), new Vector3(hx, 0f, 0f), new Vector3(hx, 0f, d));
            }
        }

        public static ProBuilderMesh GenerateStair(PivotLocation pivotType, Vector3 size, int steps, bool buildSides)
        {
            var pb = ProBuilderMesh.Create();
            pb.gameObject.name = "Stairs";
            var pos = new List<Vector3>();
            var faces = new List<Face>();
            BuildStairGeometry(pos, faces, size, steps, buildSides);
            ApplyPivotAndBuild(pb, pos, faces, pivotType);
            return pb;
        }

        internal static void BuildCurvedStairGeometry(List<Vector3> pos, List<Face> faces, float stairWidth, float height, float innerRadius, float circumference, int steps, bool buildSides)
        {
            int n = System.Math.Max(2, steps);
            float rIn = Mathf.Max(0.01f, Mathf.Abs(innerRadius));
            float rOut = rIn + Mathf.Max(0.01f, Mathf.Abs(stairWidth));
            float h = Mathf.Max(0.01f, Mathf.Abs(height));
            float totalAngle = Mathf.Clamp(Mathf.Abs(circumference), 5f, 360f) * Mathf.Deg2Rad;
            float sign = circumference < 0f ? -1f : 1f;
            float stepH = h / n;

            for (int i = 0; i < n; i++)
            {
                float a0 = sign * (float)i / n * totalAngle;
                float a1 = sign * (float)(i + 1) / n * totalAngle;
                float y0 = i * stepH;
                float y1 = (i + 1) * stepH;

                Vector3 i00 = new Vector3(rIn * Mathf.Cos(a0), y0, rIn * Mathf.Sin(a0));
                Vector3 o00 = new Vector3(rOut * Mathf.Cos(a0), y0, rOut * Mathf.Sin(a0));
                Vector3 i01 = new Vector3(rIn * Mathf.Cos(a0), y1, rIn * Mathf.Sin(a0));
                Vector3 o01 = new Vector3(rOut * Mathf.Cos(a0), y1, rOut * Mathf.Sin(a0));
                Vector3 i11 = new Vector3(rIn * Mathf.Cos(a1), y1, rIn * Mathf.Sin(a1));
                Vector3 o11 = new Vector3(rOut * Mathf.Cos(a1), y1, rOut * Mathf.Sin(a1));

                // Tread (+Y)
                if (sign >= 0f)
                {
                    AddQuad(pos, faces, i01, i11, o11, o01);
                    AddQuad(pos, faces, i00, i01, o01, o00);
                }
                else
                {
                    AddQuad(pos, faces, o01, o11, i11, i01);
                    AddQuad(pos, faces, o00, o01, i01, i00);
                }

                if (buildSides)
                {
                    Vector3 iBase0 = new Vector3(i00.x, 0f, i00.z);
                    Vector3 iBase1 = new Vector3(i11.x, 0f, i11.z);
                    Vector3 oBase0 = new Vector3(o00.x, 0f, o00.z);
                    Vector3 oBase1 = new Vector3(o11.x, 0f, o11.z);
                    if (sign >= 0f)
                    {
                        AddQuad(pos, faces, oBase0, o01, o11, oBase1);
                        AddQuad(pos, faces, iBase1, i11, i01, iBase0);
                        AddQuad(pos, faces, oBase0, oBase1, iBase1, iBase0);
                    }
                    else
                    {
                        AddQuad(pos, faces, oBase1, o11, o01, oBase0);
                        AddQuad(pos, faces, iBase0, i01, i11, iBase1);
                        AddQuad(pos, faces, iBase0, iBase1, oBase1, oBase0);
                    }
                }
            }
        }

        public static ProBuilderMesh GenerateCurvedStair(PivotLocation pivotType, float stairWidth, float height, float innerRadius, float circumference, int steps, bool buildSides)
        {
            var pb = ProBuilderMesh.Create();
            pb.gameObject.name = "CurvedStairs";
            var pos = new List<Vector3>();
            var faces = new List<Face>();
            BuildCurvedStairGeometry(pos, faces, stairWidth, height, innerRadius, circumference, steps, buildSides);
            ApplyPivotAndBuild(pb, pos, faces, pivotType);
            return pb;
        }

        internal static void BuildPipeGeometry(List<Vector3> pos, List<Face> faces, float radius, float height, float thickness, int subdivAxis, int subdivHeight, bool smooth = true)
        {
            int sides = System.Math.Max(3, subdivAxis);
            int rings = System.Math.Max(1, subdivHeight + 1);
            float rOut = Mathf.Max(0.01f, Mathf.Abs(radius));
            float thick = Mathf.Clamp(Mathf.Abs(thickness), 0.002f, rOut * 0.95f);
            float rIn = rOut - thick;
            float h = Mathf.Max(0.01f, Mathf.Abs(height));
            int sg = smooth ? 1 : 0;

            var cos = new float[sides];
            var sin = new float[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = (2f * Mathf.PI * i) / sides;
                cos[i] = Mathf.Cos(a);
                sin[i] = Mathf.Sin(a);
            }

            for (int y = 0; y < rings; y++)
            {
                float y0 = ((float)y / rings - 0.5f) * h;
                float y1 = ((float)(y + 1) / rings - 0.5f) * h;
                for (int i = 0; i < sides; i++)
                {
                    int next = (i + 1) % sides;
                    // Outer wall
                    AddQuad(pos, faces,
                        new Vector3(rOut * cos[i], y0, rOut * sin[i]),
                        new Vector3(rOut * cos[i], y1, rOut * sin[i]),
                        new Vector3(rOut * cos[next], y1, rOut * sin[next]),
                        new Vector3(rOut * cos[next], y0, rOut * sin[next]), sg);
                    // Inner wall
                    AddQuad(pos, faces,
                        new Vector3(rIn * cos[next], y0, rIn * sin[next]),
                        new Vector3(rIn * cos[next], y1, rIn * sin[next]),
                        new Vector3(rIn * cos[i], y1, rIn * sin[i]),
                        new Vector3(rIn * cos[i], y0, rIn * sin[i]), sg);
                }
            }

            float topY = h * 0.5f;
            float botY = -h * 0.5f;
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                // Top ring (+Y)
                AddQuad(pos, faces,
                    new Vector3(rIn * cos[i], topY, rIn * sin[i]),
                    new Vector3(rIn * cos[next], topY, rIn * sin[next]),
                    new Vector3(rOut * cos[next], topY, rOut * sin[next]),
                    new Vector3(rOut * cos[i], topY, rOut * sin[i]));
                // Bottom ring (-Y)
                AddQuad(pos, faces,
                    new Vector3(rOut * cos[i], botY, rOut * sin[i]),
                    new Vector3(rOut * cos[next], botY, rOut * sin[next]),
                    new Vector3(rIn * cos[next], botY, rIn * sin[next]),
                    new Vector3(rIn * cos[i], botY, rIn * sin[i]));
            }
        }

        public static ProBuilderMesh GeneratePipe(PivotLocation pivotType, float radius, float height, float thickness, int subdivAxis, int subdivHeight)
        {
            var pb = ProBuilderMesh.Create();
            pb.gameObject.name = "Pipe";
            var pos = new List<Vector3>();
            var faces = new List<Face>();
            BuildPipeGeometry(pos, faces, radius, height, thickness, subdivAxis, subdivHeight);
            ApplyPivotAndBuild(pb, pos, faces, pivotType);
            return pb;
        }

        internal static void BuildDoorGeometry(List<Vector3> pos, List<Face> faces, float totalWidth, float totalHeight, float ledgeHeight, float legWidth, float depth)
        {
            float w = Mathf.Max(0.05f, Mathf.Abs(totalWidth));
            float h = Mathf.Max(0.05f, Mathf.Abs(totalHeight));
            float lw = Mathf.Clamp(Mathf.Abs(legWidth), 0.01f, w * 0.45f);
            float lh = Mathf.Clamp(Mathf.Abs(ledgeHeight), 0.01f, h * 0.9f);
            float d = Mathf.Max(0.01f, Mathf.Abs(depth));
            float hx = w * 0.5f;
            float hz = d * 0.5f;
            float openH = h - lh;

            // Left leg, right leg, top lintel (3 boxes forming clean door frame)
            void AddBox(float x0, float x1, float y0, float y1, float z0, float z1)
            {
                Vector3 p000 = new Vector3(x0, y0, z0), p100 = new Vector3(x1, y0, z0);
                Vector3 p110 = new Vector3(x1, y1, z0), p010 = new Vector3(x0, y1, z0);
                Vector3 p001 = new Vector3(x0, y0, z1), p101 = new Vector3(x1, y0, z1);
                Vector3 p111 = new Vector3(x1, y1, z1), p011 = new Vector3(x0, y1, z1);
                AddQuad(pos, faces, p000, p010, p110, p100);
                AddQuad(pos, faces, p101, p111, p011, p001);
                AddQuad(pos, faces, p001, p011, p010, p000);
                AddQuad(pos, faces, p100, p110, p111, p101);
                AddQuad(pos, faces, p010, p011, p111, p110);
                AddQuad(pos, faces, p001, p000, p100, p101);
            }

            AddBox(-hx, -hx + lw, 0f, openH, -hz, hz);
            AddBox(hx - lw, hx, 0f, openH, -hz, hz);
            AddBox(-hx, hx, openH, h, -hz, hz);
        }

        public static ProBuilderMesh GenerateDoor(PivotLocation pivotType, float totalWidth, float totalHeight, float ledgeHeight, float legWidth, float depth)
        {
            var pb = ProBuilderMesh.Create();
            pb.gameObject.name = "Door";
            var pos = new List<Vector3>();
            var faces = new List<Face>();
            BuildDoorGeometry(pos, faces, totalWidth, totalHeight, ledgeHeight, legWidth, depth);
            ApplyPivotAndBuild(pb, pos, faces, pivotType);
            return pb;
        }
    }
}
