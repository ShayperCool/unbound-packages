// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using UnityEngine;

namespace UnityEditor.Searcher
{
    [PublicAPI]
    [Serializable]
    public class SearcherItem
    {
        [SerializeField] private int m_Id;
        [SerializeField] private List<int> m_ChildrenIds;
        [SerializeField] private string m_Name;
        [SerializeField] private string m_Help;
        [SerializeField] private string[] m_Synonyms;
        [SerializeField] private Texture2D m_Icon;
        [SerializeField] private bool m_CollapseEmptyIcon = true;

        public int Id => m_Id;
        public virtual string Name => m_Name;

        [field: NonSerialized]
        public string Path { get; private set; }

        public string Help
        {
            get => m_Help;
            set => m_Help = value;
        }

        public string[] Synonyms
        {
            get => m_Synonyms;
            set => m_Synonyms = value;
        }

        [field: NonSerialized]
        public object UserData { get; set; }

        public Texture2D Icon
        {
            get => m_Icon;
            set => m_Icon = value;
        }

        public bool CollapseEmptyIcon
        {
            get => m_CollapseEmptyIcon;
            set => m_CollapseEmptyIcon = value;
        }

        [field: NonSerialized]
        public SearcherItem Parent { get; private set; }

        [field: NonSerialized]
        public SearcherDatabaseBase Database { get; private set; }

        [field: NonSerialized]
        public List<SearcherItem> Children { get; private set; }

        public bool HasChildren => Children != null && Children.Count > 0;

        public int Depth
        {
            get
            {
                int depth = 0;
                SearcherItem current = Parent;
                while (current != null)
                {
                    depth++;
                    current = current.Parent;
                }
                return depth;
            }
        }

        public SearcherItem(
            string name,
            string help = "",
            List<SearcherItem> children = null,
            object userData = null,
            Texture2D icon = null,
            bool collapseEmptyIcon = true)
        {
            m_Id = -1;
            m_ChildrenIds = new List<int>();
            m_Name = name;
            m_Help = help;
            UserData = userData;
            m_Icon = icon;
            m_CollapseEmptyIcon = collapseEmptyIcon;

            if (children != null)
            {
                Children = children;
                for (int i = 0; i < children.Count; i++)
                {
                    if (children[i] != null)
                        children[i].Parent = this;
                }
            }
            else
            {
                Children = new List<SearcherItem>();
            }
        }

        public void AddChild(SearcherItem child)
        {
            if (child == null)
                throw new ArgumentNullException(nameof(child));

            if (Database != null)
                throw new InvalidOperationException("Cannot add more children to an item already used in a database.");

            if (Children == null)
                Children = new List<SearcherItem>();

            Children.Add(child);
            child.Parent = this;
        }

        internal void OverwriteId(int newId)
        {
            m_Id = newId;
        }

        internal void OverwriteDatabase(SearcherDatabaseBase database)
        {
            Database = database;
        }

        internal void OverwriteParent(SearcherItem parent)
        {
            Parent = parent;
        }

        internal void ClearChildrenIds()
        {
            if (m_ChildrenIds == null)
                m_ChildrenIds = new List<int>();
            else
                m_ChildrenIds.Clear();
        }

        internal void AddChildId(int childId)
        {
            if (m_ChildrenIds == null)
                m_ChildrenIds = new List<int>();
            m_ChildrenIds.Add(childId);
        }

        internal void GeneratePath()
        {
            Path = Parent != null ? Parent.Path + " " + Name : Name;
        }

        internal void ReInitAfterLoadFromFile(SearcherDatabaseBase database)
        {
            Database = database;
            if (Children == null)
                Children = new List<SearcherItem>();
            else
                Children.Clear();

            if (m_ChildrenIds != null && database != null && database.ItemList != null)
            {
                var items = database.ItemList;
                for (int i = 0; i < m_ChildrenIds.Count; i++)
                {
                    int childId = m_ChildrenIds[i];
                    if (childId >= 0 && childId < items.Count)
                    {
                        var child = items[childId];
                        child.Parent = this;
                        Children.Add(child);
                    }
                }
            }

            GeneratePath();
        }

        public override string ToString()
        {
            return $"Id: {Id}, Name: {Name}, Depth: {Depth}";
        }
    }
}
