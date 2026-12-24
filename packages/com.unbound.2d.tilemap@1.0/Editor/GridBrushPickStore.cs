#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using Object = UnityEngine.Object;

namespace UnityEditor.Tilemaps
{
    public class GridBrushPickStore : ScriptableObject
    {
        private const string k_LastIndexPref = "GridBrushPickLastIndex";
        private const string k_LastSavedCountPref = "GridBrushPickLastSavedCount";
        private const string k_LastSavedMaxCountPref = "GridBrushPickLastSavedMaxCount";
        private const int k_DefaultLastSavedMaxCount = 5;

        [HideInInspector]
        [SerializeField]
        private int m_UserSavedCount;

        [HideInInspector]
        [SerializeField]
        private string m_FilteredBrushText;

        [SerializeField]
        private List<GridBrushBase> m_UserSavedBrushes = new List<GridBrushBase>();

        [NonSerialized]
        private List<GridBrushBase> m_LastSavedBrushes = new List<GridBrushBase>();

        [NonSerialized]
        private List<GridBrushBase> m_FilteredUserSavedBrushes = new List<GridBrushBase>();

        [NonSerialized]
        private Type m_FilterType;

        public int lastIndex => EditorPrefs.GetInt(k_LastIndexPref, -1);

        public List<GridBrushBase> lastSavedBrushes
        {
            get
            {
                if (m_LastSavedBrushes == null)
                    m_LastSavedBrushes = new List<GridBrushBase>();
                return m_LastSavedBrushes;
            }
        }

        public List<GridBrushBase> userSavedBrushes
        {
            get
            {
                if (m_UserSavedBrushes == null)
                    m_UserSavedBrushes = new List<GridBrushBase>();
                return m_UserSavedBrushes;
            }
        }

        public List<GridBrushBase> filteredUserSavedBrushes
        {
            get
            {
                if (m_FilteredUserSavedBrushes == null)
                    m_FilteredUserSavedBrushes = new List<GridBrushBase>();
                return m_FilteredUserSavedBrushes;
            }
        }

        public GridBrushPickStore()
        {
        }

        private void OnEnable()
        {
            if (m_UserSavedBrushes == null)
                m_UserSavedBrushes = new List<GridBrushBase>();
            if (m_LastSavedBrushes == null)
                m_LastSavedBrushes = new List<GridBrushBase>();
            if (m_FilteredUserSavedBrushes == null)
                m_FilteredUserSavedBrushes = new List<GridBrushBase>();
            UpdateFilteredUserSavedBrushes();
        }

        private void OnDestroy()
        {
            DestroyOwnedClones(m_LastSavedBrushes);
            DestroyOwnedClones(m_UserSavedBrushes);
            m_FilteredUserSavedBrushes?.Clear();
        }

        private static void DestroyOwnedClones(List<GridBrushBase> list)
        {
            if (list == null)
                return;

            for (int i = list.Count - 1; i >= 0; i--)
            {
                GridBrushBase b = list[i];
                if (b != null && !EditorUtility.IsPersistent(b))
                    Object.DestroyImmediate(b);
            }
            list.Clear();
        }

        private static GridBrushBase CloneBrush(GridBrushBase source)
        {
            GridBrushBase clone = (GridBrushBase)ScriptableObject.CreateInstance(source.GetType());
            EditorUtility.CopySerialized(source, clone);
            clone.name = string.IsNullOrEmpty(source.name) ? source.GetType().Name : source.name;
            clone.hideFlags = HideFlags.HideAndDontSave;
            return clone;
        }

        public void AddNewLastSavedBrush(GridBrushBase brush)
        {
            if (brush == null)
                return;

            int maxCount = Math.Max(1, EditorPrefs.GetInt(k_LastSavedMaxCountPref, k_DefaultLastSavedMaxCount));
            int currentIdx = EditorPrefs.GetInt(k_LastIndexPref, -1);
            int currentCount = EditorPrefs.GetInt(k_LastSavedCountPref, 0);

            int nextIdx = (currentIdx + 1) % maxCount;
            if (nextIdx < 0)
                nextIdx = 0;

            List<GridBrushBase> lastList = lastSavedBrushes;
            while (lastList.Count <= nextIdx)
                lastList.Add(null);

            GridBrushBase existing = lastList[nextIdx];
            if (existing != null && !EditorUtility.IsPersistent(existing))
                Object.DestroyImmediate(existing);

            lastList[nextIdx] = CloneBrush(brush);

            EditorPrefs.SetInt(k_LastIndexPref, nextIdx);
            EditorPrefs.SetInt(k_LastSavedCountPref, Math.Min(maxCount, currentCount + 1));
            GridPaintingState.InvokeBrushPickStoreChanged();
        }

