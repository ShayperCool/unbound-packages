// Clean-room Unbound TMP_TextInfo (MIT License)
using System;
using UnityEngine;

namespace TMPro
{
    [Serializable]
    public partial class TMP_TextInfo
    {
        public TMP_Text textComponent;
        public int characterCount;
        public int spriteCount;
        public int spaceCount;
        public int wordCount;
        public int linkCount;
        public int lineCount;
        public int pageCount;
        public int materialCount;

        public TMP_CharacterInfo[] characterInfo;
        public TMP_WordInfo[] wordInfo;
        public TMP_LinkInfo[] linkInfo;
        public TMP_LineInfo[] lineInfo;
        public TMP_PageInfo[] pageInfo;
        public TMP_MeshInfo[] meshInfo;

        private TMP_MeshInfo[] m_CachedMeshInfo;

        public TMP_TextInfo()
        {
            characterInfo = new TMP_CharacterInfo[8];
            wordInfo = new TMP_WordInfo[16];
            linkInfo = new TMP_LinkInfo[0];
            lineInfo = new TMP_LineInfo[2];
            pageInfo = new TMP_PageInfo[4];
            meshInfo = new TMP_MeshInfo[1];
            materialCount = 1;
        }

        public TMP_TextInfo(TMP_Text textComponent) : this()
        {
            this.textComponent = textComponent;
        }

        public void Clear()
        {
            characterCount = 0;
            spaceCount = 0;
            wordCount = 0;
            linkCount = 0;
            lineCount = 0;
            pageCount = 0;
            spriteCount = 0;
        }

        public void ClearMeshInfo(bool updateMesh)
        {
            if (meshInfo == null) return;
            for (int i = 0; i < meshInfo.Length; i++)
                meshInfo[i].Clear(updateMesh);
        }

        public void ClearAllMeshInfo()
        {
            if (meshInfo == null) return;
            for (int i = 0; i < meshInfo.Length; i++)
                meshInfo[i].Clear(true);
        }

        public void ResetVertexLayout(bool isVolumetric)
        {
            if (meshInfo == null) return;
            for (int i = 0; i < meshInfo.Length; i++)
                meshInfo[i].ResizeMeshInfo(0, isVolumetric);
        }

        public void ClearUnusedVertices(MaterialReference[] materials)
        {
            if (meshInfo == null) return;
            for (int i = 0; i < meshInfo.Length; i++)
                meshInfo[i].ClearUnusedVertices(0);
        }

        public void ClearLineInfo()
        {
            if (lineInfo == null)
                lineInfo = new TMP_LineInfo[2];
            for (int i = 0; i < lineInfo.Length; i++)
                lineInfo[i] = default;
        }

        public TMP_MeshInfo[] CopyMeshInfoVertexData()
        {
            if (meshInfo == null) return null;
            if (m_CachedMeshInfo == null || m_CachedMeshInfo.Length != meshInfo.Length)
                m_CachedMeshInfo = new TMP_MeshInfo[meshInfo.Length];
            for (int i = 0; i < meshInfo.Length; i++)
            {
                int len = meshInfo[i].vertices != null ? meshInfo[i].vertices.Length : 0;
                if (m_CachedMeshInfo[i].vertices == null || m_CachedMeshInfo[i].vertices.Length != len)
                {
                    m_CachedMeshInfo[i].vertices = new Vector3[len];
                    m_CachedMeshInfo[i].uvs0 = new Vector4[len];
                    m_CachedMeshInfo[i].uvs2 = new Vector2[len];
                    m_CachedMeshInfo[i].colors32 = new Color32[len];
                }
                if (len > 0)
                {
                    Array.Copy(meshInfo[i].vertices, m_CachedMeshInfo[i].vertices, len);
                    Array.Copy(meshInfo[i].uvs0, m_CachedMeshInfo[i].uvs0, len);
                    Array.Copy(meshInfo[i].uvs2, m_CachedMeshInfo[i].uvs2, len);
                    Array.Copy(meshInfo[i].colors32, m_CachedMeshInfo[i].colors32, len);
                }
            }
            return m_CachedMeshInfo;
        }

        public static void Resize<T>(ref T[] array, int size)
        {
            int newSize = size > 1024 ? size + 256 : Mathf.NextPowerOfTwo(Mathf.Max(size, 1));
            Array.Resize(ref array, newSize);
        }

        public static void Resize<T>(ref T[] array, int size, bool isBlockAllocated)
        {
            if (isBlockAllocated)
                size = size > 1024 ? size + 256 : Mathf.NextPowerOfTwo(Mathf.Max(size, 1));
            if (array == null || size != array.Length)
                Array.Resize(ref array, size);
        }
    }
}
