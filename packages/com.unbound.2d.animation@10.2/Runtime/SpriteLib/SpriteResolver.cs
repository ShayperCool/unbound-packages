using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.U2D.Common;

namespace UnityEngine.U2D.Animation
{
    [DisallowMultipleComponent]
    [ExecuteInEditMode]
    [DefaultExecutionOrder(UpdateOrder.spriteResolverUpdateOrder)]
    [AddComponentMenu("2D Animation/Sprite Resolver")]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.2d.animation@10.2/manual/SL-Resolver.html")]
    [Icon("Packages/com.unity.2d.animation/Editor/Assets/ComponentIcons/Animation.SpriteResolver.asset")]
    [MovedFrom("UnityEngine.Experimental.U2D.Animation")]
    public class SpriteResolver : MonoBehaviour, ISerializationCallbackReceiver, IPreviewable
    {
        [SerializeField]
        private float m_CategoryHash;

        [SerializeField]
        private float m_labelHash;

        [SerializeField]
        private float m_SpriteKey;

        [SerializeField]
        [DiscreteEvaluation]
        private int m_SpriteHash;

        [NonSerialized]
        private int m_PreviousSpriteHash;

        [NonSerialized]
        private float m_PreviousCategoryHash;

        [NonSerialized]
        private float m_PreviousLabelHash;

        [NonSerialized]
        private float m_PreviousSpriteKey;

        [NonSerialized]
        private SpriteRenderer m_CachedSpriteRenderer;

        [NonSerialized]
        private SpriteLibrary m_CachedSpriteLibrary;

        [NonSerialized]
        private bool m_LibraryLookupDirty = true;

        public event Action onDeserializedCallback;

        public SpriteLibrary spriteLibrary
        {
            get
            {
                if (m_LibraryLookupDirty || m_CachedSpriteLibrary == null)
                {
                    m_CachedSpriteLibrary = GetComponentInParent<SpriteLibrary>(true);
                    m_LibraryLookupDirty = false;
                }
                return m_CachedSpriteLibrary;
            }
        }

        private SpriteRenderer spriteRenderer
        {
            get
            {
                if (m_CachedSpriteRenderer == null)
                    m_CachedSpriteRenderer = GetComponent<SpriteRenderer>();
                return m_CachedSpriteRenderer;
            }
        }

        internal void InvalidateLibraryCache()
        {
            m_LibraryLookupDirty = true;
        }

        private void Awake()
        {
            m_CachedSpriteRenderer = GetComponent<SpriteRenderer>();
            m_LibraryLookupDirty = true;
        }

        private void OnEnable()
        {
            m_CachedSpriteRenderer = GetComponent<SpriteRenderer>();
            m_LibraryLookupDirty = true;
            SyncLegacyHashesIfNeeded();
            if (m_SpriteHash == 0 && (m_CategoryHash != 0f || m_labelHash != 0f))
            {
                var lib = spriteLibrary;
                if (lib != null)
                {
                    int catHash = SpriteLibraryUtility.Convert32BitTo30BitHash(SpriteLibraryUtility.FloatToIntBits(m_CategoryHash));
                    int lblHash = SpriteLibraryUtility.Convert32BitTo30BitHash(SpriteLibraryUtility.FloatToIntBits(m_labelHash));
                    if (lib.TryResolveLegacyHashes(catHash, lblHash, out int combined))
                        m_SpriteHash = combined;
                }
            }
            m_PreviousSpriteHash = m_SpriteHash;
            m_PreviousCategoryHash = m_CategoryHash;
            m_PreviousLabelHash = m_labelHash;
            m_PreviousSpriteKey = m_SpriteKey;
            if (m_SpriteHash != 0)
                ResolveSpriteToSpriteRenderer();
        }

        private void OnTransformParentChanged()
        {
            m_LibraryLookupDirty = true;
        }

