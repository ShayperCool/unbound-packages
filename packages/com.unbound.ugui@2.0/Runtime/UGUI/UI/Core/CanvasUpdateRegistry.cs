// Clean-room Unbound UGUI CanvasUpdateRegistry (MIT License)
using System;
using UnityEngine;
using UnityEngine.UI.Collections;

namespace UnityEngine.UI
{
    public partial class CanvasUpdateRegistry
    {
        private static CanvasUpdateRegistry s_Instance;

        private bool m_PerformingLayoutUpdate;
        private bool m_PerformingGraphicUpdate;

        private readonly IndexedSet<ICanvasElement> m_LayoutRebuildQueue = new IndexedSet<ICanvasElement>();
        private readonly IndexedSet<ICanvasElement> m_GraphicRebuildQueue = new IndexedSet<ICanvasElement>();

        private static readonly Comparison<ICanvasElement> s_SortLayoutFunction = SortLayoutList;

        protected CanvasUpdateRegistry()
        {
            Canvas.willRenderCanvases += PerformUpdate;
        }

        public static CanvasUpdateRegistry instance
        {
            get
            {
                if (s_Instance == null)
                    s_Instance = new CanvasUpdateRegistry();
                return s_Instance;
            }
        }

        private bool ObjectValidForUpdate(ICanvasElement element)
        {
            bool valid = element != null;
            if (valid && element is Object unityObj)
                valid = unityObj != null;
            return valid;
        }

        private void CleanInvalidItems()
        {
            for (int i = m_LayoutRebuildQueue.Count - 1; i >= 0; --i)
            {
                var item = m_LayoutRebuildQueue[i];
                if (item == null || item.IsDestroyed())
                {
                    m_LayoutRebuildQueue.RemoveAt(i);
                    continue;
                }
            }

            for (int i = m_GraphicRebuildQueue.Count - 1; i >= 0; --i)
            {
                var item = m_GraphicRebuildQueue[i];
                if (item == null || item.IsDestroyed())
                {
                    m_GraphicRebuildQueue.RemoveAt(i);
                    continue;
                }
            }
        }

        private void PerformUpdate()
        {
            CleanInvalidItems();

            m_PerformingLayoutUpdate = true;
            m_LayoutRebuildQueue.Sort(s_SortLayoutFunction);

            for (int i = 0; i <= (int)CanvasUpdate.PostLayout; i++)
            {
                var stage = (CanvasUpdate)i;
                for (int j = 0; j < m_LayoutRebuildQueue.Count; j++)
                {
                    var rebuild = m_LayoutRebuildQueue[j];
                    try
                    {
                        if (ObjectValidForUpdate(rebuild))
                            rebuild.Rebuild(stage);
                    }
                    catch (Exception e)
                    {
                        Debug.LogException(e, rebuild.transform);
                    }
                }
            }

            for (int i = 0; i < m_LayoutRebuildQueue.Count; ++i)
                m_LayoutRebuildQueue[i].LayoutComplete();

            m_LayoutRebuildQueue.Clear();
            m_PerformingLayoutUpdate = false;

            ClipperRegistry.instance.Cull();

            m_PerformingGraphicUpdate = true;
            for (int i = (int)CanvasUpdate.PreRender; i < (int)CanvasUpdate.MaxUpdateValue; i++)
            {
                var stage = (CanvasUpdate)i;
                for (int k = 0; k < m_GraphicRebuildQueue.Count; k++)
                {
                    var element = m_GraphicRebuildQueue[k];
                    try
                    {
                        if (ObjectValidForUpdate(element))
                            element.Rebuild(stage);
                    }
                    catch (Exception e)
                    {
                        Debug.LogException(e, element.transform);
                    }
                }
            }

            for (int i = 0; i < m_GraphicRebuildQueue.Count; ++i)
                m_GraphicRebuildQueue[i].GraphicUpdateComplete();

            m_GraphicRebuildQueue.Clear();
            m_PerformingGraphicUpdate = false;
        }

        private static int ParentCount(Transform child)
        {
            if (child == null)
                return 0;
            int parents = 0;
            Transform parent = child.parent;
            while (parent != null)
            {
                parents++;
                parent = parent.parent;
            }
            return parents;
        }

        private static int SortLayoutList(ICanvasElement x, ICanvasElement y)
        {
            return ParentCount(x.transform) - ParentCount(y.transform);
        }

        public static void RegisterCanvasElementForLayoutRebuild(ICanvasElement element)
        {
            instance.InternalRegisterCanvasElementForLayoutRebuild(element);
        }

        public static bool TryRegisterCanvasElementForLayoutRebuild(ICanvasElement element)
        {
            return instance.InternalRegisterCanvasElementForLayoutRebuild(element);
        }

        private bool InternalRegisterCanvasElementForLayoutRebuild(ICanvasElement element)
        {
            if (m_LayoutRebuildQueue.Contains(element))
                return false;
            return m_LayoutRebuildQueue.AddUnique(element);
        }

        public static void RegisterCanvasElementForGraphicRebuild(ICanvasElement element)
        {
            instance.InternalRegisterCanvasElementForGraphicRebuild(element);
        }

        public static bool TryRegisterCanvasElementForGraphicRebuild(ICanvasElement element)
        {
            return instance.InternalRegisterCanvasElementForGraphicRebuild(element);
        }

        private bool InternalRegisterCanvasElementForGraphicRebuild(ICanvasElement element)
        {
            if (m_PerformingGraphicUpdate)
                return false;
            return m_GraphicRebuildQueue.AddUnique(element);
        }

        public static void UnRegisterCanvasElementForRebuild(ICanvasElement element)
        {
            instance.InternalUnRegisterCanvasElementForLayoutRebuild(element);
            instance.InternalUnRegisterCanvasElementForGraphicRebuild(element);
        }

        public static void DisableCanvasElementForRebuild(ICanvasElement element)
        {
            UnRegisterCanvasElementForRebuild(element);
        }

        private void InternalUnRegisterCanvasElementForLayoutRebuild(ICanvasElement element)
        {
            if (m_PerformingLayoutUpdate)
                return;
            element.LayoutComplete();
            m_LayoutRebuildQueue.Remove(element);
        }

        private void InternalUnRegisterCanvasElementForGraphicRebuild(ICanvasElement element)
        {
            if (m_PerformingGraphicUpdate)
                return;
            element.GraphicUpdateComplete();
            m_GraphicRebuildQueue.Remove(element);
        }

        public static bool IsRebuildingLayout() => instance.m_PerformingLayoutUpdate;
        public static bool IsRebuildingGraphics() => instance.m_PerformingGraphicUpdate;

        internal static void ResetStaticsForDomainReload()
        {
            if (s_Instance != null)
            {
                Canvas.willRenderCanvases -= s_Instance.PerformUpdate;
                s_Instance.m_LayoutRebuildQueue.Clear();
                s_Instance.m_GraphicRebuildQueue.Clear();
                s_Instance = null;
            }
        }
    }
}
