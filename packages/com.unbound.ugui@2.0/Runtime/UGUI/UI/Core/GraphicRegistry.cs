// Clean-room Unbound UGUI GraphicRegistry (MIT License)
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI.Collections;

namespace UnityEngine.UI
{
    public partial class GraphicRegistry
    {
        private static GraphicRegistry s_Instance;
        private readonly Dictionary<Canvas, IndexedSet<Graphic>> m_Graphics = new Dictionary<Canvas, IndexedSet<Graphic>>();
        private readonly Dictionary<Canvas, IndexedSet<Graphic>> m_RaycastableGraphics = new Dictionary<Canvas, IndexedSet<Graphic>>();
        private static readonly List<Graphic> s_EmptyList = new List<Graphic>();

        protected GraphicRegistry() { }

        public static GraphicRegistry instance
        {
            get
            {
                if (s_Instance == null)
                    s_Instance = new GraphicRegistry();
                return s_Instance;
            }
        }

        public static void RegisterGraphicForCanvas(Canvas c, Graphic graphic)
        {
            if (c == null || graphic == null)
                return;

            if (!instance.m_Graphics.TryGetValue(c, out var graphics))
            {
                graphics = new IndexedSet<Graphic>();
                instance.m_Graphics.Add(c, graphics);
            }
            graphics.AddUnique(graphic);

            if (graphic.raycastTarget)
                RegisterRaycastGraphicForCanvas(c, graphic);
        }

        public static void RegisterRaycastGraphicForCanvas(Canvas c, Graphic graphic)
        {
            if (c == null || graphic == null)
                return;

            if (!instance.m_RaycastableGraphics.TryGetValue(c, out var graphics))
            {
                graphics = new IndexedSet<Graphic>();
                instance.m_RaycastableGraphics.Add(c, graphics);
            }
            graphics.AddUnique(graphic);
        }

        public static void UnregisterGraphicForCanvas(Canvas c, Graphic graphic)
        {
            if (c == null || graphic == null)
                return;

            if (instance.m_Graphics.TryGetValue(c, out var graphics))
            {
                graphics.Remove(graphic);
                if (graphics.Count == 0)
                    instance.m_Graphics.Remove(c);
            }
            UnregisterRaycastGraphicForCanvas(c, graphic);
        }

        public static void UnregisterRaycastGraphicForCanvas(Canvas c, Graphic graphic)
        {
            if (c == null || graphic == null)
                return;

            if (instance.m_RaycastableGraphics.TryGetValue(c, out var graphics))
            {
                graphics.Remove(graphic);
                if (graphics.Count == 0)
                    instance.m_RaycastableGraphics.Remove(c);
            }
        }

        public static void DisableGraphicForCanvas(Canvas c, Graphic graphic) => UnregisterGraphicForCanvas(c, graphic);
        public static void DisableRaycastGraphicForCanvas(Canvas c, Graphic graphic) => UnregisterRaycastGraphicForCanvas(c, graphic);

        public static IList<Graphic> GetGraphicsForCanvas(Canvas canvas)
        {
            if (canvas != null && instance.m_Graphics.TryGetValue(canvas, out var graphics))
                return graphics;
            return s_EmptyList;
        }

        public static IList<Graphic> GetRaycastableGraphicsForCanvas(Canvas canvas)
        {
            if (canvas != null && instance.m_RaycastableGraphics.TryGetValue(canvas, out var graphics))
                return graphics;
            return s_EmptyList;
        }

        internal static void ResetStaticsForDomainReload()
        {
            if (s_Instance != null)
            {
                s_Instance.m_Graphics.Clear();
                s_Instance.m_RaycastableGraphics.Clear();
                s_Instance = null;
            }
        }
    }
}
