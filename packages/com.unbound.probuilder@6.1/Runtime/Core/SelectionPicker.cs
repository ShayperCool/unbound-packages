using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.ProBuilder
{
    public static class SelectionPicker
    {
        public static Dictionary<ProBuilderMesh, HashSet<int>> PickVerticesInRect(
            Camera cam, Rect rect, IList<ProBuilderMesh> selectable, PickerOptions options, float pixelsPerPoint = 1f)
        {
            var result = new Dictionary<ProBuilderMesh, HashSet<int>>();
            if (cam == null || selectable == null) return result;

            Rect scaledRect = new Rect(rect.x * pixelsPerPoint, rect.y * pixelsPerPoint, rect.width * pixelsPerPoint, rect.height * pixelsPerPoint);

            for (int m = 0; m < selectable.Count; m++)
            {
                var pb = selectable[m];
                if (pb == null || pb.positionsInternal == null) continue;
                var pos = pb.positionsInternal;
                var shared = pb.sharedVerticesInternal;
                var picked = new HashSet<int>();
                var t = pb.transform;

                for (int i = 0; i < pos.Length; i++)
                {
                    Vector3 sp = cam.WorldToScreenPoint(t.TransformPoint(pos[i]));
                    if (sp.z <= 0f) continue;
                    Vector2 guiPt = new Vector2(sp.x, cam.pixelHeight - sp.y);
                    if (scaledRect.Contains(guiPt))
                        picked.Add(i);
                }

                if (picked.Count > 0)
                    result[pb] = picked;
            }
            return result;
        }

        public static Dictionary<ProBuilderMesh, HashSet<Face>> PickFacesInRect(
            Camera cam, Rect rect, IList<ProBuilderMesh> selectable, PickerOptions options, float pixelsPerPoint = 1f)
        {
            var result = new Dictionary<ProBuilderMesh, HashSet<Face>>();
            if (cam == null || selectable == null) return result;

            Rect scaledRect = new Rect(rect.x * pixelsPerPoint, rect.y * pixelsPerPoint, rect.width * pixelsPerPoint, rect.height * pixelsPerPoint);

            for (int m = 0; m < selectable.Count; m++)
            {
                var pb = selectable[m];
                if (pb == null || pb.positionsInternal == null || pb.facesInternal == null) continue;
                var pos = pb.positionsInternal;
                var faces = pb.facesInternal;
                var picked = new HashSet<Face>();
                var t = pb.transform;

                for (int f = 0; f < faces.Length; f++)
                {
                    var face = faces[f];
                    var dist = face.distinctIndexesInternal;
                    if (dist == null || dist.Length == 0) continue;

                    bool anyIn = false;
                    bool allIn = true;
                    for (int i = 0; i < dist.Length; i++)
                    {
                        Vector3 sp = cam.WorldToScreenPoint(t.TransformPoint(pos[dist[i]]));
                        bool inside = sp.z > 0f && scaledRect.Contains(new Vector2(sp.x, cam.pixelHeight - sp.y));
                        anyIn |= inside;
                        allIn &= inside;
                    }
                    if ((options.rectSelectMode == RectSelectMode.Complete && allIn) ||
                        (options.rectSelectMode == RectSelectMode.Partial && anyIn))
                    {
                        picked.Add(face);
                    }
                }
                if (picked.Count > 0)
                    result[pb] = picked;
            }
            return result;
        }

        public static Dictionary<ProBuilderMesh, HashSet<Edge>> PickEdgesInRect(
            Camera cam, Rect rect, IList<ProBuilderMesh> selectable, PickerOptions options, float pixelsPerPoint = 1f)
        {
            var result = new Dictionary<ProBuilderMesh, HashSet<Edge>>();
            if (cam == null || selectable == null) return result;

            Rect scaledRect = new Rect(rect.x * pixelsPerPoint, rect.y * pixelsPerPoint, rect.width * pixelsPerPoint, rect.height * pixelsPerPoint);

            for (int m = 0; m < selectable.Count; m++)
            {
                var pb = selectable[m];
                if (pb == null || pb.positionsInternal == null || pb.facesInternal == null) continue;
                var pos = pb.positionsInternal;
                var faces = pb.facesInternal;
                var picked = new HashSet<Edge>();
                var t = pb.transform;

                for (int f = 0; f < faces.Length; f++)
                {
                    var edges = faces[f].edgesInternal;
                    for (int e = 0; e < edges.Length; e++)
                    {
                        var edge = edges[e];
                        Vector3 sa = cam.WorldToScreenPoint(t.TransformPoint(pos[edge.a]));
                        Vector3 sb = cam.WorldToScreenPoint(t.TransformPoint(pos[edge.b]));
                        bool aIn = sa.z > 0f && scaledRect.Contains(new Vector2(sa.x, cam.pixelHeight - sa.y));
                        bool bIn = sb.z > 0f && scaledRect.Contains(new Vector2(sb.x, cam.pixelHeight - sb.y));
                        if ((options.rectSelectMode == RectSelectMode.Complete && aIn && bIn) ||
                            (options.rectSelectMode == RectSelectMode.Partial && (aIn || bIn)))
                        {
                            picked.Add(edge);
                        }
                    }
                }
                if (picked.Count > 0)
                    result[pb] = picked;
            }
            return result;
        }

        public static Face PickFace(Camera camera, Vector3 mousePosition, ProBuilderMesh pickable)
        {
            if (camera == null || pickable == null || pickable.positionsInternal == null || pickable.facesInternal == null)
                return null;

            Ray worldRay = camera.ScreenPointToRay(mousePosition);
            var t = pickable.transform;
            var localRay = new Ray(t.InverseTransformPoint(worldRay.origin), t.InverseTransformDirection(worldRay.direction).normalized);

            var pos = pickable.positionsInternal;
            var faces = pickable.facesInternal;
            float bestDist = float.MaxValue;
            Face bestFace = null;

            for (int f = 0; f < faces.Length; f++)
            {
                var face = faces[f];
                var idx = face.indexesInternal;
                for (int i = 0; i + 2 < idx.Length; i += 3)
                {
                    if (Math.RayIntersectsTriangle(localRay, pos[idx[i]], pos[idx[i + 1]], pos[idx[i + 2]], out float dist, out _))
                    {
                        if (dist < bestDist)
                        {
                            bestDist = dist;
                            bestFace = face;
                        }
                    }
                }
            }
            return bestFace;
        }
    }
}
