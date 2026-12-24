using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace UnityEditor.TerrainTools
{
    [Serializable]
    public class FilterStack : ScriptableObject
    {
        [SerializeField]
        public List<Filter> filters = new List<Filter>();

        public bool hasEnabledFilters
        {
            get
            {
                if (filters == null)
                    return false;

                int count = filters.Count;
                for (int i = 0; i < count; i++)
                {
                    Filter f = filters[i];
                    if (f != null && f.enabled)
                        return true;
                }
                return false;
            }
        }

        public void Add(Filter filter)
        {
            if (filters == null)
                filters = new List<Filter>();
            if (filter != null)
                filters.Add(filter);
        }

        public void Insert(int index, Filter filter)
        {
            if (filters == null)
                filters = new List<Filter>();
            if (filter != null)
                filters.Insert(index, filter);
        }

        public bool Remove(Filter filter)
        {
            if (filters == null)
                return false;
            return filters.Remove(filter);
        }

        public void RemoveAt(int index)
        {
            if (filters != null && index >= 0 && index < filters.Count)
                filters.RemoveAt(index);
        }

        public void Clear(bool destroy = false)
        {
            if (filters == null)
                return;

            if (destroy)
            {
                for (int i = 0; i < filters.Count; i++)
                {
                    if (filters[i] != null)
                        UnityEngine.Object.DestroyImmediate(filters[i]);
                }
            }
            filters.Clear();
        }

        public void Eval(FilterContext fc, RenderTexture source, RenderTexture dest)
        {
            if (dest == null)
                throw new InvalidOperationException("FilterStack.Eval destination RenderTexture cannot be null.");

            GraphicsFormat fmt = FilterUtility.defaultFormat;
            RTHandle swap0 = null;
            RTHandle swap1 = null;

            using (new ActiveRenderTextureScope(RenderTexture.active))
            {
                try
                {
                    swap0 = RTUtils.GetTempHandle(dest.width, dest.height, 0, fmt).WithName("FilterStackSwap0");
                    swap1 = RTUtils.GetTempHandle(dest.width, dest.height, 0, fmt).WithName("FilterStackSwap1");

                    Graphics.Blit(Texture2D.whiteTexture, swap0.RT);
                    Graphics.Blit(Texture2D.blackTexture, swap1.RT);

                    RTHandle curSrc = swap0;
                    RTHandle curDst = swap1;

                    if (filters != null)
                    {
                        int count = filters.Count;
                        for (int i = 0; i < count; i++)
                        {
                            Filter f = filters[i];
                            if (f == null || !f.enabled)
                                continue;

                            f.Eval(fc, curSrc.RT, curDst.RT);
                            RTHandle tmp = curSrc;
                            curSrc = curDst;
                            curDst = tmp;
                        }
                    }

                    Graphics.Blit(curSrc.RT, dest);
                }
                finally
                {
                    if (swap0 != null) RTUtils.Release(swap0);
                    if (swap1 != null) RTUtils.Release(swap1);
                }
            }
        }
    }
}
