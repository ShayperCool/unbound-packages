using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Scripting;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.U2D;
using UnityEngine.U2D.Common;

namespace UnityEngine.U2D.Animation
{
    public enum DeformationMethods
    {
        Cpu = 0,
        Gpu = 1,
        None = 2
    }

    public enum SpriteSkinState
    {
        SpriteNotFound = 0,
        SpriteHasNoSkinningInformation = 1,
        SpriteHasNoWeights = 2,
        RootTransformNotFound = 3,
        InvalidTransformArray = 4,
        InvalidTransformArrayLength = 5,
        TransformArrayContainsNull = 6,
        InvalidBoneWeights = 7,
        Ready = 8
    }

    [RequireComponent(typeof(SpriteRenderer))]
    [DisallowMultipleComponent]
    [ExecuteInEditMode]
    [DefaultExecutionOrder(UpdateOrder.spriteSkinUpdateOrder)]
    [AddComponentMenu("2D Animation/Sprite Skin")]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.2d.animation@10.2/manual/SpriteSkin.html")]
    [Icon("Packages/com.unity.2d.animation/Editor/Assets/ComponentIcons/Animation.SpriteSkin.asset")]
    [Preserve]
    [MovedFrom("UnityEngine.U2D.Experimental.Animation")]
    public sealed unsafe class SpriteSkin : MonoBehaviour, ISerializationCallbackReceiver, IPreviewable
    {
        [SerializeField]
        private Transform m_RootBone;

        [SerializeField]
        private Transform[] m_BoneTransforms = Array.Empty<Transform>();

        [SerializeField]
        private Bounds m_Bounds;

        [SerializeField]
        private bool m_AlwaysUpdate = true;

        [SerializeField]
        private bool m_AutoRebind = false;

        [NonSerialized]
        private bool m_ForceCpuDeformation = false;

        [NonSerialized]
        private SpriteRenderer m_SpriteRenderer;

        [NonSerialized]
        private Sprite m_CachedSprite;

        [NonSerialized]
        private int m_VertexCount;

        [NonSerialized]
        private int m_VertexStride;

        [NonSerialized]
        private int m_TangentOffset;

        [NonSerialized]
        private bool m_HasNormals;

        [NonSerialized]
        private bool m_HasTangents;

        [NonSerialized]
        private bool m_BoneWeightsValidated;

        [NonSerialized]
        private bool m_BoneWeightsValid;

        [NonSerialized]
        private SpriteSkinState m_CurrentState = SpriteSkinState.SpriteNotFound;

        [NonSerialized]
        private NativeArray<byte> m_DeformedBuffer;

        [NonSerialized]
        private Matrix4x4[] m_ScratchBoneMatrices;

        [NonSerialized]
        private bool m_HasCurrentDeformedVertices;

        [NonSerialized]
        private int m_VertexDeformationHash;

        [NonSerialized]
        private NativeArray<Vector3> m_OutlineVertices;

        [NonSerialized]
        private NativeArray<int> m_OutlineIndices;

        [NonSerialized]
        private bool m_OutlineIndicesBuilt;

        [NonSerialized]
        private bool m_SpriteChangeCallbackRegistered;

        [NonSerialized]
        private bool m_IsRegistered;

        [NonSerialized]
        internal int deformationIndex = -1;

        [NonSerialized]
        internal int containerIndex = -1;

        [NonSerialized]
        internal DeformationMethods activeDeformationMethod = DeformationMethods.None;

        public Transform rootBone => m_RootBone;

        public Transform[] boneTransforms => m_BoneTransforms;

        public bool alwaysUpdate
        {
            get => m_AlwaysUpdate;
            set => m_AlwaysUpdate = value;
        }

        public bool autoRebind
        {
            get => m_AutoRebind;
            set
            {
                if (m_AutoRebind != value)
                {
                    m_AutoRebind = value;
                    var sr = spriteRenderer;
                    if (m_AutoRebind && sr != null && sr.sprite != null)
                    {
                        TryAutoRebind(sr.sprite);
                        m_CurrentState = Validate();
                        if (m_CurrentState != SpriteSkinState.Ready)
                            InvalidateDeformedState();
                    }
                }
            }
        }

        public bool forceCpuDeformation
        {
            get => m_ForceCpuDeformation;
            set
            {
                if (m_ForceCpuDeformation != value)
                {
                    m_ForceCpuDeformation = value;
                    if (m_IsRegistered)
                        DeformationManager.instance.RefreshSpriteSkinMethod(this);
                }
            }
        }

