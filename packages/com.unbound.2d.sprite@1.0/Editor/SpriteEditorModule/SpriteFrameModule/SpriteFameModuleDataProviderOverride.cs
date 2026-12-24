#if UNITY_EDITOR
using System;
using UnityEngine;

namespace UnityEditor.U2D.Sprites
{
    internal partial class SpriteFrameModule
    {
        SpriteImportMode ISpriteEditorDataProvider.spriteImportMode
        {
            get
            {
                var dp = spriteEditor?.GetDataProvider<ISpriteEditorDataProvider>();
                return dp != null ? dp.spriteImportMode : SpriteImportMode.None;
            }
        }

        public float pixelsPerUnit
        {
            get
            {
                var dp = spriteEditor?.GetDataProvider<ISpriteEditorDataProvider>();
                return dp != null ? dp.pixelsPerUnit : 100f;
            }
        }

        public UnityEngine.Object targetObject
        {
            get
            {
                var dp = spriteEditor?.GetDataProvider<ISpriteEditorDataProvider>();
                return dp?.targetObject;
            }
        }

        public Texture2D texture
        {
            get
            {
                if (m_HasTextureOverride)
                    return m_OverrideMainTexture;
                var texDp = spriteEditor?.GetDataProvider<ITextureDataProvider>();
                return texDp?.texture;
            }
        }

        public Texture2D previewTexture
        {
            get
            {
                if (m_HasTextureOverride)
                    return m_OverridePreviewTexture;
                var texDp = spriteEditor?.GetDataProvider<ITextureDataProvider>();
                return texDp?.previewTexture;
            }
        }

        public SpriteRect[] GetSpriteRects()
        {
            if (m_RectsCache != null)
                return m_RectsCache.spriteRects.ToArray();
            var dp = spriteEditor?.GetDataProvider<ISpriteEditorDataProvider>();
            return dp != null ? dp.GetSpriteRects() : Array.Empty<SpriteRect>();
        }

        public void SetSpriteRects(SpriteRect[] spriteRects)
        {
            if (m_RectsCache == null)
                PopulateSpriteRectsCache();
            if (m_RectsCache != null)
                m_RectsCache.SetSpriteRects(spriteRects != null ? new System.Collections.Generic.List<SpriteRect>(spriteRects) : new System.Collections.Generic.List<SpriteRect>());
            NotifyOnSpriteRectChanged();
        }

        public void Apply()
        {
            spriteEditor?.GetDataProvider<ISpriteEditorDataProvider>()?.Apply();
        }

        public void InitSpriteEditorDataProvider()
        {
            spriteEditor?.GetDataProvider<ISpriteEditorDataProvider>()?.InitSpriteEditorDataProvider();
            PopulateSpriteRectsCache();
        }

        public override T GetDataProvider<T>()
        {
            if (typeof(T) == typeof(ISpriteEditorDataProvider) || typeof(T) == typeof(ITextureDataProvider))
                return this as T;
            return base.GetDataProvider<T>();
        }

        public bool HasDataProvider(Type type)
        {
            if (type == typeof(ISpriteEditorDataProvider) || type == typeof(ITextureDataProvider))
                return true;
            var dp = spriteEditor?.GetDataProvider<ISpriteEditorDataProvider>();
            return dp != null && dp.HasDataProvider(type);
        }

        public new void GetTextureActualWidthAndHeight(out int width, out int height)
        {
            if (m_HasTextureOverride)
            {
                width = m_OverrideWidth;
                height = m_OverrideHeight;
                return;
            }
            base.GetTextureActualWidthAndHeight(out width, out height);
        }

        public Texture2D GetReadableTexture2D()
        {
            if (m_HasTextureOverride && m_OverrideMainTexture != null)
                return m_OverrideMainTexture;
            var texDp = spriteEditor?.GetDataProvider<ITextureDataProvider>();
            return texDp?.GetReadableTexture2D();
        }

        public bool OverrideTextures(Texture2D mainTexture, Texture2D previewTexture, int width, int height)
        {
            m_OverrideMainTexture = mainTexture;
            m_OverridePreviewTexture = previewTexture;
            m_OverrideWidth = width;
            m_OverrideHeight = height;
            m_HasTextureOverride = mainTexture != null || previewTexture != null;
            SetPreviewTexture(m_OverridePreviewTexture ?? m_OverrideMainTexture, width, height);
            m_TextureDataChanged?.Invoke(this);
            return m_HasTextureOverride;
        }

        public void RegisterDataChangeCallback(Action<ISpriteEditorDataProvider> action)
        {
            m_SpriteDataChanged += action;
        }

        public void UnregisterDataChangeCallback(Action<ISpriteEditorDataProvider> action)
        {
            m_SpriteDataChanged -= action;
        }

        public void RegisterDataChangeCallback(Action<ITextureDataProvider> action)
        {
            m_TextureDataChanged += action;
        }

        public void UnregisterDataChangeCallback(Action<ITextureDataProvider> action)
        {
            m_TextureDataChanged -= action;
        }

        public void RegisterSourceTextureOverride(Action<string> action)
        {
            m_SourceTextureOverride += action;
        }

        public void UnregisterSourceTextureOverride(Action<string> action)
        {
            m_SourceTextureOverride -= action;
        }
    }
}
#endif
