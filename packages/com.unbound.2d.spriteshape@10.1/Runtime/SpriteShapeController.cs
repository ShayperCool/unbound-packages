using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace UnityEngine.U2D
{
    [ExecuteInEditMode]
    [RequireComponent(typeof(SpriteShapeRenderer))]
    [DisallowMultipleComponent]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.2d.spriteshape@10.1/manual/SSController.html")]
    public class SpriteShapeController : MonoBehaviour
    {
        private const float s_DistanceTolerance = 0.001f;

        private SpriteShape m_ActiveSpriteShape;
        private EdgeCollider2D m_EdgeCollider2D;
        private PolygonCollider2D m_PolygonCollider2D;
        private SpriteShapeRenderer m_SpriteShapeRenderer;
        private SpriteShapeGeometryCache m_SpriteShapeGeometryCache;

        private Sprite[] m_SpriteArray = Array.Empty<Sprite>();
        private Sprite[] m_EdgeSpriteArray = Array.Empty<Sprite>();
        private Sprite[] m_CornerSpriteArray = Array.Empty<Sprite>();
        private AngleRangeInfo[] m_AngleRangeInfoArray = Array.Empty<AngleRangeInfo>();

        private NativeArray<float2> m_ColliderData;
        private NativeArray<float2> m_ShadowData;
        private NativeArray<Vector4> m_TangentData;
        private NativeArray<SpriteShapeGeneratorStats> m_Statistics;

        // Reusable native input buffers for SpriteShapeDefaultCreator (zero alloc on dynamic re-bakes)
        private NativeArray<ShapeControlPoint> m_ControlPointsBuffer;
        private NativeArray<SpriteShapeMetaData> m_MetaDataBuffer;
        private NativeArray<int> m_CornerModesBuffer;
        private NativeArray<AngleRangeData> m_AngleRangesBuffer;
        private NativeArray<int> m_AngleRangeSpritesBuffer;
        private NativeArray<SpriteMetaInfo> m_SpriteInfosBuffer;
        private NativeArray<int> m_CornerSpriteIndicesBuffer;
        private readonly int[] m_CornerSlotToFlatIndex = new int[8];
        private Vector2[] m_ColliderPointsArray = Array.Empty<Vector2>();
        private Vector2[] m_EdgeColliderPointsArray = Array.Empty<Vector2>();

        private bool m_DynamicOcclusionLocal;
        private bool m_DynamicOcclusionOverriden;
        private bool m_TessellationNeedsFallback;
        private bool m_WaitForBake;
        private int m_ActiveSplineHash;
        private int m_ActiveSpriteShapeHash;
        private int m_MaxArrayCount;
        private JobHandle m_JobHandle;
        private SpriteShapeParameters m_ActiveShapeParameters;

        [SerializeField]
        private Spline m_Spline = new Spline();

        [SerializeField]
        private SpriteShape m_SpriteShape;

        [SerializeField]
        private float m_FillPixelPerUnit = 100f;

        [SerializeField]
        private float m_StretchTiling = 1f;

        [SerializeField]
        private int m_SplineDetail = 16;

        [SerializeField]
        private bool m_AdaptiveUV = true;

        [SerializeField]
        private bool m_StretchUV;

        [SerializeField]
        private bool m_WorldSpaceUV;

        [SerializeField]
        private float m_CornerAngleThreshold = 30f;

        [SerializeField]
        private int m_ColliderDetail = 16;

        [SerializeField]
        [Range(-0.5f, 0.5f)]
        private float m_ColliderOffset;

        [SerializeField]
        private bool m_UpdateCollider = true;

        [SerializeField]
        private bool m_EnableTangents;

        [SerializeField]
        [HideInInspector]
        private bool m_GeometryCached;

        [SerializeField]
        private bool m_UTess2D = true;

        [SerializeField]
        private bool m_UpdateShadow;

        [SerializeField]
        private int m_ShadowDetail = 16;

        [SerializeField]
        [Range(-0.5f, 0.5f)]
        private float m_ShadowOffset = 0.5f;

        [SerializeField]
        private float m_BoundsScale = 2f;

        [SerializeField]
        private SpriteShapeGeometryCreator m_Creator;

        [SerializeField]
        private List<SpriteShapeGeometryModifier> m_Modifiers = new List<SpriteShapeGeometryModifier>();

        [SerializeField]
        private List<Vector2> m_ColliderSegment = new List<Vector2>();

        [SerializeField]
        private List<Vector2> m_ShadowSegment = new List<Vector2>();

        internal int maxArrayCount
        {
            get => m_MaxArrayCount;
            set => m_MaxArrayCount = value;
        }

        internal bool geometryCached
        {
            get => m_GeometryCached;
            set => m_GeometryCached = value;
        }

        internal int splineHashCode => m_ActiveSplineHash;
        internal Sprite[] spriteArray => m_SpriteArray;
        internal SpriteShapeParameters spriteShapeParameters => m_ActiveShapeParameters;

        internal SpriteShapeGeometryCache spriteShapeGeometryCache
        {
            get
            {
                if (!m_SpriteShapeGeometryCache)
                {
                    Component comp = GetComponent<SpriteShapeGeometryCache>();
                    m_SpriteShapeGeometryCache = comp as SpriteShapeGeometryCache;
                }
                return m_SpriteShapeGeometryCache;
            }
        }

        internal Sprite[] edgeSpriteArray => m_EdgeSpriteArray;
        internal Sprite[] cornerSpriteArray => m_CornerSpriteArray;
        public AngleRangeInfo[] angleRangeInfoArray => m_AngleRangeInfoArray;

        public SpriteShapeGeometryCreator spriteShapeCreator
        {
            get
            {
                if (m_Creator == null)
                    m_Creator = SpriteShapeDefaultCreator.defaultInstance;
                return m_Creator;
            }
            set
            {
                if (value != null)
                    m_Creator = value;
            }
        }

        public List<SpriteShapeGeometryModifier> modifiers => m_Modifiers;

        public int spriteShapeHashCode => m_ActiveSpriteShapeHash;

        public bool worldSpaceUVs
        {
            get => m_WorldSpaceUV;
            set => m_WorldSpaceUV = value;
        }

        public float fillPixelsPerUnit
        {
            get => m_FillPixelPerUnit;
            set => m_FillPixelPerUnit = value;
        }

        public bool enableTangents
        {
            get => m_EnableTangents;
            set => m_EnableTangents = value;
        }

        public float stretchTiling
        {
            get => m_StretchTiling;
            set => m_StretchTiling = value;
        }

        public int splineDetail
        {
            get => m_SplineDetail;
            set => m_SplineDetail = Mathf.Max(0, value);
        }

        public int colliderDetail
        {
            get => m_ColliderDetail;
            set => m_ColliderDetail = Mathf.Max(0, value);
        }

        public float colliderOffset
        {
            get => m_ColliderOffset;
            set => m_ColliderOffset = value;
        }

        public float cornerAngleThreshold
        {
            get => m_CornerAngleThreshold;
            set => m_CornerAngleThreshold = value;
        }

        public bool autoUpdateCollider
        {
            get => m_UpdateCollider;
            set => m_UpdateCollider = value;
        }

        public bool optimizeCollider => true;

        public bool optimizeGeometry => true;

        public bool hasCollider => edgeCollider != null || polygonCollider != null;

        public Spline spline => m_Spline;

        public float boundsScale
        {
            get => m_BoundsScale;
            set
            {
                m_BoundsScale = value;
                InitBounds();
            }
        }

        public SpriteShape spriteShape
        {
            get => m_SpriteShape;
            set => m_SpriteShape = value;
        }

        public EdgeCollider2D edgeCollider
        {
            get
            {
                if (!m_EdgeCollider2D)
                    TryGetComponent(out m_EdgeCollider2D);
                return m_EdgeCollider2D;
            }
        }

        public PolygonCollider2D polygonCollider
        {
            get
            {
                if (!m_PolygonCollider2D)
                    TryGetComponent(out m_PolygonCollider2D);
                return m_PolygonCollider2D;
            }
        }

        public SpriteShapeRenderer spriteShapeRenderer
        {
            get
            {
                if (!m_SpriteShapeRenderer)
                    m_SpriteShapeRenderer = GetComponent<SpriteShapeRenderer>();
                return m_SpriteShapeRenderer;
            }
        }

        internal bool adaptiveUV
        {
            get => m_AdaptiveUV;
            set => m_AdaptiveUV = value;
        }

        internal bool stretchUV
        {
            get => m_StretchUV;
            set => m_StretchUV = value;
        }

        internal bool updateShadow
        {
            get => m_UpdateShadow;
            set => m_UpdateShadow = value;
        }

        internal int shadowDetail
        {
            get => m_ShadowDetail;
            set => m_ShadowDetail = Mathf.Max(0, value);
        }

        internal float shadowOffset
        {
            get => m_ShadowOffset;
            set => m_ShadowOffset = value;
        }

        internal void ForceShadowShapeUpdate(bool forceUpdate)
        {
            m_UpdateShadow = forceUpdate;
        }

        internal NativeArray<float2> GetShadowShapeData()
        {
            if (m_ShadowData.IsCreated || m_UpdateShadow)
            {
                BakeMesh().Complete();
                BakeCollider();
            }

            int count = m_ShadowSegment != null ? m_ShadowSegment.Count : 0;
            var result = new NativeArray<float2>(count, Allocator.Temp);
            for (int i = 0; i < count; i++)
            {
                Vector2 p = m_ShadowSegment[i];
                result[i] = new float2(p.x, p.y);
            }
            return result;
        }

        private void DisposeInternal()
        {
            m_JobHandle.Complete();
            m_WaitForBake = false;

            if (m_SpriteShapeGeometryCache != null)
                m_SpriteShapeGeometryCache.ClearPendingUpdate();

            if (m_ColliderData.IsCreated)
                m_ColliderData.Dispose();
            if (m_ShadowData.IsCreated)
                m_ShadowData.Dispose();
            if (m_TangentData.IsCreated)
                m_TangentData.Dispose();
            if (m_Statistics.IsCreated)
                m_Statistics.Dispose();

            if (m_ControlPointsBuffer.IsCreated)
                m_ControlPointsBuffer.Dispose();
            if (m_MetaDataBuffer.IsCreated)
                m_MetaDataBuffer.Dispose();
            if (m_CornerModesBuffer.IsCreated)
                m_CornerModesBuffer.Dispose();
            if (m_AngleRangesBuffer.IsCreated)
                m_AngleRangesBuffer.Dispose();
            if (m_AngleRangeSpritesBuffer.IsCreated)
                m_AngleRangeSpritesBuffer.Dispose();
            if (m_SpriteInfosBuffer.IsCreated)
                m_SpriteInfosBuffer.Dispose();
            if (m_CornerSpriteIndicesBuffer.IsCreated)
                m_CornerSpriteIndicesBuffer.Dispose();

            m_EdgeSpriteArray = Array.Empty<Sprite>();
            m_CornerSpriteArray = Array.Empty<Sprite>();
            m_SpriteArray = Array.Empty<Sprite>();
            m_AngleRangeInfoArray = Array.Empty<AngleRangeInfo>();
            for (int i = 0; i < 8; i++)
                m_CornerSlotToFlatIndex[i] = -1;

            m_ActiveSpriteShapeHash = 0;
            m_ActiveSpriteShape = null;
        }

        private void OnApplicationQuit()
        {
            DisposeInternal();
        }

        private void OnEnable()
        {
            m_DynamicOcclusionOverriden = true;
            m_DynamicOcclusionLocal = spriteShapeRenderer.allowOcclusionWhenDynamic;
            spriteShapeRenderer.allowOcclusionWhenDynamic = false;
            InitBounds();
            UpdateSpriteData();
        }

        private void OnDisable()
        {
            if (m_WaitForBake && spriteShapeRenderer != null)
                UpdateGeometryCache();
            DisposeInternal();
        }

        private void OnDestroy()
        {
            DisposeInternal();
        }

        private void Reset()
        {
            m_SplineDetail = (int)QualityDetail.High;
            m_ColliderDetail = (int)QualityDetail.High;
            m_ShadowDetail = (int)QualityDetail.High;
            m_AdaptiveUV = true;
            m_StretchUV = false;
            m_FillPixelPerUnit = 100f;
            m_StretchTiling = 1f;
            m_WorldSpaceUV = false;
            m_CornerAngleThreshold = 30f;
            m_ColliderOffset = 0f;
            m_ShadowOffset = 0.5f;
            m_UpdateCollider = true;
            m_EnableTangents = false;
            m_BoundsScale = 2f;
            m_UTess2D = true;

            m_Spline = new Spline();
            m_Spline.isOpenEnded = false;
            m_Spline.InsertPointAt(0, new Vector3(-1f, -1f, 0f));
            m_Spline.InsertPointAt(1, new Vector3(-1f, 1f, 0f));
            m_Spline.InsertPointAt(2, new Vector3(1f, 1f, 0f));
            m_Spline.InsertPointAt(3, new Vector3(1f, -1f, 0f));
        }

        private void OnWillRenderObject()
        {
            BakeMesh();
        }

        private void LateUpdate()
        {
            BakeCollider();
        }

        private void OnBecameInvisible()
        {
            InitBounds();
        }

        internal Bounds InitBounds()
        {
            int count = m_Spline != null ? m_Spline.GetPointCount() : 0;
            if (count > 1)
            {
                Vector3 p0 = m_Spline.GetPosition(0);
                var bounds = new Bounds(p0, Vector3.zero);
                for (int i = 1; i < count; i++)
                    bounds.Encapsulate(m_Spline.GetPosition(i));

                bounds.size *= m_BoundsScale;
                if (spriteShapeRenderer != null)
                    spriteShapeRenderer.SetLocalAABB(bounds);
                return bounds;
            }

            var empty = new Bounds(Vector3.zero, Vector3.one);
            if (spriteShapeRenderer != null)
                spriteShapeRenderer.SetLocalAABB(empty);
            return empty;
        }

        public void RefreshSpriteShape()
        {
            m_ActiveSplineHash = 0;
        }

        private bool ValidateSpline()
        {
            int count = m_Spline != null ? m_Spline.GetPointCount() : 0;
            if (count < 2)
                return false;

            for (int i = 0; i < count - 1; i++)
            {
                Vector3 d = m_Spline.GetPosition(i) - m_Spline.GetPosition(i + 1);
                if (d.sqrMagnitude < s_DistanceTolerance)
                {
                    Debug.LogWarningFormat(gameObject,
                        "Control points {0} & {1} are too close to each other. SpriteShape will not be generated for {2}.",
                        i, i + 1, gameObject.name);
                    return false;
                }
            }

            return true;
        }

        private bool ValidateUTess2D()
        {
            return m_UTess2D && !m_TessellationNeedsFallback;
        }

        private static bool MatrixEquals(in Matrix4x4 a, in Matrix4x4 b)
        {
            return a.m00 == b.m00 && a.m01 == b.m01 && a.m02 == b.m02 && a.m03 == b.m03 &&
                   a.m10 == b.m10 && a.m11 == b.m11 && a.m12 == b.m12 && a.m13 == b.m13 &&
                   a.m20 == b.m20 && a.m21 == b.m21 && a.m22 == b.m22 && a.m23 == b.m23 &&
                   a.m30 == b.m30 && a.m31 == b.m31 && a.m32 == b.m32 && a.m33 == b.m33;
        }

        public bool UpdateSpriteShapeParameters()
        {
            bool carpet = m_Spline != null && !m_Spline.isOpenEnded;
            bool smartSprite = true;
            bool spriteBorders = false;
            float borderPivot = 0f;
            Texture2D fillTex = null;

            if (m_SpriteShape != null)
            {
                smartSprite = m_SpriteShape.cornerSprites == null || m_SpriteShape.cornerSprites.Count == 0;
                borderPivot = m_SpriteShape.fillOffset;
                spriteBorders = m_SpriteShape.useSpriteBorders;
                fillTex = m_SpriteShape.fillTexture;
            }
            else
            {
#if UNITY_EDITOR
                fillTex = EditorGUIUtility.whiteTexture;
#endif
            }

            Matrix4x4 xform = m_WorldSpaceUV ? transform.localToWorldMatrix : Matrix4x4.identity;
            uint fillScale = m_StretchUV ? (uint)Mathf.Max(0f, m_StretchTiling) : (uint)Mathf.Max(0f, m_FillPixelPerUnit);
            uint detail = (uint)Mathf.Max(0, m_SplineDetail);
            float angleThresh = (m_CornerAngleThreshold >= 0f && m_CornerAngleThreshold < 90f)
                ? m_CornerAngleThreshold
                : 89.9999f;

            bool changed =
                m_ActiveShapeParameters.carpet != carpet ||
                m_ActiveShapeParameters.adaptiveUV != m_AdaptiveUV ||
                m_ActiveShapeParameters.stretchUV != m_StretchUV ||
                m_ActiveShapeParameters.fillScale != fillScale ||
                m_ActiveShapeParameters.splineDetail != detail ||
                m_ActiveShapeParameters.angleThreshold != angleThresh ||
                m_ActiveShapeParameters.borderPivot != borderPivot ||
                m_ActiveShapeParameters.smartSprite != smartSprite ||
                m_ActiveShapeParameters.spriteBorders != spriteBorders ||
                !ReferenceEquals(m_ActiveShapeParameters.fillTexture, fillTex) ||
                !MatrixEquals(in m_ActiveShapeParameters.transform, in xform);

            if (changed)
            {
                m_ActiveShapeParameters.carpet = carpet;
                m_ActiveShapeParameters.adaptiveUV = m_AdaptiveUV;
                m_ActiveShapeParameters.stretchUV = m_StretchUV;
                m_ActiveShapeParameters.fillScale = fillScale;
                m_ActiveShapeParameters.splineDetail = detail;
                m_ActiveShapeParameters.angleThreshold = angleThresh;
                m_ActiveShapeParameters.borderPivot = borderPivot;
                m_ActiveShapeParameters.smartSprite = smartSprite;
                m_ActiveShapeParameters.spriteBorders = spriteBorders;
                m_ActiveShapeParameters.fillTexture = fillTex;
                m_ActiveShapeParameters.transform = xform;
                m_ActiveSplineHash = 0;
            }

            return changed;
        }

        private void UpdateSpriteData()
        {
            if (m_SpriteShape == null)
            {
                m_EdgeSpriteArray = Array.Empty<Sprite>();
                m_CornerSpriteArray = Array.Empty<Sprite>();
                m_SpriteArray = Array.Empty<Sprite>();
                m_AngleRangeInfoArray = Array.Empty<AngleRangeInfo>();
                for (int i = 0; i < 8; i++)
                    m_CornerSlotToFlatIndex[i] = -1;
                m_ActiveSpriteShape = null;
                m_ActiveSpriteShapeHash = 0;
                SyncSpriteNativeBuffers();
                return;
            }

            var edgeSprites = new List<Sprite>();
            var cornerSprites = new List<Sprite>();
            var rangeInfos = new List<AngleRangeInfo>();

            if (m_SpriteShape.angleRanges != null && m_SpriteShape.angleRanges.Count > 0)
            {
                var sortedRanges = new List<AngleRange>(m_SpriteShape.angleRanges.Count);
                for (int i = 0; i < m_SpriteShape.angleRanges.Count; i++)
                {
                    var ar = m_SpriteShape.angleRanges[i];
                    if (ar != null)
                        sortedRanges.Add(ar);
                }

                sortedRanges.Sort((a, b) => a.order.CompareTo(b.order));

                for (int r = 0; r < sortedRanges.Count; r++)
                {
                    var ar = sortedRanges[r];
                    if (ar.sprites == null || ar.sprites.Count == 0)
                        continue;

                    bool hasAnyValid = false;
                    for (int s = 0; s < ar.sprites.Count; s++)
                    {
                        if (ar.sprites[s] != null)
                        {
                            hasAnyValid = true;
                            break;
                        }
                    }

                    if (!hasAnyValid)
                        continue;

                    var spriteIndices = new int[ar.sprites.Count];
                    for (int s = 0; s < ar.sprites.Count; s++)
                    {
                        spriteIndices[s] = edgeSprites.Count;
                        edgeSprites.Add(ar.sprites[s]);
                    }

                    rangeInfos.Add(new AngleRangeInfo
                    {
                        start = ar.start,
                        end = ar.end,
                        order = (uint)Mathf.Max(0, ar.order),
                        sprites = spriteIndices
                    });
                }
            }

            for (int i = 0; i < 8; i++)
                m_CornerSlotToFlatIndex[i] = -1;

            if (m_SpriteShape.cornerSprites != null)
            {
                for (int i = 0; i < m_SpriteShape.cornerSprites.Count; i++)
                {
                    var cs = m_SpriteShape.cornerSprites[i];
                    if (cs == null || cs.sprites == null || cs.sprites.Count == 0)
                        continue;

                    Sprite sp = null;
                    for (int k = 0; k < cs.sprites.Count; k++)
                    {
                        if (cs.sprites[k] != null)
                        {
                            sp = cs.sprites[k];
                            break;
                        }
                    }

                    if (sp != null)
                    {
                        int ctIdx = (int)cs.cornerType;
                        int flatIdx = edgeSprites.Count + cornerSprites.Count;
                        cornerSprites.Add(sp);
                        if (ctIdx >= 0 && ctIdx < 8)
                            m_CornerSlotToFlatIndex[ctIdx] = flatIdx;
                    }
                }
            }

            m_EdgeSpriteArray = edgeSprites.ToArray();
            m_CornerSpriteArray = cornerSprites.ToArray();
            m_AngleRangeInfoArray = rangeInfos.ToArray();

            int totalSprites = m_EdgeSpriteArray.Length + m_CornerSpriteArray.Length;
            m_SpriteArray = new Sprite[totalSprites];
            for (int i = 0; i < m_EdgeSpriteArray.Length; i++)
                m_SpriteArray[i] = m_EdgeSpriteArray[i];
            for (int i = 0; i < m_CornerSpriteArray.Length; i++)
                m_SpriteArray[m_EdgeSpriteArray.Length + i] = m_CornerSpriteArray[i];

            m_ActiveSpriteShape = m_SpriteShape;
            m_ActiveSpriteShapeHash = SpriteShape.GetSpriteShapeHashCode(m_SpriteShape);

            // Refresh native sprite metadata buffers
            SyncSpriteNativeBuffers();
        }

        private void SyncSpriteNativeBuffers()
        {
            m_JobHandle.Complete();

            int rangeCount = m_AngleRangeInfoArray.Length;
            int totalRangeSprites = 0;
            for (int i = 0; i < rangeCount; i++)
                totalRangeSprites += m_AngleRangeInfoArray[i].sprites != null ? m_AngleRangeInfoArray[i].sprites.Length : 0;

            EnsureBuffer(ref m_AngleRangesBuffer, rangeCount);
            EnsureBuffer(ref m_AngleRangeSpritesBuffer, totalRangeSprites);

            int spOffset = 0;
            for (int i = 0; i < rangeCount; i++)
            {
                var info = m_AngleRangeInfoArray[i];
                int len = info.sprites != null ? info.sprites.Length : 0;
                m_AngleRangesBuffer[i] = new AngleRangeData
                {
                    start = info.start,
                    end = info.end,
                    order = (int)info.order,
                    spriteStart = spOffset,
                    spriteCount = len
                };
                for (int k = 0; k < len; k++)
                    m_AngleRangeSpritesBuffer[spOffset + k] = info.sprites[k];
                spOffset += len;
            }

            int totalSprites = m_SpriteArray.Length;
            EnsureBuffer(ref m_SpriteInfosBuffer, totalSprites);
            for (int i = 0; i < totalSprites; i++)
            {
                var sp = m_SpriteArray[i];
                if (sp == null || sp.texture == null)
                {
                    m_SpriteInfosBuffer[i] = default;
                    continue;
                }

                Texture2D tex = sp.texture;
                float texW = Mathf.Max(tex.width, 1);
                float texH = Mathf.Max(tex.height, 1);
                Rect rect = sp.rect;
                Rect texRect = sp.textureRect;
                Vector4 border = sp.border;
                Vector2 pivot = sp.pivot;

                byte flags = 1; // valid
                if (sp.packed && sp.packingMode == SpritePackingMode.Tight)
                    flags |= 2;
                if (border.x + border.z >= rect.width)
                    flags |= 4;

                m_SpriteInfosBuffer[i] = new SpriteMetaInfo
                {
                    uvRect = new float4(
                        texRect.xMin / texW,
                        texRect.yMin / texH,
                        texRect.xMax / texW,
                        texRect.yMax / texH),
                    border = new float4(border.x, border.y, border.z, border.w),
                    rectSize = new float2(rect.width, rect.height),
                    pivotNorm = new float2(
                        rect.width > 1e-4f ? pivot.x / rect.width : 0.5f,
                        rect.height > 1e-4f ? pivot.y / rect.height : 0.5f),
                    pixelsPerUnit = sp.pixelsPerUnit,
                    flags = flags
                };
            }

            EnsureBuffer(ref m_CornerSpriteIndicesBuffer, 8);
            for (int i = 0; i < 8; i++)
                m_CornerSpriteIndicesBuffer[i] = m_CornerSlotToFlatIndex[i];
        }

        private static void EnsureBuffer<T>(ref NativeArray<T> buf, int length) where T : struct
        {
            if (buf.IsCreated && buf.Length == length)
                return;
            if (buf.IsCreated)
                buf.Dispose();
            buf = new NativeArray<T>(length, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
        }

        private int ComputeSplineStateHash()
        {
            unchecked
            {
                int hash = m_Spline != null ? m_Spline.GetHashCode() : 0;
                hash = (hash * 397) ^ m_FillPixelPerUnit.GetHashCode();
                hash = (hash * 397) ^ m_StretchTiling.GetHashCode();
                hash = (hash * 397) ^ m_SplineDetail;
                hash = (hash * 397) ^ (m_AdaptiveUV ? 1 : 0);
                hash = (hash * 397) ^ (m_StretchUV ? 1 : 0);
                hash = (hash * 397) ^ (m_WorldSpaceUV ? 1 : 0);
                hash = (hash * 397) ^ m_CornerAngleThreshold.GetHashCode();
                hash = (hash * 397) ^ m_ColliderDetail;
                hash = (hash * 397) ^ m_ColliderOffset.GetHashCode();
                hash = (hash * 397) ^ (m_UpdateCollider ? 1 : 0);
                hash = (hash * 397) ^ (m_EnableTangents ? 1 : 0);
                hash = (hash * 397) ^ (m_UTess2D ? 1 : 0);
                hash = (hash * 397) ^ (m_UpdateShadow ? 1 : 0);
                hash = (hash * 397) ^ m_ShadowDetail;
                hash = (hash * 397) ^ m_ShadowOffset.GetHashCode();
                hash = (hash * 397) ^ (hasCollider ? 1 : 0);

                var creator = spriteShapeCreator;
                if (creator != null)
                    hash = (hash * 397) ^ creator.GetVersion();

                if (m_Modifiers != null)
                {
                    int modCount = m_Modifiers.Count;
                    hash = (hash * 397) ^ modCount;
                    for (int i = 0; i < modCount; i++)
                    {
                        var mod = m_Modifiers[i];
                        if (mod != null)
                            hash = (hash * 397) ^ mod.GetVersion();
                    }
                }

                // Never allow valid hash to collide with 0 sentinel
                return hash == 0 ? 1 : hash;
            }
        }

        private bool HasSpriteShapeChanged()
        {
            if (!ReferenceEquals(m_ActiveSpriteShape, m_SpriteShape))
                return true;
            int hash = SpriteShape.GetSpriteShapeHashCode(m_SpriteShape);
            return hash != m_ActiveSpriteShapeHash;
        }

        private bool HasSplineDataChanged(out int newSplineHash)
        {
            newSplineHash = ComputeSplineStateHash();
            return newSplineHash != m_ActiveSplineHash || m_TessellationNeedsFallback;
        }

        public JobHandle BakeMesh()
        {
            // Fast path for geometry cache in player / playmode (only when valid cached data exists)
            if (m_GeometryCached && spriteShapeGeometryCache != null && spriteShapeGeometryCache.hasCachedData && Application.isPlaying)
            {
                if (spriteShapeGeometryCache.requiresUpload)
                {
                    UpdateSpriteShapeParameters();
                    if (HasSpriteShapeChanged())
                        UpdateSpriteData();
                    var cachedHandle = spriteShapeGeometryCache.Upload(spriteShapeRenderer, this);
                    if (m_DynamicOcclusionOverriden && spriteShapeRenderer != null)
                    {
                        spriteShapeRenderer.allowOcclusionWhenDynamic = m_DynamicOcclusionLocal;
                        m_DynamicOcclusionOverriden = false;
                    }
                    return cachedHandle;
                }
                return default;
            }

            if (!ValidateSpline())
                return default;

            bool paramsChanged = UpdateSpriteShapeParameters();
            bool profileChanged = HasSpriteShapeChanged();
            bool splineChanged = HasSplineDataChanged(out int newSplineHash);

            if (!paramsChanged && !profileChanged && !splineChanged)
                return default;

            m_JobHandle.Complete();

            if (profileChanged)
                UpdateSpriteData();

            var creator = spriteShapeCreator;
            if (creator == null)
                return default;

            int vertexArrayCount = creator.GetVertexArrayCount(this);
            if (vertexArrayCount <= 0)
                return default;

            m_MaxArrayCount = vertexArrayCount;
            var sr = spriteShapeRenderer;
            if (sr == null)
                return default;

            NativeArray<ushort> indices;
            NativeSlice<Vector3> positions;
            NativeSlice<Vector2> texCoords;
            NativeSlice<Vector4> tangents;

            if (m_EnableTangents)
            {
                sr.GetChannels(vertexArrayCount, out indices, out positions, out texCoords, out tangents);
            }
            else
            {
                sr.GetChannels(vertexArrayCount, out indices, out positions, out texCoords);
                EnsureBuffer(ref m_TangentData, 1);
                tangents = new NativeSlice<Vector4>(m_TangentData);
            }

            int pointCount = m_Spline.GetPointCount();
            var segments = sr.GetSegments(Mathf.Max(pointCount * 8, 16));

            if (m_ColliderData.IsCreated)
                m_ColliderData.Dispose();
            m_ColliderData = new NativeArray<float2>(Mathf.Max(vertexArrayCount, 32), Allocator.Persistent);

            if (m_ShadowData.IsCreated)
                m_ShadowData.Dispose();
            m_ShadowData = new NativeArray<float2>(m_UpdateShadow ? Mathf.Max(vertexArrayCount, 32) : 0, Allocator.Persistent);

            EnsureBuffer(ref m_Statistics, 1);
            m_Statistics[0] = default;

            JobHandle handle = creator.MakeCreatorJob(
                this,
                indices,
                positions,
                texCoords,
                tangents,
                segments,
                m_ColliderData);

            if (m_Modifiers != null)
            {
                int modCount = m_Modifiers.Count;
                for (int i = 0; i < modCount; i++)
                {
                    var mod = m_Modifiers[i];
                    if (mod != null)
                    {
                        handle = mod.MakeModifierJob(
                            handle,
                            this,
                            indices,
                            positions,
                            texCoords,
                            tangents,
                            segments,
                            m_ColliderData);
                    }
                }
            }

            sr.Prepare(handle, m_ActiveShapeParameters, m_SpriteArray);
            JobHandle.ScheduleBatchedJobs();

            m_JobHandle = handle;
            m_WaitForBake = true;
            m_ActiveSplineHash = newSplineHash;

            if (m_DynamicOcclusionOverriden)
            {
                sr.allowOcclusionWhenDynamic = m_DynamicOcclusionLocal;
                m_DynamicOcclusionOverriden = false;
            }

            if (m_GeometryCached && spriteShapeGeometryCache != null)
            {
                spriteShapeGeometryCache.SetGeometryCache(
                    vertexArrayCount,
                    positions,
                    texCoords,
                    tangents,
                    indices,
                    segments);
            }

            return handle;
        }

        internal JobHandle ScheduleDefaultGeneratorJob(
            NativeArray<ushort> indices,
            NativeSlice<Vector3> positions,
            NativeSlice<Vector2> texCoords,
            NativeSlice<Vector4> tangents,
            NativeArray<SpriteShapeSegment> segments,
            NativeArray<float2> colliderData)
        {
            int cpCount = m_Spline.GetPointCount();
            EnsureBuffer(ref m_ControlPointsBuffer, cpCount);
            EnsureBuffer(ref m_MetaDataBuffer, cpCount);
            EnsureBuffer(ref m_CornerModesBuffer, cpCount);

            for (int i = 0; i < cpCount; i++)
            {
                var cp = m_Spline.GetControlPoint(i);
                bool linear = cp.mode == ShapeTangentMode.Linear;
                m_ControlPointsBuffer[i] = new ShapeControlPoint
                {
                    position = cp.position,
                    leftTangent = linear ? Vector3.zero : cp.leftTangent,
                    rightTangent = linear ? Vector3.zero : cp.rightTangent,
                    mode = (int)cp.mode
                };
                Corner cm = m_Spline.GetCornerMode(i);
                m_MetaDataBuffer[i] = new SpriteShapeMetaData
                {
                    height = cp.height,
                    bevelCutoff = 0f,
                    bevelSize = 0f,
                    spriteIndex = (uint)Mathf.Max(0, cp.spriteIndex),
                    corner = cm != Corner.Disable
                };
                m_CornerModesBuffer[i] = (int)cm;
            }

            if (!m_AngleRangesBuffer.IsCreated || !m_AngleRangeSpritesBuffer.IsCreated || !m_SpriteInfosBuffer.IsCreated || !m_CornerSpriteIndicesBuffer.IsCreated)
            {
                SyncSpriteNativeBuffers();
            }

            Texture2D fillTex = m_ActiveShapeParameters.fillTexture;
            float2 fillTexSize = fillTex != null
                ? new float2(fillTex.width, fillTex.height)
                : new float2(1f, 1f);

            byte flags = 0;
            if (m_ActiveShapeParameters.carpet) flags |= 1;
            if (m_ActiveShapeParameters.smartSprite) flags |= 2;
            if (m_ActiveShapeParameters.adaptiveUV) flags |= 4;
            if (m_ActiveShapeParameters.spriteBorders) flags |= 8;
            if (m_ActiveShapeParameters.stretchUV) flags |= 16;
            if (m_WorldSpaceUV) flags |= 32;
            if (m_EnableTangents) flags |= 64;
            if (ValidateUTess2D()) flags |= 128;

            byte extraFlags = 0;
            if (fillTex != null) extraFlags |= 1;
            if (m_TessellationNeedsFallback) extraFlags |= 2;
            if (m_UpdateCollider && hasCollider) extraFlags |= 4;
            if (m_UpdateShadow) extraFlags |= 8;

            var job = new SpriteShapeGenerator
            {
                m_ControlPoints = m_ControlPointsBuffer,
                m_MetaData = m_MetaDataBuffer,
                m_CornerModes = m_CornerModesBuffer,
                m_AngleRanges = m_AngleRangesBuffer,
                m_AngleRangeSprites = m_AngleRangeSpritesBuffer,
                m_SpriteInfos = m_SpriteInfosBuffer,
                m_CornerSpriteIndices = m_CornerSpriteIndicesBuffer,
                m_Transform = (float4x4)m_ActiveShapeParameters.transform,
                m_FillTexSize = fillTexSize,
                m_FillPixelsPerUnit = m_FillPixelPerUnit,
                m_StretchTiling = m_StretchTiling,
                m_AngleThreshold = m_ActiveShapeParameters.angleThreshold,
                m_BorderPivot = m_ActiveShapeParameters.borderPivot,
                m_SplineDetail = m_SplineDetail,
                m_ColliderDetail = m_ColliderDetail,
                m_ColliderOffset = m_ColliderOffset,
                m_ShadowDetail = m_ShadowDetail,
                m_ShadowOffset = m_ShadowOffset,
                m_EdgeSpriteCount = m_EdgeSpriteArray.Length,
                m_Flags = flags,
                m_ExtraFlags = extraFlags,
                m_IndexArray = indices,
                m_PosArray = positions,
                m_Uv0Array = texCoords,
                m_TanArray = tangents,
                m_GeomArray = segments,
                m_Bounds = spriteShapeRenderer.GetBounds(),
                m_ColliderData = colliderData,
                m_ShadowData = m_ShadowData,
                m_Stats = m_Statistics
            };

            return job.Schedule();
        }

        private static void ReadTerminatedPoints(NativeArray<float2> src, List<Vector2> dst)
        {
            dst.Clear();
            if (!src.IsCreated || src.Length == 0)
                return;

            int maxLen = Mathf.Min(src.Length, short.MaxValue - 1);
            for (int i = 0; i < maxLen; i++)
            {
                float2 p = src[i];
                if (p.x == 0f && p.y == 0f)
                {
                    if (i + 1 >= maxLen || (src[i + 1].x == 0f && src[i + 1].y == 0f))
                        break;
                }
                dst.Add(new Vector2(p.x, p.y));
            }
        }

        public void BakeCollider()
        {
            if (!m_WaitForBake && !m_ColliderData.IsCreated && !m_ShadowData.IsCreated)
                return;

            m_JobHandle.Complete();
            m_WaitForBake = false;

            if (m_Statistics.IsCreated && m_Statistics.Length > 0)
            {
                var status = m_Statistics[0].status;
                if (status != SpriteShapeGeneratorResult.Success)
                {
                    switch (status)
                    {
                        case SpriteShapeGeneratorResult.ErrorDefaultQuadCreated:
                            Debug.LogWarning("SpriteShape fill tessellation fell back to secondary tessellator.", this);
                            m_TessellationNeedsFallback = true;
                            m_ActiveSplineHash = 0;
                            break;
                        case SpriteShapeGeneratorResult.ErrorVertexLimitReached:
                            Debug.LogWarning("SpriteShape reached the 65536 vertex limit.", this);
                            break;
                        case SpriteShapeGeneratorResult.ErrorSpritesTightPacked:
                            Debug.LogWarning("SpriteShape edge sprite is tight-packed; use FullRect mesh type.", this);
                            break;
                        case SpriteShapeGeneratorResult.ErrorSpritesWrongBorder:
                            Debug.LogWarning("SpriteShape edge sprite has invalid 9-slice borders.", this);
                            break;
                    }
                }
                else if (m_TessellationNeedsFallback)
                {
                    m_TessellationNeedsFallback = false;
                }
            }

            if (m_ShadowData.IsCreated)
            {
                if (m_UpdateShadow)
                {
                    if (m_ShadowSegment == null)
                        m_ShadowSegment = new List<Vector2>();
                    ReadTerminatedPoints(m_ShadowData, m_ShadowSegment);
                }
                m_ShadowData.Dispose();
            }

            if (m_ColliderData.IsCreated)
            {
                if (m_UpdateCollider && hasCollider)
                {
                    if (m_ColliderSegment == null)
                        m_ColliderSegment = new List<Vector2>();
                    ReadTerminatedPoints(m_ColliderData, m_ColliderSegment);

                    int count = m_ColliderSegment.Count;
                    if (count >= 2)
                    {
                        if (m_ColliderPointsArray.Length != count)
                            m_ColliderPointsArray = new Vector2[count];
                        for (int i = 0; i < count; i++)
                            m_ColliderPointsArray[i] = m_ColliderSegment[i];

                        if (polygonCollider != null && count >= 3)
                            polygonCollider.points = m_ColliderPointsArray;

                        if (edgeCollider != null)
                        {
                            bool shouldCloseEdge = m_Spline != null && !m_Spline.isOpenEnded && count >= 3 &&
                                (m_ColliderSegment[0] - m_ColliderSegment[count - 1]).sqrMagnitude > 1e-8f;
                            if (shouldCloseEdge)
                            {
                                int closedCount = count + 1;
                                if (m_EdgeColliderPointsArray.Length != closedCount)
                                    m_EdgeColliderPointsArray = new Vector2[closedCount];
                                for (int i = 0; i < count; i++)
                                    m_EdgeColliderPointsArray[i] = m_ColliderSegment[i];
                                m_EdgeColliderPointsArray[count] = m_ColliderSegment[0];
                                edgeCollider.points = m_EdgeColliderPointsArray;
                            }
                            else
                            {
                                edgeCollider.points = m_ColliderPointsArray;
                            }
                        }
                    }
                }

                m_ColliderData.Dispose();
            }

            UpdateGeometryCache();
        }

        internal void UpdateGeometryCache()
        {
            if (m_GeometryCached && spriteShapeGeometryCache != null && spriteShapeGeometryCache.requiresUpdate)
            {
                m_JobHandle.Complete();
                spriteShapeGeometryCache.UpdateGeometryCache();
            }
        }
    }
}
