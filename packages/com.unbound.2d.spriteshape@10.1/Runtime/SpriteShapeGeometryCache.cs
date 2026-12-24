using System;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.U2D;

[Serializable]
internal struct SpriteShapeGeometryInfo
{
    [SerializeField]
    internal int geomIndex;

    [SerializeField]
    internal int indexCount;

    [SerializeField]
    internal int vertexCount;

    [SerializeField]
    internal int spriteIndex;
}

[AddComponentMenu("")]
internal class SpriteShapeGeometryCache : MonoBehaviour
{
    [SerializeField]
    [HideInInspector]
    private int m_MaxArrayCount;

    [SerializeField]
    [HideInInspector]
    private Vector3[] m_PosArray;

    [SerializeField]
    [HideInInspector]
    private Vector2[] m_Uv0Array;

    [SerializeField]
    [HideInInspector]
    private Vector4[] m_TanArray;

    [SerializeField]
    [HideInInspector]
    private ushort[] m_IndexArray;

    [SerializeField]
    [HideInInspector]
    private SpriteShapeGeometryInfo[] m_GeomArray;

    private bool m_RequiresUpdate;
    private bool m_RequiresUpload;

    private NativeSlice<Vector3> m_PosArrayCache;
    private NativeSlice<Vector2> m_Uv0ArrayCache;
    private NativeSlice<Vector4> m_TanArrayCache;
    private NativeArray<ushort> m_IndexArrayCache;
    private NativeArray<SpriteShapeSegment> m_GeomArrayCache;

    internal ushort[] indexArray => m_IndexArray;
    internal Vector3[] posArray => m_PosArray;
    internal Vector4[] tanArray => m_TanArray;
    internal int maxArrayCount => m_MaxArrayCount;
    internal bool requiresUpdate => m_RequiresUpdate;
    internal bool requiresUpload => m_RequiresUpload;
    internal bool hasCachedData => m_GeomArray != null && m_GeomArray.Length > 0 && m_PosArray != null && m_IndexArray != null;

    internal void ClearPendingUpdate()
    {
        m_RequiresUpdate = false;
    }

    private void OnEnable()
    {
        m_RequiresUpload = true;
        m_RequiresUpdate = false;
    }

    internal void SetGeometryCache(
        int maxArrayCount,
        NativeSlice<Vector3> pos,
        NativeSlice<Vector2> uv0,
        NativeSlice<Vector4> tan,
        NativeArray<ushort> indices,
        NativeArray<SpriteShapeSegment> segments)
    {
        m_RequiresUpdate = true;
        m_MaxArrayCount = maxArrayCount;
        m_PosArrayCache = pos;
        m_Uv0ArrayCache = uv0;
        m_TanArrayCache = tan;
        m_IndexArrayCache = indices;
        m_GeomArrayCache = segments;
    }

    internal void UpdateGeometryCache()
    {
        if (!m_RequiresUpdate || !m_GeomArrayCache.IsCreated || !m_IndexArrayCache.IsCreated)
            return;

        int totalVerts = 0;
        int totalIndices = 0;
        int activeSegments = 0;

        for (int i = 0; i < m_GeomArrayCache.Length; i++)
        {
            var seg = m_GeomArrayCache[i];
            if (seg.vertexCount > 0 || seg.indexCount > 0)
            {
                totalVerts += seg.vertexCount;
                totalIndices += seg.indexCount;
                activeSegments++;
            }
        }

        m_MaxArrayCount = Math.Max(totalVerts, totalIndices);
        m_PosArray = new Vector3[totalVerts];
        m_Uv0Array = new Vector2[totalVerts];
        m_IndexArray = new ushort[totalIndices];
        m_GeomArray = new SpriteShapeGeometryInfo[activeSegments];

        for (int i = 0; i < totalVerts && i < m_PosArrayCache.Length; i++)
        {
            m_PosArray[i] = m_PosArrayCache[i];
            m_Uv0Array[i] = m_Uv0ArrayCache[i];
        }

        if (m_TanArrayCache.Length >= totalVerts && totalVerts > 0)
        {
            m_TanArray = new Vector4[totalVerts];
            for (int i = 0; i < totalVerts; i++)
                m_TanArray[i] = m_TanArrayCache[i];
        }
        else
        {
            m_TanArray = new Vector4[1];
        }

        for (int i = 0; i < totalIndices && i < m_IndexArrayCache.Length; i++)
            m_IndexArray[i] = m_IndexArrayCache[i];

        int sIdx = 0;
        for (int i = 0; i < m_GeomArrayCache.Length; i++)
        {
            var seg = m_GeomArrayCache[i];
            if (seg.vertexCount > 0 || seg.indexCount > 0)
            {
                m_GeomArray[sIdx++] = new SpriteShapeGeometryInfo
                {
                    geomIndex = seg.geomIndex,
                    indexCount = seg.indexCount,
                    vertexCount = seg.vertexCount,
                    spriteIndex = seg.spriteIndex
                };
            }
        }

        m_RequiresUpdate = false;
    }

    internal JobHandle Upload(SpriteShapeRenderer sr, SpriteShapeController sc)
    {
        JobHandle handle = default;
        if (!m_RequiresUpload || sr == null || sc == null)
            return handle;

        if (m_GeomArray == null || m_GeomArray.Length == 0 || m_PosArray == null || m_IndexArray == null)
        {
            m_RequiresUpload = false;
            return handle;
        }

        int arraySize = Math.Max(m_MaxArrayCount, Math.Max(m_PosArray.Length, m_IndexArray.Length));
        if (arraySize <= 0)
            return handle;

        NativeArray<ushort> indices;
        NativeSlice<Vector3> positions;
        NativeSlice<Vector2> uvs;

        if (sc.enableTangents && m_TanArray != null && m_TanArray.Length >= m_PosArray.Length)
        {
            sr.GetChannels(arraySize, out indices, out positions, out uvs, out NativeSlice<Vector4> tangents);
            for (int i = 0; i < m_PosArray.Length; i++)
                tangents[i] = m_TanArray[i];
        }
        else
        {
            sr.GetChannels(arraySize, out indices, out positions, out uvs);
        }

        for (int i = 0; i < m_PosArray.Length; i++)
        {
            positions[i] = m_PosArray[i];
            uvs[i] = m_Uv0Array[i];
        }

        for (int i = 0; i < m_IndexArray.Length; i++)
            indices[i] = m_IndexArray[i];

        var segments = sr.GetSegments(m_GeomArray.Length);
        for (int i = 0; i < m_GeomArray.Length; i++)
        {
            segments[i] = new SpriteShapeSegment
            {
                geomIndex = m_GeomArray[i].geomIndex,
                indexCount = m_GeomArray[i].indexCount,
                vertexCount = m_GeomArray[i].vertexCount,
                spriteIndex = m_GeomArray[i].spriteIndex
            };
        }

        var bounds = sr.GetBounds();
        if (m_PosArray.Length > 0)
        {
            var b = new Bounds(m_PosArray[0], Vector3.zero);
            for (int i = 1; i < m_PosArray.Length; i++)
                b.Encapsulate(m_PosArray[i]);
            bounds[0] = b;
        }

        sr.Prepare(handle, sc.spriteShapeParameters, sc.spriteArray);
        m_RequiresUpload = false;
        return handle;
    }
}