        internal SpriteRenderer spriteRenderer
        {
            get
            {
                if (m_SpriteRenderer == null)
                    m_SpriteRenderer = GetComponent<SpriteRenderer>();
                return m_SpriteRenderer;
            }
        }

        internal SpriteSkinState currentState => m_CurrentState;

        internal bool isValid => Validate() == SpriteSkinState.Ready;

        internal int vertexDeformationHash => m_HasCurrentDeformedVertices ? m_VertexDeformationHash : 0;

        internal NativeArray<Vector3> outlineVertices
        {
            get
            {
                EnsureOutlineData();
                return m_OutlineVertices;
            }
        }

        internal NativeArray<int> outlineIndices
        {
            get
            {
                EnsureOutlineData();
                return m_OutlineIndices;
            }
        }

        internal Bounds bounds
        {
            get => m_Bounds;
            set => m_Bounds = value;
        }

        private void Awake()
        {
            m_SpriteRenderer = GetComponent<SpriteRenderer>();
        }

        private void OnEnable()
        {
            m_SpriteRenderer = GetComponent<SpriteRenderer>();
            if (m_SpriteRenderer != null && !m_SpriteChangeCallbackRegistered)
            {
                m_SpriteRenderer.RegisterSpriteChangeCallback(OnSpriteChanged);
                m_SpriteChangeCallbackRegistered = true;
            }

            RefreshSpriteCache();
            m_CurrentState = Validate();
            RegisterWithDeformationManager();
            SpriteSkinContainer.instance.AddSpriteSkin(this);
        }

        private void OnDisable()
        {
            UnregisterFromDeformationManager();
            SpriteSkinContainer.instance.RemoveSpriteSkin(this);

            if (m_SpriteRenderer != null && m_SpriteChangeCallbackRegistered)
            {
                m_SpriteRenderer.UnregisterSpriteChangeCallback(OnSpriteChanged);
                m_SpriteChangeCallbackRegistered = false;
            }

            ReleaseDeformedBuffer();
            if (m_SpriteRenderer != null)
                m_SpriteRenderer.DeactivateDeformableBuffer();
        }

        private void OnDestroy()
        {
            UnregisterFromDeformationManager();
            SpriteSkinContainer.instance.RemoveSpriteSkin(this);

            if (m_SpriteChangeCallbackRegistered)
            {
                if (m_SpriteRenderer != null)
                    m_SpriteRenderer.UnregisterSpriteChangeCallback(OnSpriteChanged);
                m_SpriteChangeCallbackRegistered = false;
            }

            ReleaseDeformedBuffer();
            ReleaseOutlineBuffers();
            m_CachedSprite = null;
            m_ScratchBoneMatrices = null;
        }

        private void OnSpriteChanged(SpriteRenderer renderer)
        {
            HandleSpriteChange(renderer != null ? renderer.sprite : null);
        }

        internal void HandleSpriteChange(Sprite newSprite)
        {
            if (ReferenceEquals(m_CachedSprite, newSprite))
                return;

            m_CachedSprite = newSprite;
            m_BoneWeightsValidated = false;
            m_BoneWeightsValid = false;
            m_HasCurrentDeformedVertices = false;
            m_VertexDeformationHash = 0;
            m_OutlineIndicesBuilt = false;

            if (m_AutoRebind && newSprite != null && m_RootBone != null)
                TryAutoRebind(newSprite);

            RefreshSpriteCache();
            m_CurrentState = Validate();

            if (m_CurrentState != SpriteSkinState.Ready)
                InvalidateDeformedState();
        }

        public void OnBeforeSerialize()
        {
        }

        public void OnAfterDeserialize()
        {
        }

        public void OnPreviewUpdate()
        {
            if (isActiveAndEnabled && m_CurrentState == SpriteSkinState.Ready)
                DeformCpu();
        }

        public SpriteSkinState SetRootBone(Transform rootBoneTransform)
        {
            m_RootBone = rootBoneTransform;
            m_CurrentState = Validate();
            if (m_CurrentState != SpriteSkinState.Ready)
                InvalidateDeformedState();
            return m_CurrentState;
        }

        public SpriteSkinState SetBoneTransforms(Transform[] boneTransformsArray)
        {
            m_BoneTransforms = boneTransformsArray;
            m_CurrentState = Validate();
            if (m_CurrentState != SpriteSkinState.Ready)
                InvalidateDeformedState();
            return m_CurrentState;
        }

