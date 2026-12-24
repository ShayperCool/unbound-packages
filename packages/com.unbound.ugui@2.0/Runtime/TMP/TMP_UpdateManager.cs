// Clean-room Unbound TMP Managers & Registries (MIT License)
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TMPro
{
    public partial class TMP_UpdateManager
    {
        private static TMP_UpdateManager s_Instance;
        private readonly List<TMP_Text> m_LayoutRebuildQueue = new List<TMP_Text>();
        private readonly HashSet<int> m_LayoutQueueLookup = new HashSet<int>();
        private readonly List<TMP_Text> m_GraphicRebuildQueue = new List<TMP_Text>();
        private readonly HashSet<int> m_GraphicQueueLookup = new HashSet<int>();
        private readonly List<TMP_Text> m_ActiveTextElements = new List<TMP_Text>();

        private static TMP_UpdateManager instance
        {
            get
            {
                if (s_Instance == null)
                    s_Instance = new TMP_UpdateManager();
                return s_Instance;
            }
        }

        private TMP_UpdateManager()
        {
            Canvas.willRenderCanvases += DoRebuilds;
            Camera.onPreRender += OnCameraPreRender;
        }

        internal static void RegisterActiveTextElement(TMP_Text element)
        {
            if (element == null || element.m_ActiveListIndex >= 0) return;
            var inst = instance;
            element.m_ActiveListIndex = inst.m_ActiveTextElements.Count;
            inst.m_ActiveTextElements.Add(element);
        }

        internal static void UnRegisterActiveTextElement(TMP_Text element)
        {
            if (s_Instance == null || ReferenceEquals(element, null)) return;
            int idx = element.m_ActiveListIndex;
            var list = s_Instance.m_ActiveTextElements;
            if (idx < 0 || idx >= list.Count || !ReferenceEquals(list[idx], element))
            {
                element.m_ActiveListIndex = -1;
                return;
            }
            int lastIdx = list.Count - 1;
            if (idx != lastIdx)
            {
                var moved = list[lastIdx];
                list[idx] = moved;
                if (!ReferenceEquals(moved, null))
                    moved.m_ActiveListIndex = idx;
            }
            list.RemoveAt(lastIdx);
            element.m_ActiveListIndex = -1;
        }

        public static void RegisterTextElementForLayoutRebuild(TMP_Text element)
        {
            if (element == null) return;
            var inst = instance;
            int id = element.GetInstanceID();
            if (inst.m_LayoutQueueLookup.Add(id))
                inst.m_LayoutRebuildQueue.Add(element);
        }

        public static void RegisterTextElementForGraphicRebuild(TMP_Text element)
        {
            if (element == null) return;
            var inst = instance;
            int id = element.GetInstanceID();
            if (inst.m_GraphicQueueLookup.Add(id))
                inst.m_GraphicRebuildQueue.Add(element);
        }

        public static void RegisterTextElementForCullingUpdate(TMP_Text element) { }

        public static void UnRegisterTextElementForRebuild(TMP_Text element)
        {
            if (s_Instance == null || element == null) return;
            int id = element.GetInstanceID();
            if (s_Instance.m_LayoutQueueLookup.Remove(id))
                s_Instance.m_LayoutRebuildQueue.Remove(element);
            if (s_Instance.m_GraphicQueueLookup.Remove(id))
                s_Instance.m_GraphicRebuildQueue.Remove(element);
        }

        private void DoRebuilds()
        {
            for (int i = 0; i < m_LayoutRebuildQueue.Count; i++)
            {
                var el = m_LayoutRebuildQueue[i];
                if (el != null) el.Rebuild(CanvasUpdate.Prelayout);
            }
            m_LayoutRebuildQueue.Clear();
            m_LayoutQueueLookup.Clear();

            for (int i = 0; i < m_GraphicRebuildQueue.Count; i++)
            {
                var el = m_GraphicRebuildQueue[i];
                if (el != null) el.Rebuild(CanvasUpdate.PreRender);
            }
            m_GraphicRebuildQueue.Clear();
            m_GraphicQueueLookup.Clear();

            CheckActiveTextScales();
        }

        private void OnCameraPreRender(Camera cam)
        {
            CheckActiveTextScales();
        }

        private void CheckActiveTextScales()
        {
            for (int i = m_ActiveTextElements.Count - 1; i >= 0; i--)
            {
                var el = m_ActiveTextElements[i];
                if (el == null)
                {
                    int lastIdx = m_ActiveTextElements.Count - 1;
                    if (i != lastIdx)
                    {
                        var moved = m_ActiveTextElements[lastIdx];
                        m_ActiveTextElements[i] = moved;
                        if (!ReferenceEquals(moved, null))
                            moved.m_ActiveListIndex = i;
                    }
                    m_ActiveTextElements.RemoveAt(lastIdx);
                    continue;
                }
                if (!el.isActiveAndEnabled || el.havePropertiesChanged)
                    continue;
                el.CheckAndUpdateSdfLossyScale();
            }
        }

        internal static void ResetStaticsForDomainReload()
        {
            if (s_Instance != null)
            {
                Canvas.willRenderCanvases -= s_Instance.DoRebuilds;
                Camera.onPreRender -= s_Instance.OnCameraPreRender;
                s_Instance.m_LayoutRebuildQueue.Clear();
                s_Instance.m_LayoutQueueLookup.Clear();
                s_Instance.m_GraphicRebuildQueue.Clear();
                s_Instance.m_GraphicQueueLookup.Clear();
                for (int i = 0; i < s_Instance.m_ActiveTextElements.Count; i++)
                {
                    var el = s_Instance.m_ActiveTextElements[i];
                    if (!ReferenceEquals(el, null))
                        el.m_ActiveListIndex = -1;
                }
                s_Instance.m_ActiveTextElements.Clear();
                s_Instance = null;
            }
        }
    }

    public partial class TMP_UpdateRegistry
    {
        private static TMP_UpdateRegistry s_Instance;
        private readonly List<ICanvasElement> m_LayoutRebuildQueue = new List<ICanvasElement>();
        private readonly List<ICanvasElement> m_GraphicRebuildQueue = new List<ICanvasElement>();

        public static TMP_UpdateRegistry instance => s_Instance ?? (s_Instance = new TMP_UpdateRegistry());

        protected TMP_UpdateRegistry() { }

        public static void RegisterCanvasElementForLayoutRebuild(ICanvasElement element)
        {
            if (element != null && !instance.m_LayoutRebuildQueue.Contains(element))
                instance.m_LayoutRebuildQueue.Add(element);
        }

        public static void RegisterCanvasElementForGraphicRebuild(ICanvasElement element)
        {
            if (element != null && !instance.m_GraphicRebuildQueue.Contains(element))
                instance.m_GraphicRebuildQueue.Add(element);
        }

        public static void UnRegisterCanvasElementForRebuild(ICanvasElement element)
        {
            if (s_Instance == null || element == null) return;
            s_Instance.m_LayoutRebuildQueue.Remove(element);
            s_Instance.m_GraphicRebuildQueue.Remove(element);
        }

        internal static void ResetStaticsForDomainReload()
        {
            s_Instance = null;
        }
    }
}
