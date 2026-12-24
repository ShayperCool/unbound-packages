// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Polybrush;
using PolyMath = UnityEngine.Polybrush.Math;

namespace UnityEditor.Polybrush
{
    internal static class PolySceneUtility
    {
        internal struct MirrorSample
        {
            internal Vector3 position;
            internal Vector3 normal;

            internal MirrorSample(Vector3 position, Vector3 normal)
            {
                this.position = position;
                this.normal = normal;
            }
        }

        private static ComputeBuffer s_RaycastResultBuffer;
        private static float[] s_RaycastDistances;

        static PolySceneUtility()
        {
            AssemblyReloadEvents.beforeAssemblyReload += ReleasePooledBuffers;
        }

        internal static void ReleasePooledBuffers()
        {
            if (s_RaycastResultBuffer != null)
            {
                s_RaycastResultBuffer.Release();
                s_RaycastResultBuffer = null;
            }
            s_RaycastDistances = null;
        }

        internal static bool MeshRaycast(Ray worldRay, EditableObject target, Culling culling, out PolyRaycastHit hit)
        {
            hit = null;
            if (target == null || target.editMesh == null || target.gameObject == null)
                return false;

            PolyMesh pm = target.editMesh;
            Vector3[] verts = pm.vertices;
            int[] tris = pm.GetTriangles();
            if (verts == null || tris == null || tris.Length < 3)
                return false;

            Transform tr = target.gameObject.transform;
            Matrix4x4 worldToLocal = tr.worldToLocalMatrix;
            Vector3 localOrigin = worldToLocal.MultiplyPoint3x4(worldRay.origin);
            Vector3 localDir = worldToLocal.MultiplyVector(worldRay.direction).normalized;
            var localRay = new Ray(localOrigin, localDir);

            float closestDist = float.PositiveInfinity;
            Vector3 closestLocalPoint = Vector3.zero;
            Vector3 closestLocalNormal = Vector3.up;
            int closestTri = -1;

            int triCount = tris.Length / 3;
            bool gpuUsed = false;

            if (PrefUtility.useGpuCompute.value &&
                SystemInfo.supportsComputeShaders &&
                culling == Culling.Back &&
                triCount >= 2048)
            {
                ComputeShader cs = PolyEditorUtility.meshRaycastCompute;
                if (cs != null && cs.HasKernel("MeshRaycastCS"))
                {
                    ComputeBuffer vBuf = pm.vertexBuffer;
                    ComputeBuffer tBuf = pm.triangleBuffer;
                    if (vBuf != null && tBuf != null)
                    {
                        if (s_RaycastResultBuffer == null || s_RaycastResultBuffer.count < triCount)
                        {
                            if (s_RaycastResultBuffer != null)
                                s_RaycastResultBuffer.Release();
                            s_RaycastResultBuffer = new ComputeBuffer(triCount, sizeof(float));
                        }

                        if (s_RaycastDistances == null || s_RaycastDistances.Length < triCount)
                            s_RaycastDistances = new float[triCount];

                        int kernel = cs.FindKernel("MeshRaycastCS");
                        cs.SetBuffer(kernel, "resultHits", s_RaycastResultBuffer);
                        cs.SetBuffer(kernel, "vertexBuffer", vBuf);
                        cs.SetBuffer(kernel, "triangleBuffer", tBuf);
                        cs.SetVector("rayOrigin", new Vector4(localOrigin.x, localOrigin.y, localOrigin.z, 1f));
                        cs.SetVector("rayDirection", new Vector4(localDir.x, localDir.y, localDir.z, 0f));
                        cs.SetFloat("epsilon", Mathf.Epsilon);
                        cs.SetFloat("infinityValue", float.MaxValue);
                        cs.SetInt("rayCount", triCount);

                        int groups = (triCount + 511) / 512;
                        cs.Dispatch(kernel, groups, 1, 1);

                        s_RaycastResultBuffer.GetData(s_RaycastDistances, 0, 0, triCount);

                        for (int t = 0; t < triCount; t++)
                        {
                            float d = s_RaycastDistances[t];
                            if (d < closestDist && d < float.MaxValue * 0.5f)
                            {
                                closestDist = d;
                                closestTri = t;
                            }
                        }

                        if (closestTri >= 0)
                        {
                            closestLocalPoint = localOrigin + localDir * closestDist;
                            int b = closestTri * 3;
                            closestLocalNormal = PolyMath.Normal(verts[tris[b]], verts[tris[b + 1]], verts[tris[b + 2]]);
                        }
                        gpuUsed = true;
                    }
                }
            }

            if (!gpuUsed)
            {
                for (int t = 0; t < triCount; t++)
                {
                    int b = t * 3;
                    int i0 = tris[b];
                    int i1 = tris[b + 1];
                    int i2 = tris[b + 2];

                    if ((uint)i0 >= (uint)verts.Length || (uint)i1 >= (uint)verts.Length || (uint)i2 >= (uint)verts.Length)
                        continue;

                    Vector3 v0 = verts[i0];
                    Vector3 v1 = verts[i1];
                    Vector3 v2 = verts[i2];

                    if (PolyMath.RayIntersectsTriangle(localRay, v0, v1, v2, out float dist, out Vector3 pt))
                    {
                        Vector3 n = PolyMath.Normal(v0, v1, v2);
                        float facing = Vector3.Dot(n, localDir);

                        if (culling == Culling.Back && facing >= 0f)
                            continue;
                        if (culling == Culling.Front && facing <= 0f)
                            continue;

                        if (dist < closestDist)
                        {
                            closestDist = dist;
                            closestLocalPoint = pt;
                            closestLocalNormal = facing > 0f ? -n : n;
                            closestTri = t;
                        }
                    }
                }
            }

            if (closestTri < 0)
                return false;

            Vector3 worldPoint = tr.TransformPoint(closestLocalPoint);
            Vector3 worldNormal = tr.TransformDirection(closestLocalNormal).normalized;
            float worldDist = Vector3.Distance(worldRay.origin, worldPoint);
            hit = new PolyRaycastHit(worldDist, worldPoint, worldNormal, closestTri);
            return true;
        }

