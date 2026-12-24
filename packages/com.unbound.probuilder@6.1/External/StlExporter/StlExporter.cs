using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace UnityEngine.ProBuilder.Stl
{
    [EditorBrowsable(EditorBrowsableState.Never)]
    public enum FileType
    {
        Ascii = 0,
        Binary = 1
    }

    internal static class pb_Stl
    {
        public static bool WriteFile(string path, Mesh mesh, FileType type = FileType.Ascii, bool convertToRightHandedCoordinates = true)
        {
            return WriteFile(path, new[] { mesh }, type, convertToRightHandedCoordinates);
        }

        public static bool WriteFile(string path, IList<Mesh> meshes, FileType type = FileType.Ascii, bool convertToRightHandedCoordinates = true)
        {
            if (string.IsNullOrEmpty(path) || meshes == null)
                return false;

            if (type == FileType.Binary)
            {
                using (var fs = File.Open(path, FileMode.Create, FileAccess.Write))
                using (var bw = new BinaryWriter(fs, Encoding.ASCII))
                {
                    var header = new byte[80];
                    var title = Encoding.ASCII.GetBytes("Unbound ProBuilder Binary STL");
                    Array.Copy(title, header, System.Math.Min(title.Length, 80));
                    bw.Write(header);

                    uint triCount = 0;
                    for (int m = 0; m < meshes.Count; m++)
                    {
                        if (meshes[m] == null) continue;
                        for (int s = 0; s < meshes[m].subMeshCount; s++)
                            triCount += (uint)(meshes[m].GetTriangles(s).Length / 3);
                    }
                    bw.Write(triCount);

                    for (int m = 0; m < meshes.Count; m++)
                    {
                        var mesh = meshes[m];
                        if (mesh == null) continue;
                        var verts = mesh.vertices;
                        for (int s = 0; s < mesh.subMeshCount; s++)
                        {
                            var tris = mesh.GetTriangles(s);
                            for (int i = 0; i + 2 < tris.Length; i += 3)
                            {
                                Vector3 v0 = verts[tris[i]];
                                Vector3 v1 = verts[tris[i + 1]];
                                Vector3 v2 = verts[tris[i + 2]];
                                if (convertToRightHandedCoordinates)
                                {
                                    v0.x = -v0.x; v1.x = -v1.x; v2.x = -v2.x;
                                    var tmp = v1; v1 = v2; v2 = tmp;
                                }
                                Vector3 n = Vector3.Cross(v1 - v0, v2 - v0).normalized;
                                WriteVec3(bw, n);
                                WriteVec3(bw, v0);
                                WriteVec3(bw, v1);
                                WriteVec3(bw, v2);
                                bw.Write((ushort)0);
                            }
                        }
                    }
                }
                return true;
            }
            else
            {
                File.WriteAllText(path, WriteString(meshes, convertToRightHandedCoordinates), Encoding.ASCII);
                return true;
            }
        }

        public static string WriteString(IList<Mesh> meshes, bool convertToRightHandedCoordinates = true)
        {
            var sb = new StringBuilder();
            var ci = CultureInfo.InvariantCulture;
            sb.AppendLine("solid UnboundProBuilder");
            if (meshes != null)
            {
                for (int m = 0; m < meshes.Count; m++)
                {
                    var mesh = meshes[m];
                    if (mesh == null) continue;
                    var verts = mesh.vertices;
                    for (int s = 0; s < mesh.subMeshCount; s++)
                    {
                        var tris = mesh.GetTriangles(s);
                        for (int i = 0; i + 2 < tris.Length; i += 3)
                        {
                            Vector3 v0 = verts[tris[i]];
                            Vector3 v1 = verts[tris[i + 1]];
                            Vector3 v2 = verts[tris[i + 2]];
                            if (convertToRightHandedCoordinates)
                            {
                                v0.x = -v0.x; v1.x = -v1.x; v2.x = -v2.x;
                                var tmp = v1; v1 = v2; v2 = tmp;
                            }
                            Vector3 n = Vector3.Cross(v1 - v0, v2 - v0).normalized;
                            sb.AppendFormat(ci, "  facet normal {0:R} {1:R} {2:R}\n", n.x, n.y, n.z);
                            sb.AppendLine("    outer loop");
                            sb.AppendFormat(ci, "      vertex {0:R} {1:R} {2:R}\n", v0.x, v0.y, v0.z);
                            sb.AppendFormat(ci, "      vertex {0:R} {1:R} {2:R}\n", v1.x, v1.y, v1.z);
                            sb.AppendFormat(ci, "      vertex {0:R} {1:R} {2:R}\n", v2.x, v2.y, v2.z);
                            sb.AppendLine("    endloop");
                            sb.AppendLine("  endfacet");
                        }
                    }
                }
            }
            sb.AppendLine("endsolid UnboundProBuilder");
            return sb.ToString();
        }

        private static void WriteVec3(BinaryWriter bw, Vector3 v)
        {
            bw.Write(v.x);
            bw.Write(v.y);
            bw.Write(v.z);
        }
    }
}