        private static Quaternion SafeMatrixRotation(in Matrix4x4 m)
        {
            Vector3 c0 = new Vector3(m.m00, m.m10, m.m20);
            Vector3 c1 = new Vector3(m.m01, m.m11, m.m21);
            Vector3 c2 = new Vector3(m.m02, m.m12, m.m22);

            float l0 = c0.magnitude;
            float l1 = c1.magnitude;
            float l2 = c2.magnitude;
            if (l0 < 1e-6f || l1 < 1e-6f || l2 < 1e-6f)
                return Quaternion.identity;

            c0 /= l0;
            c1 /= l1;
            c2 /= l2;

            // Ensure right-handed orthonormal frame even when root has negative scale.
            if (Vector3.Dot(Vector3.Cross(c0, c1), c2) < 0f)
                c2 = -c2;

            Vector3 forward = c2;
            Vector3 up = Vector3.Cross(forward, c0);
            if (up.sqrMagnitude < 1e-10f)
                return Quaternion.identity;

            return Quaternion.LookRotation(forward, up.normalized);
        }

        public bool ResetBindPose()
        {
            SpriteSkinState state = Validate();
            m_CurrentState = state;
            if (state != SpriteSkinState.Ready)
                return false;

            Sprite sprite = spriteRenderer.sprite;
            NativeArray<Matrix4x4> bindPoses = sprite.GetBindPoses();
            int boneCount = bindPoses.Length;
            if (boneCount == 0 || m_BoneTransforms == null || m_BoneTransforms.Length != boneCount)
                return false;

            // Keep m_RootBone anchored at its current world transform.
            int rootIndex = -1;
            for (int i = 0; i < boneCount; i++)
            {
                if (m_BoneTransforms[i] == m_RootBone)
                {
                    rootIndex = i;
                    break;
                }
            }

            Matrix4x4 anchorMatrix = rootIndex >= 0
                ? m_RootBone.localToWorldMatrix * bindPoses[rootIndex]
                : m_RootBone.localToWorldMatrix;

            var targetPositions = new Vector3[boneCount];
            var targetRotations = new Quaternion[boneCount];
            var depths = new int[boneCount];
            var order = new int[boneCount];

            for (int i = 0; i < boneCount; i++)
            {
                Matrix4x4 worldMat = anchorMatrix * bindPoses[i].inverse;
                targetPositions[i] = new Vector3(worldMat.m03, worldMat.m13, worldMat.m23);
                targetRotations[i] = SafeMatrixRotation(worldMat);
                order[i] = i;

                int d = 0;
                Transform p = m_BoneTransforms[i].parent;
                while (p != null)
                {
                    d++;
                    p = p.parent;
                }
                depths[i] = d;
            }

            // Sort parent-before-child by hierarchy depth.
            for (int i = 1; i < boneCount; i++)
            {
                int key = order[i];
                int keyDepth = depths[key];
                int j = i - 1;
                while (j >= 0 && depths[order[j]] > keyDepth)
                {
                    order[j + 1] = order[j];
                    j--;
                }
                order[j + 1] = key;
            }

            for (int k = 0; k < boneCount; k++)
            {
                int idx = order[k];
                Transform bone = m_BoneTransforms[idx];
                if (bone == m_RootBone)
                    continue;

                bone.localScale = Vector3.one;
                bone.position = targetPositions[idx];
                bone.rotation = targetRotations[idx];
            }

            return true;
        }

        public bool HasCurrentDeformedVertices()
        {
            return m_HasCurrentDeformedVertices && m_DeformedBuffer.IsCreated && m_VertexCount > 0;
        }

        public IEnumerable<Vector3> GetDeformedVertexPositionData()
        {
            if (!HasCurrentDeformedVertices())
                throw new InvalidOperationException("SpriteSkin does not have current deformed vertex positions.");

            byte* ptr = (byte*)NativeArrayUnsafeUtility.GetUnsafeReadOnlyPtr(m_DeformedBuffer);
            var slice = NativeSliceUnsafeUtility.ConvertExistingDataToNativeSlice<Vector3>(ptr, m_VertexStride, m_VertexCount);
            NativeSliceUnsafeUtility.SetAtomicSafetyHandle(ref slice, NativeArrayUnsafeUtility.GetAtomicSafetyHandle(m_DeformedBuffer));
            return slice;
        }