        internal static void CalculateVertexWeights(
            EditableObject target,
            Vector3 worldHitPosition,
            BrushSettings settings,
            ref float[] weights,
            bool accumulate = false)
        {
            if (target == null || target.editMesh == null || settings == null)
                return;

            Vector3[] verts = target.editMesh.vertices;
            if (verts == null)
                return;

            int vCount = verts.Length;
            if (weights == null || weights.Length != vCount)
                weights = new float[vCount];

            Transform tr = target.gameObject.transform;
            float radius = settings.radius;
            float sqrRadius = radius * radius;

            for (int i = 0; i < vCount; i++)
            {
                Vector3 wp = tr.TransformPoint(verts[i]);
                float sqrDist = PolyMath.SqrDistance(wp, worldHitPosition);
                float w = sqrDist <= sqrRadius ? settings.EvaluateFalloff(Mathf.Sqrt(sqrDist)) : 0f;
                if (accumulate)
                    weights[i] = Mathf.Max(weights[i], w);
                else
                    weights[i] = w;
            }
        }

        internal static void GetMirrorSamples(
            Vector3 worldPos,
            Vector3 worldNormal,
            Transform referenceTransform,
            MirrorSettings mirror,
            List<MirrorSample> results)
        {
            if (results == null)
                return;

            results.Clear();
            results.Add(new MirrorSample(worldPos, worldNormal));

            if (mirror.Axes == BrushMirror.None || referenceTransform == null)
                return;

            Vector3 origin = referenceTransform.position;
            Vector3 axisX;
            Vector3 axisY;
            Vector3 axisZ;

            if (mirror.Space == MirrorCoordinateSpace.Camera)
            {
                Camera cam = SceneView.lastActiveSceneView != null
                    ? SceneView.lastActiveSceneView.camera
                    : Camera.current;
                if (cam != null)
                {
                    Transform camTr = cam.transform;
                    axisX = camTr.right;
                    axisY = camTr.up;
                    axisZ = camTr.forward;
                }
                else
                {
                    axisX = Vector3.right;
                    axisY = Vector3.up;
                    axisZ = Vector3.forward;
                }
            }
            else
            {
                axisX = Vector3.right;
                axisY = Vector3.up;
                axisZ = Vector3.forward;
            }

            Vector3 rel = worldPos - origin;
            float lx = Vector3.Dot(rel, axisX);
            float ly = Vector3.Dot(rel, axisY);
            float lz = Vector3.Dot(rel, axisZ);

            float nx = Vector3.Dot(worldNormal, axisX);
            float ny = Vector3.Dot(worldNormal, axisY);
            float nz = Vector3.Dot(worldNormal, axisZ);

            bool mx = (mirror.Axes & BrushMirror.X) != 0;
            bool my = (mirror.Axes & BrushMirror.Y) != 0;
            bool mz = (mirror.Axes & BrushMirror.Z) != 0;

            for (int ix = 0; ix <= (mx ? 1 : 0); ix++)
            {
                float sx = ix == 1 ? -1f : 1f;
                for (int iy = 0; iy <= (my ? 1 : 0); iy++)
                {
                    float sy = iy == 1 ? -1f : 1f;
                    for (int iz = 0; iz <= (mz ? 1 : 0); iz++)
                    {
                        if (ix == 0 && iy == 0 && iz == 0)
                            continue;

                        float sz = iz == 1 ? -1f : 1f;
                        Vector3 mirroredPos = origin
                            + axisX * (lx * sx)
                            + axisY * (ly * sy)
                            + axisZ * (lz * sz);
                        Vector3 mirroredNorm = (axisX * (nx * sx)
                            + axisY * (ny * sy)
                            + axisZ * (nz * sz)).normalized;
                        results.Add(new MirrorSample(mirroredPos, mirroredNorm));
                    }
                }
            }
        }
    }
}