        private void LateUpdate()
        {
            if (m_SpriteHash != m_PreviousSpriteHash)
            {
                m_PreviousSpriteHash = m_SpriteHash;
                ResolveSpriteToSpriteRenderer();
            }
            else if (m_SpriteKey != m_PreviousSpriteKey)
            {
                m_PreviousSpriteKey = m_SpriteKey;
                m_SpriteHash = SpriteLibraryUtility.Convert32BitTo30BitHash(SpriteLibraryUtility.FloatToIntBits(m_SpriteKey));
                m_PreviousSpriteHash = m_SpriteHash;
                ResolveSpriteToSpriteRenderer();
            }
            else if (m_CategoryHash != m_PreviousCategoryHash || m_labelHash != m_PreviousLabelHash)
            {
                m_PreviousCategoryHash = m_CategoryHash;
                m_PreviousLabelHash = m_labelHash;
                var lib = spriteLibrary;
                if (lib != null)
                {
                    int catHash = SpriteLibraryUtility.Convert32BitTo30BitHash(SpriteLibraryUtility.FloatToIntBits(m_CategoryHash));
                    int lblHash = SpriteLibraryUtility.Convert32BitTo30BitHash(SpriteLibraryUtility.FloatToIntBits(m_labelHash));
                    if (lib.TryResolveLegacyHashes(catHash, lblHash, out int combined))
                    {
                        m_SpriteHash = combined;
                        m_PreviousSpriteHash = combined;
                        ResolveSpriteToSpriteRenderer();
                    }
                }
            }
        }

        public void OnPreviewUpdate()
        {
        }

        void ISerializationCallbackReceiver.OnBeforeSerialize()
        {
        }

        void ISerializationCallbackReceiver.OnAfterDeserialize()
        {
            SyncLegacyHashesIfNeeded();
            onDeserializedCallback?.Invoke();
        }

        private void SyncLegacyHashesIfNeeded()
        {
            if (m_SpriteHash == 0 && m_SpriteKey != 0f)
            {
                m_SpriteHash = SpriteLibraryUtility.Convert32BitTo30BitHash(SpriteLibraryUtility.FloatToIntBits(m_SpriteKey));
            }
        }

        public bool SetCategoryAndLabel(string category, string label)
        {
            var lib = spriteLibrary;
            if (lib == null || string.IsNullOrEmpty(category) || string.IsNullOrEmpty(label))
                return false;

            int combined = SpriteLibraryUtility.GetCombinedHash(category, label);
            if (!lib.TryGetByCombinedHash(combined, out var entry))
                return false;

            m_SpriteHash = combined;
            m_PreviousSpriteHash = combined;
            m_SpriteKey = SpriteLibraryUtility.IntBitsToFloat(combined);
            m_PreviousSpriteKey = m_SpriteKey;

            var sr = spriteRenderer;
            if (sr != null)
            {
                if (!ReferenceEquals(sr.sprite, entry.sprite))
                    sr.sprite = entry.sprite;
                return true;
            }

            return false;
        }

        public string GetCategory()
        {
            var lib = spriteLibrary;
            if (lib != null && m_SpriteHash != 0 && lib.TryGetByCombinedHash(m_SpriteHash, out var entry))
                return entry.category ?? string.Empty;
            return string.Empty;
        }

        public string GetLabel()
        {
            var lib = spriteLibrary;
            if (lib != null && m_SpriteHash != 0 && lib.TryGetByCombinedHash(m_SpriteHash, out var entry))
                return entry.label ?? string.Empty;
            return string.Empty;
        }

        public bool ResolveSpriteToSpriteRenderer()
        {
            var lib = spriteLibrary;
            var sr = spriteRenderer;
            if (lib == null || sr == null || m_SpriteHash == 0)
                return false;

            if (!lib.TryGetByCombinedHash(m_SpriteHash, out var entry))
                return false;

            if (!ReferenceEquals(sr.sprite, entry.sprite))
                sr.sprite = entry.sprite;
            return true;
        }
    }
}