        public IEnumerable<Vector4> GetDeformedVertexTangentData()
        {
            if (!HasCurrentDeformedVertices() || !m_HasTangents)
                throw new InvalidOperationException("SpriteSkin does not have current deformed vertex tangents.");

            byte* ptr = (byte*)NativeArrayUnsafeUtility.GetUnsafeReadOnlyPtr(m_DeformedBuffer) + m_TangentOffset;
            var slice = NativeSliceUnsafeUtility.ConvertExistingDataToNativeSlice<Vector4>(ptr, m_VertexStride, m_VertexCount);
            NativeSliceUnsafeUtility.SetAtomicSafetyHandle(ref slice, NativeArrayUnsafeUtility.GetAtomicSafetyHandle(m_DeformedBuffer));
            return slice;
        }

        internal SpriteSkinState Validate()
        {
            var sr = spriteRenderer;
            if (sr == null)
                return SpriteSkinState.SpriteNotFound;

            Sprite sprite = sr.sprite;
            if (sprite == null)
                return SpriteSkinState.SpriteNotFound;

            if (!ReferenceEquals(m_CachedSprite, sprite))
            {
                m_CachedSprite = sprite;
                m_BoneWeightsValidated = false;
                m_BoneWeightsValid = false;
                RefreshSpriteCache();
            }

            NativeArray<Matrix4x4> bindPoses = sprite.GetBindPoses();
            if (bindPoses.Length == 0)
                return SpriteSkinState.SpriteHasNoSkinningInformation;

            if (!sprite.HasVertexAttribute(VertexAttribute.BlendWeight))
                return SpriteSkinState.SpriteHasNoWeights;

            if (m_RootBone == null)
                return SpriteSkinState.RootTransformNotFound;

            if (m_BoneTransforms == null)
                return SpriteSkinState.InvalidTransformArray;

            if (m_BoneTransforms.Length != bindPoses.Length)
                return SpriteSkinState.InvalidTransformArrayLength;

            for (int i = 0; i < m_BoneTransforms.Length; i++)
            {
                if (m_BoneTransforms[i] == null)
                    return SpriteSkinState.TransformArrayContainsNull;
            }

            if (!ValidateBoneWeights(sprite, bindPoses.Length))
                return SpriteSkinState.InvalidBoneWeights;

            return SpriteSkinState.Ready;
        }

        private static bool IsWeightChannelValid(float weight, int boneIndex, int boneCount)
        {
            if (!float.IsFinite(weight) || weight < 0f)
                return false;
            if (weight > 0f && (boneIndex < 0 || boneIndex >= boneCount))
                return false;
            return true;
        }

        private bool ValidateBoneWeights(Sprite sprite, int boneCount)
        {
            if (m_BoneWeightsValidated)
                return m_BoneWeightsValid;

            NativeSlice<BoneWeight> weights = sprite.GetVertexAttribute<BoneWeight>(VertexAttribute.BlendWeight);
            bool valid = weights.Length > 0;
            for (int i = 0; i < weights.Length; i++)
            {
                BoneWeight bw = weights[i];
                if (!IsWeightChannelValid(bw.weight0, bw.boneIndex0, boneCount) ||
                    !IsWeightChannelValid(bw.weight1, bw.boneIndex1, boneCount) ||
                    !IsWeightChannelValid(bw.weight2, bw.boneIndex2, boneCount) ||
                    !IsWeightChannelValid(bw.weight3, bw.boneIndex3, boneCount))
                {
                    valid = false;
                    break;
                }
            }

            m_BoneWeightsValidated = true;
            m_BoneWeightsValid = valid;
            return valid;
        }

        private void RefreshSpriteCache()
        {
            var sr = spriteRenderer;
            Sprite sprite = sr != null ? sr.sprite : null;
            m_CachedSprite = sprite;

            if (sprite == null)
            {
                m_VertexCount = 0;
                m_VertexStride = 0;
                m_HasNormals = false;
                m_HasTangents = false;
                m_TangentOffset = 0;
                return;
            }

            m_VertexCount = sprite.GetVertexCount();
            m_HasNormals = sprite.HasVertexAttribute(VertexAttribute.Normal);
            m_HasTangents = sprite.HasVertexAttribute(VertexAttribute.Tangent);
            m_VertexStride = 12 + (m_HasNormals ? 12 : 0) + (m_HasTangents ? 16 : 0);
            m_TangentOffset = m_HasNormals ? 24 : 12;
        }

