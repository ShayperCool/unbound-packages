#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.U2D.Sprites
{
    [RequireSpriteDataProvider(typeof(ITextureDataProvider))]
    internal partial class SpriteFrameModule : SpriteFrameModuleBase, ISpriteEditorDataProvider, ITextureDataProvider
    {
        public enum AutoSlicingMethod
        {
            DeleteAll = 0,
            Smart = 1,
            Safe = 2
        }

        public event Action onModuleDeactivated;

        private Action<ISpriteEditorDataProvider> m_SpriteDataChanged;
        private Action<ITextureDataProvider> m_TextureDataChanged;
        private Action<string> m_SourceTextureOverride;

        private Texture2D m_OverrideMainTexture;
        private Texture2D m_OverridePreviewTexture;
        private int m_OverrideWidth;
        private int m_OverrideHeight;
        private bool m_HasTextureOverride;

        public SpriteFrameModule(ISpriteEditor sw, IEventSystem es, IUndoSystem us, IAssetDatabase ad)
            : base("Sprite Editor", sw, es, us, ad)
        {
        }

        public List<Rect> potentialRects
        {
            set => m_PotentialRects = value;
        }

        public static SpriteImportMode GetSpriteImportMode(ISpriteEditorDataProvider dataProvider)
        {
            return dataProvider != null ? dataProvider.spriteImportMode : SpriteImportMode.None;
        }

        public override bool CanBeActivated()
        {
            return GetSpriteImportMode(spriteEditor?.GetDataProvider<ISpriteEditorDataProvider>()) != SpriteImportMode.Polygon;
        }

        public override void OnModuleActivate()
        {
            PopulateSpriteRectsCache();
            SignalModuleActivate();
        }

        public override void OnModuleDeactivate()
        {
            onModuleDeactivated?.Invoke();
            DestroySpriteRectsCache();
        }

        public override bool ApplyRevert(bool apply)
        {
            if (apply && m_RectsCache != null)
            {
                var dp = spriteEditor?.GetDataProvider<ISpriteEditorDataProvider>();
                if (dp != null)
                {
                    m_RectsCache.SyncNameFileIdPairs();
                    dp.SetSpriteRects(m_RectsCache.spriteRects.ToArray());
                    var nameIdDp = dp.GetDataProvider<ISpriteNameFileIdDataProvider>();
                    nameIdDp?.SetNameFileIdPairs(m_RectsCache.nameFileIdPairs);
                }
            }
            else if (!apply)
            {
                PopulateSpriteRectsCache();
            }
            return true;
        }

        public override void SetModuleModes(IEnumerable<Type> modes)
        {
            base.SetModuleModes(modes);
        }

        public override void SetPreviewTexture(Texture2D texture, int width, int height)
        {
            base.SetPreviewTexture(texture, width, height);
        }

        protected override void NotifyOnSpriteRectChanged()
        {
            base.NotifyOnSpriteRectChanged();
            m_SpriteDataChanged?.Invoke(this);
        }

        public void CreateSprite(Rect rect)
        {
            if (m_RectsCache == null)
                PopulateSpriteRectsCache();
            if (m_RectsCache == null)
                return;

            m_UndoSystem?.RegisterCompleteObjectUndo(m_RectsCache, "Create Sprite");
            var sr = new SpriteRect
            {
                rect = ClampRectToTexture(rect),
                alignment = SpriteAlignment.Center,
                pivot = new Vector2(0.5f, 0.5f),
                name = GetUniqueName("Sprite"),
                spriteID = GUID.Generate()
            };
            m_RectsCache.AddSpriteRect(sr);
            m_RectsCache.SyncNameFileIdPairs();
            if (spriteEditor != null)
            {
                spriteEditor.selectedSpriteRect = sr;
                spriteEditor.SetDataModified();
            }
            NotifyOnSpriteRectChanged();
        }

        public void DeleteSprite()
        {
            if (m_RectsCache == null || spriteEditor == null || spriteEditor.selectedSpriteRect == null)
                return;

            m_UndoSystem?.RegisterCompleteObjectUndo(m_RectsCache, "Delete Sprite");
            m_RectsCache.RemoveSpriteRect(spriteEditor.selectedSpriteRect);
            spriteEditor.selectedSpriteRect = null;
            spriteEditor.SetDataModified();
            NotifyOnSpriteRectChanged();
        }

        public void DuplicateSprite()
        {
            if (m_RectsCache == null || spriteEditor == null || spriteEditor.selectedSpriteRect == null)
                return;

            SpriteRect src = spriteEditor.selectedSpriteRect;
            m_UndoSystem?.RegisterCompleteObjectUndo(m_RectsCache, "Duplicate Sprite");
            var dup = new SpriteRect
            {
                name = GetUniqueName(src.name),
                rect = src.rect,
                alignment = src.alignment,
                pivot = src.pivot,
                border = src.border,
                customData = src.customData,
                spriteID = GUID.Generate()
            };
            m_RectsCache.AddSpriteRect(dup);
            m_RectsCache.SyncNameFileIdPairs();
            spriteEditor.selectedSpriteRect = dup;
            spriteEditor.SetDataModified();
            NotifyOnSpriteRectChanged();
        }

        public void ScaleSpriteRect(Rect r)
        {
            if (spriteEditor == null || spriteEditor.selectedSpriteRect == null)
                return;

            if (m_RectsCache != null)
                m_UndoSystem?.RegisterCompleteObjectUndo(m_RectsCache, "Scale Sprite");

            spriteEditor.selectedSpriteRect.rect = ClampRectToTexture(r);
            spriteEditor.SetDataModified();
            NotifyOnSpriteRectChanged();
        }

        public void TrimAlpha()
        {
            if (spriteEditor == null || spriteEditor.selectedSpriteRect == null)
                return;

            Texture2D readable = GetReadableTexture2D();
            if (readable == null)
                return;

            Rect r = spriteEditor.selectedSpriteRect.rect;
            int minX = Mathf.Clamp(Mathf.FloorToInt(r.xMin), 0, readable.width);
            int maxX = Mathf.Clamp(Mathf.CeilToInt(r.xMax), 0, readable.width);
            int minY = Mathf.Clamp(Mathf.FloorToInt(r.yMin), 0, readable.height);
            int maxY = Mathf.Clamp(Mathf.CeilToInt(r.yMax), 0, readable.height);
            if (maxX <= minX || maxY <= minY)
                return;

            Color32[] pixels = readable.GetPixels32();
            int w = readable.width;
            int tMinX = maxX, tMaxX = minX, tMinY = maxY, tMaxY = minY;
            for (int y = minY; y < maxY; y++)
            {
                int row = y * w;
                for (int x = minX; x < maxX; x++)
                {
                    if (pixels[row + x].a > 0)
                    {
                        if (x < tMinX) tMinX = x;
                        if (x + 1 > tMaxX) tMaxX = x + 1;
                        if (y < tMinY) tMinY = y;
                        if (y + 1 > tMaxY) tMaxY = y + 1;
                    }
                }
            }

            if (tMaxX > tMinX && tMaxY > tMinY)
                ScaleSpriteRect(new Rect(tMinX, tMinY, tMaxX - tMinX, tMaxY - tMinY));
        }

        public IEnumerable<Rect> GetGridRects(Vector2 size, Vector2 offset, Vector2 padding, bool keepEmptyRects)
        {
            var rects = new List<Rect>();
            GetTextureActualWidthAndHeight(out int texW, out int texH);
            if (size.x < 1f || size.y < 1f || texW <= 0 || texH <= 0)
                return rects;

            Texture2D readable = keepEmptyRects ? null : GetReadableTexture2D();
            Color32[] pixels = readable != null ? readable.GetPixels32() : null;
            int rW = readable != null ? readable.width : 0;
            int rH = readable != null ? readable.height : 0;

            float stepX = size.x + padding.x;
            float stepY = size.y + padding.y;
            if (stepX <= 0f || stepY <= 0f)
                return rects;

            for (float y = texH - offset.y - size.y; y >= 0f; y -= stepY)
            {
                for (float x = offset.x; x + size.x <= texW; x += stepX)
                {
                    var cell = new Rect(x, y, size.x, size.y);
                    if (keepEmptyRects || pixels == null || RectHasOpaquePixel(pixels, rW, rH, cell))
                        rects.Add(cell);
                }
            }

            return rects;
        }

        public IEnumerable<Rect> GetIsometricRects(Vector2 size, Vector2 offset, bool isAlternate, bool keepEmptyRects)
        {
            var rects = new List<Rect>();
            GetTextureActualWidthAndHeight(out int texW, out int texH);
            if (size.x < 2f || size.y < 2f || texW <= 0 || texH <= 0)
                return rects;

            Texture2D readable = keepEmptyRects ? null : GetReadableTexture2D();
            Color32[] pixels = readable != null ? readable.GetPixels32() : null;
            int rW = readable != null ? readable.width : 0;
            int rH = readable != null ? readable.height : 0;

            float halfX = size.x * 0.5f;
            float halfY = size.y * 0.5f;
            int row = 0;
            for (float y = texH - offset.y - size.y; y >= 0f; y -= halfY, row++)
            {
                bool shiftRow = ((row & 1) == 1) ^ isAlternate;
                float startX = offset.x + (shiftRow ? halfX : 0f);
                for (float x = startX; x + size.x <= texW; x += size.x)
                {
                    var cell = new Rect(x, y, size.x, size.y);
                    if (keepEmptyRects || pixels == null || RectHasOpaquePixel(pixels, rW, rH, cell))
                        rects.Add(cell);
                }
            }

            return rects;
        }

        public void DoAutomaticSlicing(int minimumSpriteSize, int alignment, Vector2 pivot, AutoSlicingMethod slicingMethod)
        {
            Texture2D readable = GetReadableTexture2D();
            if (readable == null)
                return;

            int w = readable.width;
            int h = readable.height;
            Color32[] pixels = readable.GetPixels32();
            var visited = new bool[w * h];
            var found = new List<Rect>();
            var stack = new Stack<int>();

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int idx = y * w + x;
                    if (visited[idx] || pixels[idx].a == 0)
                        continue;

                    int minX = x, maxX = x, minY = y, maxY = y;
                    visited[idx] = true;
                    stack.Push(idx);
                    while (stack.Count > 0)
                    {
                        int cur = stack.Pop();
                        int cx = cur % w;
                        int cy = cur / w;
                        if (cx < minX) minX = cx;
                        if (cx > maxX) maxX = cx;
                        if (cy < minY) minY = cy;
                        if (cy > maxY) maxY = cy;

                        if (cx > 0 && !visited[cur - 1] && pixels[cur - 1].a > 0) { visited[cur - 1] = true; stack.Push(cur - 1); }
                        if (cx + 1 < w && !visited[cur + 1] && pixels[cur + 1].a > 0) { visited[cur + 1] = true; stack.Push(cur + 1); }
                        if (cy > 0 && !visited[cur - w] && pixels[cur - w].a > 0) { visited[cur - w] = true; stack.Push(cur - w); }
                        if (cy + 1 < h && !visited[cur + w] && pixels[cur + w].a > 0) { visited[cur + w] = true; stack.Push(cur + w); }
                    }

                    int rw = maxX - minX + 1;
                    int rh = maxY - minY + 1;
                    if (rw >= minimumSpriteSize && rh >= minimumSpriteSize)
                        found.Add(new Rect(minX, minY, rw, rh));
                }
            }

            ApplySlicedRects(found, (SpriteAlignment)alignment, pivot, slicingMethod);
        }

        public void DoGridSlicing(Vector2 size, Vector2 offset, Vector2 padding, int alignment, Vector2 pivot, AutoSlicingMethod slicingMethod, bool keepEmptyRects = false)
        {
            var rects = new List<Rect>(GetGridRects(size, offset, padding, keepEmptyRects));
            ApplySlicedRects(rects, (SpriteAlignment)alignment, pivot, slicingMethod);
        }

        public void DoIsometricGridSlicing(Vector2 size, Vector2 offset, int alignment, Vector2 pivot, AutoSlicingMethod slicingMethod, bool keepEmptyRects = false, bool isAlternate = false)
        {
            var rects = new List<Rect>(GetIsometricRects(size, offset, isAlternate, keepEmptyRects));
            ApplySlicedRects(rects, (SpriteAlignment)alignment, pivot, slicingMethod);
        }

        public bool IsOnlyUsingDefaultNamedSpriteRects()
        {
            if (m_RectsCache == null)
                return true;

            string baseName = texture != null ? texture.name : "Sprite";
            var rects = m_RectsCache.spriteRects;
            for (int i = 0; i < rects.Count; i++)
            {
                string n = rects[i]?.name;
                if (string.IsNullOrEmpty(n) || !n.StartsWith(baseName + "_", StringComparison.Ordinal))
                    return false;
            }
            return true;
        }

        private void ApplySlicedRects(List<Rect> rects, SpriteAlignment alignment, Vector2 pivot, AutoSlicingMethod method)
        {
            if (m_RectsCache == null)
                PopulateSpriteRectsCache();
            if (m_RectsCache == null)
                return;

            m_UndoSystem?.RegisterCompleteObjectUndo(m_RectsCache, "Slice Sprites");
            if (method == AutoSlicingMethod.DeleteAll)
                m_RectsCache.Clear();

            Vector2 resolvedPivot = SpriteDataExt.GetPivotValue(alignment, pivot);
            string baseName = texture != null && !string.IsNullOrEmpty(texture.name) ? texture.name : "Sprite";
            var existing = m_RectsCache.spriteRects;
            var usedNames = BuildUsedNamesSet(existing);
            int nextNameIndex = 0;

            for (int i = 0; i < rects.Count; i++)
            {
                Rect r = rects[i];
                if (method == AutoSlicingMethod.Safe && OverlapsAny(existing, r))
                    continue;

                if (method == AutoSlicingMethod.Smart)
                {
                    int overlapIdx = FindOverlapIndex(existing, r);
                    if (overlapIdx >= 0)
                    {
                        existing[overlapIdx].rect = r;
                        existing[overlapIdx].alignment = alignment;
                        existing[overlapIdx].pivot = resolvedPivot;
                        continue;
                    }
                }

                string uniqueName = NextUniqueName(baseName, usedNames, ref nextNameIndex);
                var sr = new SpriteRect
                {
                    name = uniqueName,
                    rect = r,
                    alignment = alignment,
                    pivot = resolvedPivot,
                    spriteID = GUID.Generate()
                };
                m_RectsCache.AddSpriteRect(sr);
            }

            m_RectsCache.SyncNameFileIdPairs();
            spriteEditor?.SetDataModified();
            NotifyOnSpriteRectChanged();
        }

        private static bool OverlapsAny(List<SpriteRect> list, Rect rect)
        {
            return FindOverlapIndex(list, rect) >= 0;
        }

        private static int FindOverlapIndex(List<SpriteRect> list, Rect rect)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null && list[i].rect.Overlaps(rect))
                    return i;
            }
            return -1;
        }

        private static bool RectHasOpaquePixel(Color32[] pixels, int w, int h, Rect rect)
        {
            int x0 = Mathf.Clamp(Mathf.FloorToInt(rect.xMin), 0, w);
            int x1 = Mathf.Clamp(Mathf.CeilToInt(rect.xMax), 0, w);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(rect.yMin), 0, h);
            int y1 = Mathf.Clamp(Mathf.CeilToInt(rect.yMax), 0, h);
            for (int y = y0; y < y1; y++)
            {
                int row = y * w;
                for (int x = x0; x < x1; x++)
                {
                    if (pixels[row + x].a > 0)
                        return true;
                }
            }
            return false;
        }

        private Rect ClampRectToTexture(Rect r)
        {
            GetTextureActualWidthAndHeight(out int w, out int h);
            if (w <= 0 || h <= 0)
                return r;
            float xMin = Mathf.Clamp(r.xMin, 0f, w);
            float yMin = Mathf.Clamp(r.yMin, 0f, h);
            float xMax = Mathf.Clamp(r.xMax, xMin, w);
            float yMax = Mathf.Clamp(r.yMax, yMin, h);
            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }

        private static HashSet<string> BuildUsedNamesSet(List<SpriteRect> rects)
        {
            var used = new HashSet<string>(rects != null ? rects.Count : 0, StringComparer.Ordinal);
            if (rects != null)
            {
                for (int i = 0; i < rects.Count; i++)
                {
                    if (rects[i] != null && !string.IsNullOrEmpty(rects[i].name))
                        used.Add(rects[i].name);
                }
            }
            return used;
        }

        private static string NextUniqueName(string prefix, HashSet<string> used, ref int index)
        {
            string baseName = string.IsNullOrEmpty(prefix) ? "Sprite" : prefix;
            string candidate;
            do
            {
                candidate = baseName + "_" + index;
                index++;
            } while (!used.Add(candidate));
            return candidate;
        }

        private string GetUniqueName(string prefix)
        {
            var used = BuildUsedNamesSet(m_RectsCache?.spriteRects);
            int index = 0;
            return NextUniqueName(prefix, used, ref index);
        }
    }
}
#endif
