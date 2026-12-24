using System;
using System.Collections.Generic;

namespace UnityEngine.ProBuilder.MeshOperations
{
    public static class DeleteElements
    {
        public static void DeleteVertices(this ProBuilderMesh mesh, IEnumerable<int> distinctIndexes)
        {
            if (mesh == null) throw new ArgumentNullException(nameof(mesh));
            if (distinctIndexes == null) return;

            var toRemove = new HashSet<int>(distinctIndexes);
            if (toRemove.Count == 0) return;

            var keptFaces = new List<Face>(mesh.faceCount);
            var faces = mesh.facesInternal;
            for (int f = 0; f < faces.Length; f++)
            {
                var dist = faces[f].distinctIndexesInternal;
                bool removeFace = false;
                for (int i = 0; i < dist.Length; i++)
                {
                    if (toRemove.Contains(dist[i]))
                    {
                        removeFace = true;
                        break;
                    }
                }
                if (!removeFace)
                    keptFaces.Add(faces[f]);
            }

            mesh.facesInternal = keptFaces.ToArray();
            MeshValidation.RemoveUnusedVertices(mesh);
        }

        public static int[] DeleteFace(this ProBuilderMesh mesh, Face face)
        {
            if (mesh == null) throw new ArgumentNullException(nameof(mesh));
            if (face == null) return Array.Empty<int>();
            return DeleteFaces(mesh, new[] { face });
        }

        public static int[] DeleteFaces(this ProBuilderMesh mesh, IEnumerable<Face> faces)
        {
            if (mesh == null) throw new ArgumentNullException(nameof(mesh));
            if (faces == null) return Array.Empty<int>();

            var faceArray = mesh.facesInternal;
            var removeSet = new HashSet<Face>(faces);
            var idxList = new List<int>();
            for (int i = 0; i < faceArray.Length; i++)
                if (removeSet.Contains(faceArray[i])) idxList.Add(i);

            return DeleteFaces(mesh, idxList);
        }

        public static int[] DeleteFaces(this ProBuilderMesh mesh, IList<int> faceIndexes)
        {
            if (mesh == null) throw new ArgumentNullException(nameof(mesh));
            if (faceIndexes == null || faceIndexes.Count == 0) return Array.Empty<int>();

            var faceArray = mesh.facesInternal;
            var removeSet = new HashSet<int>(faceIndexes);
            var kept = new List<Face>(faceArray.Length);
            for (int i = 0; i < faceArray.Length; i++)
            {
                if (!removeSet.Contains(i))
                    kept.Add(faceArray[i]);
            }
            mesh.facesInternal = kept.ToArray();
            var removed = new List<int>();
            MeshValidation.RemoveUnusedVertices(mesh, removed);
            return removed.ToArray();
        }

        public static int[] RemoveDegenerateTriangles(this ProBuilderMesh mesh)
        {
            var removed = new List<int>();
            MeshValidation.RemoveDegenerateTriangles(mesh, removed);
            return removed.ToArray();
        }

        public static int[] RemoveUnusedVertices(this ProBuilderMesh mesh)
        {
            var removed = new List<int>();
            MeshValidation.RemoveUnusedVertices(mesh, removed);
            return removed.ToArray();
        }
    }
}