        private void TryAutoRebind(Sprite sprite)
        {
            if (sprite == null || m_RootBone == null)
                return;

            SpriteBone[] spriteBones = sprite.GetBones();
            if (spriteBones == null || spriteBones.Length == 0)
                return;

            var matched = new Transform[spriteBones.Length];
            var candidates = m_RootBone.GetComponentsInChildren<Transform>(true);

            // Pre-cache Bone components once (O(C) instead of O(B*C)).
            var candidateBones = new Bone[candidates.Length];
            for (int c = 0; c < candidates.Length; c++)
                candidateBones[c] = candidates[c].GetComponent<Bone>();

            // Pass 1: exact Bone.guid match
            for (int i = 0; i < spriteBones.Length; i++)
            {
                string guid = spriteBones[i].guid;
                if (string.IsNullOrEmpty(guid))
                    continue;

                for (int c = 0; c < candidates.Length; c++)
                {
                    if (candidateBones[c] != null && string.Equals(candidateBones[c].guid, guid, StringComparison.Ordinal))
                    {
                        matched[i] = candidates[c];
                        break;
                    }
                }
            }

            // Pass 2: hierarchy-aware name match (handles out-of-order parentIds via iterative refinement)
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < spriteBones.Length; i++)
                {
                    if (matched[i] != null)
                        continue;

                    SpriteBone sb = spriteBones[i];
                    if (string.IsNullOrEmpty(sb.name))
                        continue;

                    Transform expectedParent = (sb.parentId >= 0 && sb.parentId < spriteBones.Length)
                        ? matched[sb.parentId]
                        : null;

                    if (expectedParent != null)
                    {
                        for (int ch = 0; ch < expectedParent.childCount; ch++)
                        {
                            Transform child = expectedParent.GetChild(ch);
                            if (string.Equals(child.name, sb.name, StringComparison.Ordinal))
                            {
                                matched[i] = child;
                                break;
                            }
                        }
                    }

                    if (matched[i] == null && (pass == 1 || sb.parentId < 0))
                    {
                        for (int c = 0; c < candidates.Length; c++)
                        {
                            if (string.Equals(candidates[c].name, sb.name, StringComparison.Ordinal))
                            {
                                matched[i] = candidates[c];
                                break;
                            }
                        }
                    }
                }
            }

