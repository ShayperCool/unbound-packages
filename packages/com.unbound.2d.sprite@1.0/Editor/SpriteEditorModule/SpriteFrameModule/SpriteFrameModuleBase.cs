#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.U2D.Sprites
{
    internal class SpriteRectModel : ScriptableObject, ISerializationCallbackReceiver
    {
        [Serializable]
        internal struct StringGUID
        {
            [SerializeField]
            private string m_StringGUID;

            public StringGUID(GUID guid)
            {
                m_StringGUID = guid.ToString();
            }

            public GUID ToGUID()
            {
                return string.IsNullOrEmpty(m_StringGUID) ? default(GUID) : new GUID(m_StringGUID);
            }
        }

        [Serializable]
        internal class StringGUIDList
        {
            [SerializeField]
            private List<StringGUID> m_List = new List<StringGUID>();

            public List<StringGUID> List => m_List;
        }

        [SerializeField]
        private List<SpriteRect> m_SpriteRects = new List<SpriteRect>();

        [SerializeField]
        private List<string> m_SpriteNames = new List<string>();

        [SerializeField]
        private StringGUIDList m_SpriteFileIds = new StringGUIDList();

        [SerializeField]
        private int m_Version = 0;

        private readonly List<SpriteNameFileIdPair> m_NameFileIdPairs = new List<SpriteNameFileIdPair>();

        public List<SpriteRect> spriteRects => m_SpriteRects;
        public List<SpriteNameFileIdPair> nameFileIdPairs => m_NameFileIdPairs;
        public int version => m_Version;

        public void SetSpriteRects(List<SpriteRect> rects)
        {
            m_SpriteRects.Clear();
            if (rects != null)
                m_SpriteRects.AddRange(rects);
            SyncNameFileIdPairs();
            m_Version++;
        }

        public void SetNameFileIdPairs(IEnumerable<SpriteNameFileIdPair> pairs)
        {
            m_NameFileIdPairs.Clear();
            if (pairs != null)
            {
                foreach (SpriteNameFileIdPair pair in pairs)
                {
                    if (pair != null)
                        m_NameFileIdPairs.Add(pair.Clone());
                }
            }
            m_Version++;
        }

        public void AddSpriteRect(SpriteRect rect)
        {
            if (rect == null)
                return;
            m_SpriteRects.Add(rect);
            m_Version++;
        }

        public void RemoveSpriteRect(SpriteRect rect)
        {
            if (rect != null && m_SpriteRects.Remove(rect))
                m_Version++;
        }

        public void Clear()
        {
            m_SpriteRects.Clear();
            m_Version++;
        }

        public void SyncNameFileIdPairs()
        {
            int origCount = m_NameFileIdPairs.Count;
            var indexByGuid = new Dictionary<GUID, int>(origCount);
            for (int i = 0; i < origCount; i++)
            {
                SpriteNameFileIdPair p = m_NameFileIdPairs[i];
                if (p == null)
                    continue;
                GUID g = p.GetFileGUID();
                if (!g.Empty() && !indexByGuid.ContainsKey(g))
                    indexByGuid[g] = i;
            }

            int activeCount = m_SpriteRects.Count;
            var claimed = origCount > 0 ? new bool[origCount] : Array.Empty<bool>();
            var matchedActive = activeCount > 0 ? new bool[activeCount] : Array.Empty<bool>();
            var activeNames = new HashSet<string>(activeCount, StringComparer.Ordinal);

            // Pass 1: match active sprites strictly by GUID against unclaimed slots.
            for (int i = 0; i < activeCount; i++)
            {
                SpriteRect sr = m_SpriteRects[i];
                if (sr == null)
                {
                    matchedActive[i] = true;
                    continue;
                }

                string spriteName = sr.name ?? string.Empty;
                if (!string.IsNullOrEmpty(spriteName))
                    activeNames.Add(spriteName);

                GUID id = sr.spriteID;
                if (indexByGuid.TryGetValue(id, out int gIdx) && !claimed[gIdx])
                {
                    claimed[gIdx] = true;
                    matchedActive[i] = true;
                    m_NameFileIdPairs[gIdx].name = spriteName;
                }
            }

            // Pass 2: match remaining active sprites by name only against unclaimed historical entries, else append.
            Dictionary<string, int> unclaimedByName = null;
            for (int i = 0; i < activeCount; i++)
            {
                if (matchedActive[i])
                    continue;

                if (unclaimedByName == null)
                {
                    unclaimedByName = new Dictionary<string, int>(origCount, StringComparer.Ordinal);
                    for (int k = 0; k < origCount; k++)
                    {
                        if (claimed[k])
                            continue;
                        SpriteNameFileIdPair hist = m_NameFileIdPairs[k];
                        if (hist != null && !string.IsNullOrEmpty(hist.name) && !unclaimedByName.ContainsKey(hist.name))
                            unclaimedByName[hist.name] = k;
                    }
                }

                SpriteRect sr = m_SpriteRects[i];
                string spriteName = sr.name ?? string.Empty;
                GUID id = sr.spriteID;
                if (!string.IsNullOrEmpty(spriteName)
                    && unclaimedByName.TryGetValue(spriteName, out int histIdx)
                    && !claimed[histIdx])
                {
                    claimed[histIdx] = true;
                    m_NameFileIdPairs[histIdx].name = spriteName;
                    m_NameFileIdPairs[histIdx].SetFileGUID(id);
                }
                else
                {
                    m_NameFileIdPairs.Add(new SpriteNameFileIdPair(spriteName, id));
                }
            }

            // Pass 3: drop only unclaimed historical entries whose name collides with an active sprite's name.
            for (int k = origCount - 1; k >= 0; k--)
            {
                if (claimed[k])
                    continue;
                SpriteNameFileIdPair hist = m_NameFileIdPairs[k];
                if (hist == null || (!string.IsNullOrEmpty(hist.name) && activeNames.Contains(hist.name)))
                    m_NameFileIdPairs.RemoveAt(k);
            }
        }

        public void OnBeforeSerialize()
        {
            SyncNameFileIdPairs();
            m_SpriteNames.Clear();
            if (m_SpriteFileIds == null)
                m_SpriteFileIds = new StringGUIDList();
            m_SpriteFileIds.List.Clear();

            for (int i = 0; i < m_NameFileIdPairs.Count; i++)
            {
                SpriteNameFileIdPair pair = m_NameFileIdPairs[i];
                if (pair == null)
                    continue;
                m_SpriteNames.Add(pair.name ?? string.Empty);
                m_SpriteFileIds.List.Add(new StringGUID(pair.GetFileGUID()));
            }
        }

        public void OnAfterDeserialize()
        {
            m_NameFileIdPairs.Clear();
            int count = m_SpriteFileIds != null ? Math.Min(m_SpriteNames.Count, m_SpriteFileIds.List.Count) : 0;
            for (int i = 0; i < count; i++)
                m_NameFileIdPairs.Add(new SpriteNameFileIdPair(m_SpriteNames[i], m_SpriteFileIds.List[i].ToGUID()));
        }
    }

    internal abstract partial class SpriteFrameModuleBase : SpriteEditorModuleModeSupportBase
    {
        public enum PivotUnitMode
        {
            Normalized = 0,
            Pixels = 1
        }

        internal class SpriteFrameModulePersistentState : ScriptableSingleton<SpriteFrameModulePersistentState>
        {
            public PivotUnitMode pivotUnitMode = PivotUnitMode.Normalized;
        }

        protected readonly IEventSystem m_EventSystem;
        protected readonly IUndoSystem m_UndoSystem;
        protected readonly IAssetDatabase m_AssetDatabase;
        protected readonly string m_ModuleName;

        protected SpriteRectModel m_RectsCache;
        protected List<Rect> m_PotentialRects;

        protected SpriteFrameModuleBase(string name, ISpriteEditor sw, IEventSystem es, IUndoSystem us, IAssetDatabase ad)
        {
            m_ModuleName = name;
            spriteEditor = sw;
            m_EventSystem = es ?? new EventSystem();
            m_UndoSystem = us ?? new UndoSystem();
            m_AssetDatabase = ad ?? new AssetDatabaseSystem();
        }

        public override string moduleName => m_ModuleName;

        public virtual T GetDataProvider<T>() where T : class
        {
            return spriteEditor?.GetDataProvider<T>();
        }

        protected virtual void NotifyOnSpriteRectChanged()
        {
            if (spriteEditor != null && m_RectsCache != null)
                spriteEditor.spriteRects = m_RectsCache.spriteRects;
        }

        public virtual void SetPreviewTexture(Texture2D texture, int width, int height)
        {
            spriteEditor?.SetPreviewTexture(texture, width, height);
        }

        protected void PopulateSpriteRectsCache()
        {
            if (m_RectsCache == null)
            {
                m_RectsCache = ScriptableObject.CreateInstance<SpriteRectModel>();
                m_RectsCache.hideFlags = HideFlags.HideAndDontSave;
            }

            var dp = spriteEditor?.GetDataProvider<ISpriteEditorDataProvider>();
            if (dp != null)
            {
                var nameIdDp = dp.GetDataProvider<ISpriteNameFileIdDataProvider>();
                if (nameIdDp != null)
                    m_RectsCache.SetNameFileIdPairs(nameIdDp.GetNameFileIdPairs());

                SpriteRect[] rects = dp.GetSpriteRects();
                m_RectsCache.SetSpriteRects(rects != null ? new List<SpriteRect>(rects) : new List<SpriteRect>());
            }

            NotifyOnSpriteRectChanged();
        }

        protected void DestroySpriteRectsCache()
        {
            if (m_RectsCache != null)
            {
                UnityEngine.Object.DestroyImmediate(m_RectsCache);
                m_RectsCache = null;
            }
        }
    }
}
#endif
