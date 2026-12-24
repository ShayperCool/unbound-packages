using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.ProBuilder.Csg
{
    internal struct Vertex
    {
        public Vector3 position;
        public Vector3 normal;
        public Vector2 uv;
        public Color color;

        public Vertex(Vector3 pos, Vector3 norm, Vector2 uv, Color col)
        {
            position = pos;
            normal = norm;
            this.uv = uv;
            color = col;
        }

        public void Flip() => normal = -normal;

        public static Vertex Interpolate(Vertex a, Vertex b, float t)
        {
            return new Vertex(
                Vector3.Lerp(a.position, b.position, t),
                Vector3.Lerp(a.normal, b.normal, t).normalized,
                Vector2.Lerp(a.uv, b.uv, t),
                Color.Lerp(a.color, b.color, t)
            );
        }
    }

    internal sealed class Plane
    {
        public Vector3 normal;
        public float w;

        public Plane(Vector3 a, Vector3 b, Vector3 c)
        {
            normal = Vector3.Cross(b - a, c - a).normalized;
            w = Vector3.Dot(normal, a);
        }

        public Plane(Vector3 n, float w)
        {
            normal = n;
            this.w = w;
        }

        public Plane Clone() => new Plane(normal, w);
        public void Flip() { normal = -normal; w = -w; }

        public bool Valid() => normal.sqrMagnitude > 1e-8f;

        public void SplitPolygon(Polygon poly, List<Polygon> coplanarFront, List<Polygon> coplanarBack, List<Polygon> front, List<Polygon> back)
        {
            const float eps = 1e-5f;
            const int COPLANAR = 0, FRONT = 1, BACK = 2, SPANNING = 3;

            int polyType = 0;
            int n = poly.vertices.Count;
            var types = new int[n];
            for (int i = 0; i < n; i++)
            {
                float t = Vector3.Dot(normal, poly.vertices[i].position) - w;
                int type = t < -eps ? BACK : (t > eps ? FRONT : COPLANAR);
                polyType |= type;
                types[i] = type;
            }

            switch (polyType)
            {
                case COPLANAR:
                    if (Vector3.Dot(normal, poly.plane.normal) > 0f) coplanarFront.Add(poly);
                    else coplanarBack.Add(poly);
                    break;
                case FRONT:
                    front.Add(poly);
                    break;
                case BACK:
                    back.Add(poly);
                    break;
                case SPANNING:
                    var f = new List<Vertex>();
                    var b = new List<Vertex>();
                    for (int i = 0; i < n; i++)
                    {
                        int j = (i + 1) % n;
                        int ti = types[i], tj = types[j];
                        var vi = poly.vertices[i];
                        var vj = poly.vertices[j];
                        if (ti != BACK) f.Add(vi);
                        if (ti != FRONT) b.Add(vi);
                        if ((ti | tj) == SPANNING)
                        {
                            float denom = Vector3.Dot(normal, vj.position - vi.position);
                            float t = Mathf.Abs(denom) > 1e-8f ? (w - Vector3.Dot(normal, vi.position)) / denom : 0.5f;
                            var v = Vertex.Interpolate(vi, vj, Mathf.Clamp01(t));
                            f.Add(v);
                            b.Add(v);
                        }
                    }
                    if (f.Count >= 3) front.Add(new Polygon(f, poly.material));
                    if (b.Count >= 3) back.Add(new Polygon(b, poly.material));
                    break;
            }
        }
    }

    internal sealed class Polygon
    {
        public List<Vertex> vertices;
        public Plane plane;
        public Material material;

        public Polygon(List<Vertex> list, Material mat)
        {
            vertices = list;
            plane = new Plane(list[0].position, list[1].position, list[2].position);
            material = mat;
        }

        public void Flip()
        {
            vertices.Reverse();
            for (int i = 0; i < vertices.Count; i++)
            {
                var v = vertices[i];
                v.Flip();
                vertices[i] = v;
            }
            plane.Flip();
        }
    }

    internal sealed class Node
    {
        public List<Polygon> polygons = new List<Polygon>();
        public Node front;
        public Node back;
        public Plane plane;

        public Node() { }

        public Node(List<Polygon> list)
        {
            Build(list);
        }

        public void Invert()
        {
            for (int i = 0; i < polygons.Count; i++)
                polygons[i].Flip();
            plane?.Flip();
            front?.Invert();
            back?.Invert();
            var tmp = front;
            front = back;
            back = tmp;
        }

        public List<Polygon> ClipPolygons(List<Polygon> list)
        {
            if (plane == null) return new List<Polygon>(list);
            var listFront = new List<Polygon>();
            var listBack = new List<Polygon>();
            for (int i = 0; i < list.Count; i++)
                plane.SplitPolygon(list[i], listFront, listBack, listFront, listBack);
            if (front != null) listFront = front.ClipPolygons(listFront);
            listBack = back != null ? back.ClipPolygons(listBack) : new List<Polygon>();
            listFront.AddRange(listBack);
            return listFront;
        }

        public void ClipTo(Node other)
        {
            polygons = other.ClipPolygons(polygons);
            front?.ClipTo(other);
            back?.ClipTo(other);
        }

        public List<Polygon> AllPolygons()
        {
            var list = new List<Polygon>(polygons);
            if (front != null) list.AddRange(front.AllPolygons());
            if (back != null) list.AddRange(back.AllPolygons());
            return list;
        }

        public void Build(List<Polygon> list)
        {
            if (list == null || list.Count == 0) return;
            if (plane == null || !plane.Valid())
            {
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i].plane.Valid())
                    {
                        plane = list[i].plane.Clone();
                        break;
                    }
                }
            }
            if (plane == null || !plane.Valid()) return;

            var listFront = new List<Polygon>();
            var listBack = new List<Polygon>();
            for (int i = 0; i < list.Count; i++)
                plane.SplitPolygon(list[i], polygons, polygons, listFront, listBack);

            if (listFront.Count > 0)
            {
                if (front == null) front = new Node();
                front.Build(listFront);
            }
            if (listBack.Count > 0)
            {
                if (back == null) back = new Node();
                back.Build(listBack);
            }
        }
    }

    internal sealed class Model
    {
        public Mesh mesh;
        public List<Material> materials;

        public Model(GameObject go)
        {
            var mf = go.GetComponent<MeshFilter>();
            var mr = go.GetComponent<MeshRenderer>();
            mesh = mf != null ? mf.sharedMesh : null;
            materials = mr != null ? new List<Material>(mr.sharedMaterials) : new List<Material>();
        }

        public Model(List<Polygon> polygons)
        {
            var positions = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var colors = new List<Color>();
            var submeshMap = new Dictionary<Material, List<int>>();
            var matList = new List<Material>();
            var nullMatTris = new List<int>();

            for (int p = 0; p < polygons.Count; p++)
            {
                var poly = polygons[p];
                if (poly.vertices.Count < 3) continue;
                List<int> tris;
                if (poly.material == null)
                {
                    tris = nullMatTris;
                }
                else
                {
                    if (!submeshMap.TryGetValue(poly.material, out tris))
                    {
                        tris = new List<int>();
                        submeshMap[poly.material] = tris;
                        matList.Add(poly.material);
                    }
                }

                int baseIdx = positions.Count;
                for (int i = 0; i < poly.vertices.Count; i++)
                {
                    var v = poly.vertices[i];
                    positions.Add(v.position);
                    normals.Add(v.normal);
                    uvs.Add(v.uv);
                    colors.Add(v.color);
                }
                for (int i = 2; i < poly.vertices.Count; i++)
                {
                    tris.Add(baseIdx);
                    tris.Add(baseIdx + i - 1);
                    tris.Add(baseIdx + i);
                }
            }

            mesh = new Mesh();
            if (positions.Count > 65535)
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);

            if (nullMatTris.Count > 0)
            {
                matList.Add(null);
            }

            materials = matList;
            mesh.subMeshCount = System.Math.Max(1, matList.Count);
            int subIdx = 0;
            for (int i = 0; i < matList.Count; i++)
            {
                var m = matList[i];
                var tris = m != null ? submeshMap[m] : nullMatTris;
                mesh.SetTriangles(tris, subIdx++);
            }
            mesh.RecalculateBounds();
        }

        public List<Polygon> ToPolygons(Transform transform)
        {
            var polys = new List<Polygon>();
            if (mesh == null) return polys;
            var verts = mesh.vertices;
            var norms = mesh.normals;
            var uvs = mesh.uv;
            var cols = mesh.colors;
            bool hasNorm = norms != null && norms.Length == verts.Length;
            bool hasUv = uvs != null && uvs.Length == verts.Length;
            bool hasCol = cols != null && cols.Length == verts.Length;

            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var mat = s < materials.Count ? materials[s] : null;
                var tris = mesh.GetTriangles(s);
                for (int i = 0; i + 2 < tris.Length; i += 3)
                {
                    var list = new List<Vertex>(3);
                    for (int k = 0; k < 3; k++)
                    {
                        int idx = tris[i + k];
                        Vector3 pos = transform != null ? transform.TransformPoint(verts[idx]) : verts[idx];
                        Vector3 n = hasNorm ? (transform != null ? transform.TransformDirection(norms[idx]).normalized : norms[idx]) : Vector3.up;
                        Vector2 uv = hasUv ? uvs[idx] : Vector2.zero;
                        Color c = hasCol ? cols[idx] : Color.white;
                        list.Add(new Vertex(pos, n, uv, c));
                    }
                    var poly = new Polygon(list, mat);
                    if (poly.plane.Valid())
                        polys.Add(poly);
                }
            }
            return polys;
        }
    }

    internal static class CSG
    {
        public static Model Union(GameObject lhs, GameObject rhs)
        {
            var a = new Node(new Model(lhs).ToPolygons(lhs.transform));
            var b = new Node(new Model(rhs).ToPolygons(rhs.transform));
            a.ClipTo(b);
            b.ClipTo(a);
            b.Invert();
            b.ClipTo(a);
            b.Invert();
            a.Build(b.AllPolygons());
            return new Model(a.AllPolygons());
        }

        public static Model Subtract(GameObject lhs, GameObject rhs)
        {
            var a = new Node(new Model(lhs).ToPolygons(lhs.transform));
            var b = new Node(new Model(rhs).ToPolygons(rhs.transform));
            a.Invert();
            a.ClipTo(b);
            b.ClipTo(a);
            b.Invert();
            b.ClipTo(a);
            b.Invert();
            a.Build(b.AllPolygons());
            a.Invert();
            return new Model(a.AllPolygons());
        }

        public static Model Intersect(GameObject lhs, GameObject rhs)
        {
            var a = new Node(new Model(lhs).ToPolygons(lhs.transform));
            var b = new Node(new Model(rhs).ToPolygons(rhs.transform));
            a.Invert();
            b.ClipTo(a);
            b.Invert();
            a.ClipTo(b);
            b.ClipTo(a);
            a.Build(b.AllPolygons());
            a.Invert();
            return new Model(a.AllPolygons());
        }
    }
}