            m_BoneTransforms = matched;
        }

        private void EnsureDeformedBuffer(int requiredBytes)
        {
            if (requiredBytes <= 0)
                return;

            if (m_DeformedBuffer.IsCreated && m_DeformedBuffer.Length == requiredBytes)
                return;

            if (m_DeformedBuffer.IsCreated)
                m_DeformedBuffer.Dispose();

            m_DeformedBuffer = new NativeArray<byte>(requiredBytes, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
        }

        private void ReleaseDeformedBuffer()
        {
            m_HasCurrentDeformedVertices = false;
            m_VertexDeformationHash = 0;
            if (m_DeformedBuffer.IsCreated)
                m_DeformedBuffer.Dispose();
            ReleaseOutlineBuffers();
        }

        private void ReleaseOutlineBuffers()
        {
            if (m_OutlineVertices.IsCreated)
                m_OutlineVertices.Dispose();
            if (m_OutlineIndices.IsCreated)
                m_OutlineIndices.Dispose();
            m_OutlineIndicesBuilt = false;
        }

        private void InvalidateDeformedState()
        {
            m_HasCurrentDeformedVertices = false;
            m_VertexDeformationHash = 0;
            if (m_SpriteRenderer != null)
                m_SpriteRenderer.DeactivateDeformableBuffer();
        }

        private void EnsureOutlineData()
        {
            var sr = spriteRenderer;
            Sprite sprite = sr != null ? sr.sprite : null;
            if (sprite == null)
            {
                ResizeNativeArray(ref m_OutlineVertices, 0);
                ResizeNativeArray(ref m_OutlineIndices, 0);
                m_OutlineIndicesBuilt = false;
                return;
            }

            if (!m_OutlineIndicesBuilt || !ReferenceEquals(m_CachedSprite, sprite) || !m_OutlineIndices.IsCreated)
            {
                BuildBoundaryEdgeIndices(sprite, ref m_OutlineIndices);
                m_OutlineIndicesBuilt = true;
            }

            int vCount = sprite.GetVertexCount();
            if (vCount <= 0)
            {
                ResizeNativeArray(ref m_OutlineVertices, 0);
                return;
            }

            ResizeNativeArray(ref m_OutlineVertices, vCount);
            Vector3* dstVerts = (Vector3*)NativeArrayUnsafeUtility.GetUnsafePtr(m_OutlineVertices);

            if (HasCurrentDeformedVertices() && vCount == m_VertexCount)
            {
                byte* ptr = (byte*)NativeArrayUnsafeUtility.GetUnsafeReadOnlyPtr(m_DeformedBuffer);
                int stride = m_VertexStride;
                for (int i = 0; i < vCount; i++)
                    dstVerts[i] = *(Vector3*)(ptr + i * stride);
            }
            else
            {
                NativeSlice<Vector3> srcPos = sprite.GetVertexAttribute<Vector3>(VertexAttribute.Position);
                int copyCount = Math.Min(vCount, srcPos.Length);
                for (int i = 0; i < copyCount; i++)
                    dstVerts[i] = srcPos[i];
            }
        }

        private static void ResizeNativeArray<T>(ref NativeArray<T> array, int length) where T : struct
        {
            if (array.IsCreated && array.Length == length)
                return;
            if (array.IsCreated)
                array.Dispose();
            array = new NativeArray<T>(length, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
        }

        private static void BuildBoundaryEdgeIndices(Sprite sprite, ref NativeArray<int> outIndices)
        {
            NativeArray<ushort> tris = sprite.GetIndices();
            if (!tris.IsCreated || tris.Length < 3)
            {
                ResizeNativeArray(ref outIndices, 0);
                return;
            }

            var edgeCounts = new Dictionary<ulong, int>(tris.Length);
            var directedEdges = new List<(int a, int b)>(tris.Length);

            int triCount = tris.Length / 3;
            for (int t = 0; t < triCount; t++)
            {
                int i0 = tris[t * 3];
                int i1 = tris[t * 3 + 1];
                int i2 = tris[t * 3 + 2];
                CountEdge(edgeCounts, directedEdges, i0, i1);
                CountEdge(edgeCounts, directedEdges, i1, i2);
                CountEdge(edgeCounts, directedEdges, i2, i0);
            }

            int boundaryCount = 0;
            for (int i = 0; i < directedEdges.Count; i++)
            {
                var (a, b) = directedEdges[i];
                ulong key = MakeUndirectedEdgeKey(a, b);
                if (edgeCounts[key] == 1)
                    boundaryCount++;
            }

            ResizeNativeArray(ref outIndices, boundaryCount * 2);
            int write = 0;
            for (int i = 0; i < directedEdges.Count; i++)
            {
                var (a, b) = directedEdges[i];
                ulong key = MakeUndirectedEdgeKey(a, b);
                if (edgeCounts[key] == 1)
                {
                    outIndices[write++] = a;
                    outIndices[write++] = b;
                }
            }
        }

        private static ulong MakeUndirectedEdgeKey(int a, int b)
        {
            uint lo = (uint)(a < b ? a : b);
            uint hi = (uint)(a < b ? b : a);
            return ((ulong)lo << 32) | hi;
        }

        private static void CountEdge(Dictionary<ulong, int> counts, List<(int a, int b)> edges, int a, int b)
        {
            if (a == b)
                return;
            ulong key = MakeUndirectedEdgeKey(a, b);
            if (counts.TryGetValue(key, out int c))
                counts[key] = c + 1;
            else
                counts[key] = 1;
            edges.Add((a, b));
        }

        private void RegisterWithDeformationManager()
        {
            if (m_IsRegistered)
                return;
            DeformationManager.instance.AddSpriteSkin(this);
            m_IsRegistered = true;
        }

        private void UnregisterFromDeformationManager()
        {
            if (!m_IsRegistered)
                return;
            m_IsRegistered = false;
            if (DeformationManager.hasInstance)
                DeformationManager.instance.RemoveSpriteSkin(this);
        }

        internal Bounds CalculateBounds()
        {
            var sr = spriteRenderer;
            Sprite sprite = sr != null ? sr.sprite : null;
            if (sprite == null)
            {
                m_Bounds = new Bounds();
                return m_Bounds;
            }

            SpriteSkinState state = Validate();
            m_CurrentState = state;
            if (state != SpriteSkinState.Ready)
            {
                m_Bounds = sprite.bounds;
                return m_Bounds;
            }

            if (m_VertexCount <= 0)
            {
                RefreshSpriteCache();
                if (m_VertexCount <= 0)
                {
                    m_Bounds = sprite.bounds;
                    return m_Bounds;
                }
            }

            NativeArray<Matrix4x4> bindPoses = sprite.GetBindPoses();
            int boneCount = bindPoses.Length;
            Transform[] bones = m_BoneTransforms;
            if (bones == null || bones.Length != boneCount)
            {
                m_Bounds = sprite.bounds;
                return m_Bounds;
            }

            Matrix4x4 worldToLocal = sr.transform.worldToLocalMatrix;
            Matrix4x4* bindPosePtr = (Matrix4x4*)NativeArrayUnsafeUtility.GetUnsafeReadOnlyPtr(bindPoses);

            Matrix4x4* stackMatrices = stackalloc Matrix4x4[boneCount <= 64 ? boneCount : 1];
            if (boneCount <= 64)
            {
                m_Bounds = CalculateBoundsCore(sprite, worldToLocal, bindPosePtr, bones, boneCount, stackMatrices);
            }
            else
            {
                if (m_ScratchBoneMatrices == null || m_ScratchBoneMatrices.Length < boneCount)
                    m_ScratchBoneMatrices = new Matrix4x4[boneCount];
                fixed (Matrix4x4* heapPtr = m_ScratchBoneMatrices)
                {
                    m_Bounds = CalculateBoundsCore(sprite, worldToLocal, bindPosePtr, bones, boneCount, heapPtr);
                }
            }

            if (m_HasCurrentDeformedVertices)
                SpriteRendererBridge.SetLocalAABB(sr, m_Bounds);

            return m_Bounds;
        }

        private Bounds CalculateBoundsCore(
            Sprite sprite,
            in Matrix4x4 worldToLocal,
            Matrix4x4* bindPosePtr,
            Transform[] bones,
            int boneCount,
            Matrix4x4* boneMats)
        {
            for (int b = 0; b < boneCount; b++)
            {
                Transform bt = bones[b];
                if (bt == null)
                    return sprite.bounds;
                boneMats[b] = TransformAccessJob.SkinningMatrix(worldToLocal, bt, bindPosePtr[b]);
            }

            int vertexCount = m_VertexCount;
            NativeSlice<Vector3> srcPosSlice = sprite.GetVertexAttribute<Vector3>(VertexAttribute.Position);
            NativeSlice<BoneWeight> weightSlice = sprite.GetVertexAttribute<BoneWeight>(VertexAttribute.BlendWeight);
            Vector3* srcPos = (Vector3*)NativeSliceUnsafeUtility.GetUnsafeReadOnlyPtr(srcPosSlice);
            BoneWeight* srcWeights = (BoneWeight*)NativeSliceUnsafeUtility.GetUnsafeReadOnlyPtr(weightSlice);

            var skinning = new BoneDeformBatchedJob(boneMats, boneCount);
            var bounds = new UpdateBoundJob(skinning.Position(srcPos[0], srcWeights[0]));
            for (int v = 1; v < vertexCount; v++)
                bounds.Include(skinning.Position(srcPos[v], srcWeights[v]));
            return bounds.Result;
        }

        internal void DeformCpu()
        {
            var sr = m_SpriteRenderer;
            if (sr == null)
                return;

            Sprite sprite = sr.sprite;
            if (!ReferenceEquals(sprite, m_CachedSprite))
                HandleSpriteChange(sprite);

            if (m_CurrentState != SpriteSkinState.Ready)
            {
                m_CurrentState = Validate();
                if (m_CurrentState != SpriteSkinState.Ready)
                    return;
            }

            if (m_RootBone == null)
            {
                m_CurrentState = SpriteSkinState.RootTransformNotFound;
                InvalidateDeformedState();
                return;
            }

            if (!m_AlwaysUpdate && !sr.isVisible)
                return;

            if (m_VertexCount <= 0 || m_VertexStride <= 0)
            {
                RefreshSpriteCache();
                if (m_VertexCount <= 0)
                    return;
            }

            NativeArray<Matrix4x4> bindPoses = sprite.GetBindPoses();
            int boneCount = bindPoses.Length;
            Transform[] bones = m_BoneTransforms;
            if (bones == null || bones.Length != boneCount)
            {
                m_CurrentState = Validate();
                InvalidateDeformedState();
                return;
            }

            // Compute per-bone skinning matrices in renderer local space: M_i = W_renderer^-1 * W_bone_i * B_i
            Matrix4x4 worldToLocal = sr.transform.worldToLocalMatrix;
            Matrix4x4* bindPosePtr = (Matrix4x4*)NativeArrayUnsafeUtility.GetUnsafeReadOnlyPtr(bindPoses);

            Matrix4x4* stackMatrices = stackalloc Matrix4x4[boneCount <= 64 ? boneCount : 1];
            if (boneCount <= 64)
            {
                DeformCpuCore(sr, sprite, worldToLocal, bindPosePtr, bones, boneCount, stackMatrices);
            }
            else
            {
                if (m_ScratchBoneMatrices == null || m_ScratchBoneMatrices.Length < boneCount)
                    m_ScratchBoneMatrices = new Matrix4x4[boneCount];
                fixed (Matrix4x4* heapPtr = m_ScratchBoneMatrices)
                {
                    DeformCpuCore(sr, sprite, worldToLocal, bindPosePtr, bones, boneCount, heapPtr);
                }
            }
        }

        private void DeformCpuCore(
            SpriteRenderer sr,
            Sprite sprite,
            in Matrix4x4 worldToLocal,
            Matrix4x4* bindPosePtr,
            Transform[] bones,
            int boneCount,
            Matrix4x4* boneMats)
        {
            uint poseHash = 2166136261u;
            poseHash = (poseHash ^ (uint)sprite.GetInstanceID()) * 16777619u;
            for (int b = 0; b < boneCount; b++)
            {
                Transform bt = bones[b];
                if (bt == null)
                {
                    m_CurrentState = SpriteSkinState.TransformArrayContainsNull;
                    InvalidateDeformedState();
                    return;
                }
                Matrix4x4 m = TransformAccessJob.SkinningMatrix(worldToLocal, bt, bindPosePtr[b]);
                boneMats[b] = m;

                uint* mBits = (uint*)&m;
                for (int k = 0; k < 16; k++)
                    poseHash = (poseHash ^ mBits[k]) * 16777619u;
            }
            m_VertexDeformationHash = poseHash == 0u ? 1 : (int)poseHash;

            int vertexCount = m_VertexCount;
            int stride = m_VertexStride;
            int requiredBytes = vertexCount * stride;
            EnsureDeformedBuffer(requiredBytes);

            NativeSlice<Vector3> srcPosSlice = sprite.GetVertexAttribute<Vector3>(VertexAttribute.Position);
            NativeSlice<BoneWeight> weightSlice = sprite.GetVertexAttribute<BoneWeight>(VertexAttribute.BlendWeight);
            Vector3* srcPos = (Vector3*)NativeSliceUnsafeUtility.GetUnsafeReadOnlyPtr(srcPosSlice);
            BoneWeight* srcWeights = (BoneWeight*)NativeSliceUnsafeUtility.GetUnsafeReadOnlyPtr(weightSlice);

            Vector3* srcNormals = null;
            if (m_HasNormals)
            {
                NativeSlice<Vector3> normSlice = sprite.GetVertexAttribute<Vector3>(VertexAttribute.Normal);
                srcNormals = (Vector3*)NativeSliceUnsafeUtility.GetUnsafeReadOnlyPtr(normSlice);
            }

            Vector4* srcTangents = null;
            if (m_HasTangents)
            {
                NativeSlice<Vector4> tanSlice = sprite.GetVertexAttribute<Vector4>(VertexAttribute.Tangent);
                srcTangents = (Vector4*)NativeSliceUnsafeUtility.GetUnsafeReadOnlyPtr(tanSlice);
            }

            byte* dstPtr = (byte*)NativeArrayUnsafeUtility.GetUnsafePtr(m_DeformedBuffer);
            int tangentOffset = m_TangentOffset;

            var skinning = new BoneDeformBatchedJob(boneMats, boneCount);
            UpdateBoundJob bounds = default;
            for (int v = 0; v < vertexCount; v++)
            {
                ref readonly BoneWeight weights = ref srcWeights[v];
                Vector3 position = skinning.Position(srcPos[v], weights);
                if (v == 0) bounds = new UpdateBoundJob(position);
                else bounds.Include(position);

                byte* dstVert = dstPtr + v * stride;
                *(Vector3*)dstVert = position;
                if (srcNormals != null)
                    *(Vector3*)(dstVert + 12) = skinning.Normal(srcNormals[v], weights);
                if (srcTangents != null)
                    *(Vector4*)(dstVert + tangentOffset) = skinning.Tangent(srcTangents[v], weights);
            }

            m_Bounds = bounds.Result;
            m_HasCurrentDeformedVertices = true;

            SpriteRendererBridge.SetDeformableBuffer(sr, m_DeformedBuffer);
            SpriteRendererBridge.SetLocalAABB(sr, m_Bounds);
        }
    }
}