        public void ClearLastSavedBrush(int index)
        {
            List<GridBrushBase> lastList = lastSavedBrushes;
            if (index < 0 || index >= lastList.Count)
                return;

            GridBrushBase existing = lastList[index];
            if (existing != null && !EditorUtility.IsPersistent(existing))
                Object.DestroyImmediate(existing);

            lastList[index] = null;
            UpdateFilteredUserSavedBrushes();
            GridPaintingState.InvokeBrushPickStoreChanged();
        }

        public void AddNewUserSavedBrush(GridBrushBase brush)
        {
            if (brush == null)
                return;

            List<GridBrushBase> userList = userSavedBrushes;
            userList.Add(CloneBrush(brush));
            m_UserSavedCount = userList.Count;
            UpdateFilteredUserSavedBrushes();
            EditorUtility.SetDirty(this);
            GridPaintingState.InvokeBrushPickStoreChanged();
        }

        public void SaveUserSavedBrush(int index, GridBrushBase brush)
        {
            List<GridBrushBase> userList = userSavedBrushes;
            if (brush == null || index < 0 || index >= userList.Count)
                return;

            GridBrushBase existing = userList[index];
            if (!ReferenceEquals(existing, brush))
            {
                if (existing != null && !EditorUtility.IsPersistent(existing))
                    Object.DestroyImmediate(existing);
                userList[index] = CloneBrush(brush);
            }

            UpdateFilteredUserSavedBrushes();
            EditorUtility.SetDirty(this);
            GridPaintingState.InvokeBrushPickStoreChanged();
        }

        public bool RemoveUserSavedBrush(int index)
        {
            List<GridBrushBase> userList = userSavedBrushes;
            if (index < 0 || index >= userList.Count)
                return false;

            GridBrushBase existing = userList[index];
            if (existing != null && !EditorUtility.IsPersistent(existing))
                Object.DestroyImmediate(existing);

            userList.RemoveAt(index);
            m_UserSavedCount = userList.Count;
            UpdateFilteredUserSavedBrushes();
            EditorUtility.SetDirty(this);
            GridPaintingState.InvokeBrushPickStoreChanged();
            return true;
        }

        public void SwapUserSavedBrushes(int oldIdx, int newIdx)
        {
            List<GridBrushBase> userList = userSavedBrushes;
            if (oldIdx < 0 || oldIdx >= userList.Count || newIdx < 0 || newIdx >= userList.Count)
                return;
            if (oldIdx == newIdx)
                return;

            GridBrushBase item = userList[oldIdx];
            userList.RemoveAt(oldIdx);
            userList.Insert(newIdx, item);
            UpdateFilteredUserSavedBrushes();
            EditorUtility.SetDirty(this);
            GridPaintingState.InvokeBrushPickStoreChanged();
        }

        public void SetUserBrushFilterType(Type filterType, string filterText)
        {
            m_FilterType = filterType;
            m_FilteredBrushText = filterText;
            UpdateFilteredUserSavedBrushes();
        }

        private void UpdateFilteredUserSavedBrushes()
        {
            List<GridBrushBase> filtered = filteredUserSavedBrushes;
            filtered.Clear();

            List<GridBrushBase> userList = userSavedBrushes;
            bool hasTextFilter = !string.IsNullOrWhiteSpace(m_FilteredBrushText);
            Regex regex = null;
            if (hasTextFilter)
            {
                try
                {
                    regex = new Regex(m_FilteredBrushText, RegexOptions.IgnoreCase | RegexOptions.Singleline);
                }
                catch (ArgumentException)
                {
                    regex = new Regex(Regex.Escape(m_FilteredBrushText), RegexOptions.IgnoreCase | RegexOptions.Singleline);
                }
            }

            for (int i = 0; i < userList.Count; i++)
            {
                GridBrushBase b = userList[i];
                if (b == null)
                {
                    if (m_FilterType == null && !hasTextFilter)
                        filtered.Add(null);
                    continue;
                }

                if (m_FilterType != null && b.GetType() != m_FilterType)
                    continue;

                if (regex != null && !regex.IsMatch(b.name ?? string.Empty))
                    continue;

                filtered.Add(b);
            }
        }
    }
}
#endif
