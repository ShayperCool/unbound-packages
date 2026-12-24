#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.U2D.Sprites
{
    [Serializable]
    internal class SpriteOutline
    {
        [SerializeField]
        public List<Vector2> m_Path = new List<Vector2>();

        public Vector2 this[int index]
        {
            get => m_Path[index];
            set => m_Path[index] = value;
        }

        public int Count => m_Path != null ? m_Path.Count : 0;

        public void Add(Vector2 point)
        {
            if (m_Path == null)
                m_Path = new List<Vector2>();
            m_Path.Add(point);
        }

        public void Insert(int index, Vector2 point)
        {
            if (m_Path == null)
                m_Path = new List<Vector2>();
            m_Path.Insert(index, point);
        }

        public void RemoveAt(int index)
        {
            m_Path?.RemoveAt(index);
        }
    }

    [Serializable]
    internal class SpriteOutlineList
    {
        [SerializeField]
        private List<SpriteOutline> m_SpriteOutlines = new List<SpriteOutline>();

        [SerializeField]
        private float m_TessellationDetail = 0f;

        public List<SpriteOutline> spriteOutlines
        {
            get => m_SpriteOutlines;
            set => m_SpriteOutlines = value ?? new List<SpriteOutline>();
        }

        public float tessellationDetail
        {
            get => m_TessellationDetail;
            set => m_TessellationDetail = Mathf.Clamp01(value);
        }

        public int Count => m_SpriteOutlines != null ? m_SpriteOutlines.Count : 0;

        public List<Vector2[]> ToListVector()
        {
            var result = new List<Vector2[]>(Count);
            if (m_SpriteOutlines != null)
            {
                for (int i = 0; i < m_SpriteOutlines.Count; i++)
                {
                    SpriteOutline outline = m_SpriteOutlines[i];
                    result.Add(outline != null && outline.m_Path != null ? outline.m_Path.ToArray() : Array.Empty<Vector2>());
                }
            }
            return result;
        }

        public void FromListVector(List<Vector2[]> paths)
        {
            if (m_SpriteOutlines == null)
                m_SpriteOutlines = new List<SpriteOutline>();
            m_SpriteOutlines.Clear();
            if (paths == null)
                return;
            for (int i = 0; i < paths.Count; i++)
            {
                var outline = new SpriteOutline();
                if (paths[i] != null)
                    outline.m_Path.AddRange(paths[i]);
                m_SpriteOutlines.Add(outline);
            }
        }
    }

    internal class SpriteOutlineModel : ScriptableObject
    {
        [SerializeField]
        private List<SpriteOutlineList> m_SpriteOutlineList = new List<SpriteOutlineList>();

        public int Count => m_SpriteOutlineList != null ? m_SpriteOutlineList.Count : 0;

        public SpriteOutlineList this[int index]
        {
            get => m_SpriteOutlineList[index];
            set => m_SpriteOutlineList[index] = value;
        }

        public void AddListVector2(List<Vector2[]> paths, float tessellationDetail)
        {
            if (m_SpriteOutlineList == null)
                m_SpriteOutlineList = new List<SpriteOutlineList>();
            var list = new SpriteOutlineList { tessellationDetail = tessellationDetail };
            list.FromListVector(paths);
            m_SpriteOutlineList.Add(list);
        }

        public void Clear()
        {
            m_SpriteOutlineList?.Clear();
        }
    }

    [RequireSpriteDataProvider(typeof(ISpriteOutlineDataProvider), typeof(ITextureDataProvider))]
    internal class SpriteOutlineModule : SpriteEditorModuleBase
    {
        protected readonly IEventSystem m_EventSystem;
        protected readonly IUndoSystem m_UndoSystem;
        protected readonly IAssetDatabase m_AssetDatabase;

        protected SpriteOutlineModel m_Outline;
        protected SpriteRect[] m_SpriteRects = Array.Empty<SpriteRect>();

        public SpriteOutlineModule(ISpriteEditor sw, IEventSystem es, IUndoSystem us, IAssetDatabase ad)
        {
            spriteEditor = sw;
            m_EventSystem = es ?? new EventSystem();
            m_UndoSystem = us ?? new UndoSystem();
            m_AssetDatabase = ad ?? new AssetDatabaseSystem();
        }

        public override string moduleName => "Custom Outline";

        public override bool CanBeActivated()
        {
            var dp = spriteEditor?.GetDataProvider<ISpriteEditorDataProvider>();
            return dp != null && dp.spriteImportMode != SpriteImportMode.None;
        }

        protected virtual List<Vector2[]> LoadOutlines(GUID guid)
        {
            var dp = spriteEditor?.GetDataProvider<ISpriteOutlineDataProvider>();
            return dp != null ? dp.GetOutlines(guid) : new List<Vector2[]>();
        }

        protected virtual float LoadTessellationDetail(GUID guid)
        {
            var dp = spriteEditor?.GetDataProvider<ISpriteOutlineDataProvider>();
            return dp != null ? dp.GetTessellationDetail(guid) : 0f;
        }

        protected virtual void SaveOutlines(GUID guid, List<Vector2[]> paths, float tessellationDetail)
        {
            var dp = spriteEditor?.GetDataProvider<ISpriteOutlineDataProvider>();
            if (dp != null)
            {
                dp.SetOutlines(guid, paths);
                dp.SetTessellationDetail(guid, tessellationDetail);
            }
        }

        public override void OnModuleActivate()
        {
            var dp = spriteEditor?.GetDataProvider<ISpriteEditorDataProvider>();
            m_SpriteRects = dp != null ? dp.GetSpriteRects() : Array.Empty<SpriteRect>();

            if (m_Outline == null)
            {
                m_Outline = ScriptableObject.CreateInstance<SpriteOutlineModel>();
                m_Outline.hideFlags = HideFlags.HideAndDontSave;
            }
            m_Outline.Clear();

            for (int i = 0; i < m_SpriteRects.Length; i++)
            {
                GUID id = m_SpriteRects[i].spriteID;
                m_Outline.AddListVector2(LoadOutlines(id), LoadTessellationDetail(id));
            }
        }

        public override void OnModuleDeactivate()
        {
            if (m_Outline != null)
            {
                UnityEngine.Object.DestroyImmediate(m_Outline);
                m_Outline = null;
            }
        }

        public override void DoMainGUI()
        {
        }

        public override void DoToolbarGUI(Rect drawArea)
        {
        }

        public override void DoPostGUI()
        {
        }

        public override bool ApplyRevert(bool apply)
        {
            if (apply && m_Outline != null)
            {
                int count = Math.Min(m_SpriteRects.Length, m_Outline.Count);
                for (int i = 0; i < count; i++)
                {
                    SpriteOutlineList list = m_Outline[i];
                    SaveOutlines(m_SpriteRects[i].spriteID, list.ToListVector(), list.tessellationDetail);
                }
            }
            else if (!apply)
            {
                OnModuleActivate();
            }
            return true;
        }
    }
}
#endif
