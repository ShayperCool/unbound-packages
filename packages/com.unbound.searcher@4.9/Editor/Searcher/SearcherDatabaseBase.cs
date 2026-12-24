// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.IO;
using JetBrains.Annotations;
using UnityEngine;

namespace UnityEditor.Searcher
{
    [PublicAPI]
    public abstract class SearcherDatabaseBase
    {
        protected const string k_SerializedJsonFile = "/SerializedDatabase.json";

        [SerializeField]
        protected List<SearcherItem> m_ItemList;

        public string DatabaseDirectory { get; set; }
        public IList<SearcherItem> ItemList => m_ItemList;

        internal int Id { get; private set; }

        protected SearcherDatabaseBase(string databaseDirectory)
        {
            DatabaseDirectory = databaseDirectory;
        }

        internal void OverwriteId(int id)
        {
            Id = id;
        }

        protected void AddItemToIndex(SearcherItem item, ref int lastId, Action<SearcherItem> action)
        {
            if (item == null)
                return;

            if (m_ItemList == null)
                m_ItemList = new List<SearcherItem>();

            m_ItemList.Insert(lastId, item);
            item.OverwriteId(lastId);
            item.GeneratePath();
            action?.Invoke(item);
            lastId++;
            item.OverwriteDatabase(this);
            item.ClearChildrenIds();

            if (item.HasChildren)
            {
                var children = item.Children;
                for (int i = 0; i < children.Count; i++)
                {
                    var child = children[i];
                    if (child == null)
                        continue;

                    child.OverwriteParent(item);
                    AddItemToIndex(child, ref lastId, action);
                    item.AddChildId(child.Id);
                }
            }
        }

        protected void SerializeToFile()
        {
            if (DatabaseDirectory == null)
                return;

            string filePath = DatabaseDirectory + k_SerializedJsonFile;
            string serializedData = EditorJsonUtility.ToJson(this, true);
            File.WriteAllText(filePath, serializedData);
        }

        protected void LoadFromFile()
        {
            string filePath = DatabaseDirectory + k_SerializedJsonFile;
            string serializedData = File.ReadAllText(filePath);
            EditorJsonUtility.FromJsonOverwrite(serializedData, this);

            if (m_ItemList == null)
                return;

            for (int i = 0; i < m_ItemList.Count; i++)
            {
                m_ItemList[i].ReInitAfterLoadFromFile(this);
            }
        }

        public virtual void BuildIndex()
        {
        }

        public abstract List<SearcherItem> Search(string query, out float localMaxScore);
    }
}
