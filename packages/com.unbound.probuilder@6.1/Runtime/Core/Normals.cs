using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.ProBuilder
{
    public static class Normals
    {
        private static int[] s_VertSmoothGroup = new int[256];
        private static Vector3[] s_Tan1 = new Vector3[256];
        private static Vector3[] s_Tan2 = new Vector3[256];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ResetStaticCaches()
        {
            s_VertSmoothGroup = new int[256];
            s_Tan1 = new Vector3[256];
            s_Tan2 = new Vector3[256];
        }

        private static void EnsureCapacity(int vertexCount)
        {
            if (s_VertSmoothGroup.Length < vertexCount)
                s_VertSmoothGroup = new int[System.Math.Max(vertexCount, s_VertSmoothGroup.Length * 2)];
            if (s_Tan1.Length < vertexCount)
            {
                int next = System.Math.Max(vertexCount, s_Tan1.Length * 2);
                s_Tan1 = new Vector3[next];
                s_Tan2 = new Vector3[next];
            }
        }

        public static void CalculateNormals(ProBuilderMesh mesh)
        {
            if (mesh == null) return;
            var positions = mesh.positionsInternal;
            var faces = mesh.facesInternal;
            if (positions == null || positions.Length == 0 || faces == null)
            {
                mesh.normalsInternal = Array.Empty<Vector3>();
                return;
            }

            int vertCount = positions.Length;
            var normals = mesh.normalsInternal;
            if (normals == null || normals.Length != vertCount)
            {
                normals = new Vector3[vertCount];
                mesh.normalsInternal = normals;
            }
            else
            {
                Array.Clear(normals, 0, vertCount);
            }

            bool anySmooth = false;
            int[] vertSmoothGroup = null;

            for (int f = 0; f < faces.Length; f++)
            {
                var face = faces[f];
                if (face == null) continue;
                var idx = face.indexesInternal;
                if (idx == null || idx.Length < 3) continue;

                bool smooth = Smoothing.IsSmooth(face.smoothingGroup);
                if (smooth && !anySmooth)
                {
                    anySmooth = true;
                    EnsureCapacity(vertCount);
                    Array.Clear(s_VertSmoothGroup, 0, vertCount);
                    vertSmoothGroup = s_VertSmoothGroup;
                }

                for (int i = 0; i + 2 < idx.Length; i += 3)
                {
                    int a = idx[i], b = idx[i + 1], c = idx[i + 2];
                    if ((uint)a >= (uint)vertCount || (uint)b >= (uint)vertCount || (uint)c >= (uint)vertCount)
                        continue;
                    Vector3 n = Vector3.Cross(positions[b] - positions[a], positions[c] - positions[a]);
                    normals[a] += n;
                    normals[b] += n;
                    normals[c] += n;
                    if (smooth)
                    {
                        vertSmoothGroup[a] = face.smoothingGroup;
                        vertSmoothGroup[b] = face.smoothingGroup;
                        vertSmoothGroup[c] = face.smoothingGroup;
                    }
                }
            }

            for (int i = 0; i < vertCount; i++)
            {
                float sqr = normals[i].sqrMagnitude;
                normals[i] = sqr > 1e-12f ? normals[i] / Mathf.Sqrt(sqr) : Vector3.up;
            }

            if (anySmooth && mesh.sharedVerticesInternal != null)
            {
                var shared = mesh.sharedVerticesInternal;
                for (int g = 0; g < shared.Length; g++)
                {
                    var sv = shared[g];
                    if (sv == null || sv.arrayInternal == null || sv.arrayInternal.Length < 2)
                        continue;
                    var arr = sv.arrayInternal;
                    int len = arr.Length;

                    // Average normals among coincident vertices belonging to the same smooth group
                    for (int i = 0; i < len; i++)
                    {
                        int vi = arr[i];
                        if ((uint)vi >= (uint)vertCount) continue;
                        int sg = vertSmoothGroup[vi];
                        if (sg == 0) continue;

                        // Check if already averaged (only process first occurrence of each sg in this shared group)
                        bool seenEarlier = false;
                        for (int k = 0; k < i; k++)
                        {
                            int vk = arr[k];
                            if ((uint)vk < (uint)vertCount && vertSmoothGroup[vk] == sg)
                            {
                                seenEarlier = true;
                                break;
                            }
                        }
                        if (seenEarlier) continue;

                        Vector3 sum = normals[vi];
                        int count = 1;
                        for (int j = i + 1; j < len; j++)
                        {
                            int vj = arr[j];
                            if ((uint)vj < (uint)vertCount && vertSmoothGroup[vj] == sg)
                            {
                                sum += normals[vj];
                                count++;
                            }
                        }
                        if (count > 1)
                        {
                            Vector3 avg = sum.sqrMagnitude > 1e-12f ? sum.normalized : Vector3.up;
                            for (int j = i; j < len; j++)
                            {
                                int vj = arr[j];
                                if ((uint)vj < (uint)vertCount && vertSmoothGroup[vj] == sg)
                                    normals[vj] = avg;
                            }
                        }
                    }
                }
            }
        }

        public static void CalculateTangents(ProBuilderMesh mesh)
        {
            if (mesh == null) return;
            var positions = mesh.positionsInternal;
            var faces = mesh.facesInternal;
            if (positions == null || positions.Length == 0 || faces == null)
            {
                mesh.tangentsInternal = Array.Empty<Vector4>();
                return;
            }

            int vertCount = positions.Length;
            if (mesh.normalsInternal == null || mesh.normalsInternal.Length != vertCount)
                CalculateNormals(mesh);

            var normals = mesh.normalsInternal;
            var uvs = mesh.texturesInternal;
            bool hasUvs = uvs != null && uvs.Length == vertCount;

            var tangents = mesh.tangentsInternal;
            if (tangents == null || tangents.Length != vertCount)
            {
                tangents = new Vector4[vertCount];
                mesh.tangentsInternal = tangents;
            }

            EnsureCapacity(vertCount);
            Array.Clear(s_Tan1, 0, vertCount);
            Array.Clear(s_Tan2, 0, vertCount);

            if (hasUvs)
            {
                for (int f = 0; f < faces.Length; f++)
                {
                    var face = faces[f];
                    if (face == null || face.indexesInternal == null) continue;
                    var idx = face.indexesInternal;
                    for (int i = 0; i + 2 < idx.Length; i += 3)
                    {
                        int i1 = idx[i], i2 = idx[i + 1], i3 = idx[i + 2];
                        if ((uint)i1 >= (uint)vertCount || (uint)i2 >= (uint)vertCount || (uint)i3 >= (uint)vertCount)
                            continue;

                        Vector3 v1 = positions[i1], v2 = positions[i2], v3 = positions[i3];
                        Vector2 w1 = uvs[i1], w2 = uvs[i2], w3 = uvs[i3];

                        float x1 = v2.x - v1.x, x2 = v3.x - v1.x;
                        float y1 = v2.y - v1.y, y2 = v3.y - v1.y;
                        float z1 = v2.z - v1.z, z2 = v3.z - v1.z;
                        float s1 = w2.x - w1.x, s2 = w3.x - w1.x;
                        float t1 = w2.y - w1.y, t2 = w3.y - w1.y;

                        float denom = s1 * t2 - s2 * t1;
                        if (!(Mathf.Abs(denom) >= 1e-8f)) continue;
                        float r = 1f / denom;

                        var sdir = new Vector3((t2 * x1 - t1 * x2) * r, (t2 * y1 - t1 * y2) * r, (t2 * z1 - t1 * z2) * r);
                        var tdir = new Vector3((s1 * x2 - s2 * x1) * r, (s1 * y2 - s2 * y1) * r, (s1 * z2 - s2 * z1) * r);

                        s_Tan1[i1] += sdir; s_Tan1[i2] += sdir; s_Tan1[i3] += sdir;
                        s_Tan2[i1] += tdir; s_Tan2[i2] += tdir; s_Tan2[i3] += tdir;
                    }
                }
            }

            for (int i = 0; i < vertCount; i++)
            {
                Vector3 n = normals[i];
                Vector3 t = s_Tan1[i];
                Vector3 ortho = t - n * Vector3.Dot(n, t);
                if (!(ortho.sqrMagnitude >= 1e-10f))
                {
                    ortho = Mathf.Abs(n.y) < 0.99f ? Vector3.Cross(Vector3.up, n) : Vector3.Cross(Vector3.right, n);
                    if (!(ortho.sqrMagnitude >= 1e-10f))
                        ortho = Vector3.right;
                }
                ortho.Normalize();
                float w = Vector3.Dot(Vector3.Cross(n, t), s_Tan2[i]) < 0f ? -1f : 1f;
                tangents[i] = new Vector4(ortho.x, ortho.y, ortho.z, w);
            }
        }
    }
}
