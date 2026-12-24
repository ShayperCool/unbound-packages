using System.Collections.Generic;

namespace UnityEngine.Rendering.UnifiedRayTracing
{
    public struct AsyncTerrainToMeshRequest
    {
        private Terrain m_Terrain;
        private Mesh m_Mesh;
        private bool m_Done;

        internal AsyncTerrainToMeshRequest(Terrain terrain)
        {
            m_Terrain = terrain;
            m_Mesh = null;
            m_Done = false;
        }

        public bool done => m_Done;

        public void WaitForCompletion()
        {
            if (m_Done)
                return;
            m_Mesh = TerrainToMesh.Convert(m_Terrain);
            m_Terrain = null;
            m_Done = true;
        }

        public Mesh GetMesh()
        {
            if (!m_Done)
                WaitForCompletion();
            return m_Mesh;
        }
    }

    public static class TerrainToMesh
    {
        public static Mesh Convert(Terrain terrain)
        {
            if (terrain == null || terrain.terrainData == null)
                return null;

            TerrainData td = terrain.terrainData;
            int res = td.heightmapResolution;
            if (res < 2)
                return null;

            Vector3 size = td.size;
            float[,] heights = td.GetHeights(0, 0, res, res);
            int holesRes = td.holesResolution;
            bool[,] holes = holesRes > 0 ? td.GetHoles(0, 0, holesRes, holesRes) : null;

            int vertexCount = res * res;
            var vertices = new Vector3[vertexCount];
            var normals = new Vector3[vertexCount];
            var uvs = new Vector2[vertexCount];

            float invResMinus1 = 1.0f / (res - 1);
            float dx = size.x * invResMinus1;
            float dz = size.z * invResMinus1;

            for (int y = 0; y < res; y++)
            {
                float v = y * invResMinus1;
                float zPos = v * size.z;
                int yPrev = y > 0 ? y - 1 : 0;
                int yNext = y < res - 1 ? y + 1 : res - 1;
                float zSpan = (yNext - yPrev) * dz;

                for (int x = 0; x < res; x++)
                {
                    float u = x * invResMinus1;
                    float xPos = u * size.x;
                    float yPos = heights[y, x] * size.y;

                    int idx = y * res + x;
                    vertices[idx] = new Vector3(xPos, yPos, zPos);
                    uvs[idx] = new Vector2(u, v);

                    int xPrev = x > 0 ? x - 1 : 0;
                    int xNext = x < res - 1 ? x + 1 : res - 1;
                    float xSpan = (xNext - xPrev) * dx;

                    float dhdx = xSpan > 0f ? (heights[y, xNext] - heights[y, xPrev]) * size.y / xSpan : 0f;
                    float dhdz = zSpan > 0f ? (heights[yNext, x] - heights[yPrev, x]) * size.y / zSpan : 0f;
                    normals[idx] = new Vector3(-dhdx, 1f, -dhdz).normalized;
                }
            }

            int quadsPerSide = res - 1;
            var indices = new List<int>(quadsPerSide * quadsPerSide * 6);

            for (int y = 0; y < quadsPerSide; y++)
            {
                int hy = holes != null ? (y * holesRes) / quadsPerSide : 0;
                for (int x = 0; x < quadsPerSide; x++)
                {
                    if (holes != null)
                    {
                        int hx = (x * holesRes) / quadsPerSide;
                        if (!holes[hy, hx])
                            continue;
                    }

                    int v00 = y * res + x;
                    int v10 = (y + 1) * res + x;
                    int v11 = (y + 1) * res + (x + 1);
                    int v01 = y * res + (x + 1);

                    indices.Add(v00);
                    indices.Add(v10);
                    indices.Add(v11);

                    indices.Add(v00);
                    indices.Add(v11);
                    indices.Add(v01);
                }
            }

            var mesh = new Mesh { name = terrain.name + "_TerrainMesh" };
            if (vertexCount > 65535)
                mesh.indexFormat = IndexFormat.UInt32;

            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        public static AsyncTerrainToMeshRequest ConvertAsync(Terrain terrain)
        {
            return new AsyncTerrainToMeshRequest(terrain);
        }
    }
}
