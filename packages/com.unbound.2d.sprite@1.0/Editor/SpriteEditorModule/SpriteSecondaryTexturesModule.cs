#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace UnityEditor._2D.Sprite.Editor
{
    [RequireSpriteDataProvider(typeof(ISecondaryTextureDataProvider), typeof(ITextureDataProvider))]
    internal class SpriteSecondaryTexturesModule : SpriteEditorModuleBase
    {
        private readonly IEventSystem m_EventSystem;
        private readonly IUndoSystem m_UndoSystem;
        private readonly IAssetDatabase m_AssetDatabase;
        private readonly List<SecondarySpriteTexture> m_SecondaryTextures = new List<SecondarySpriteTexture>();

        public SpriteSecondaryTexturesModule(ISpriteEditor sw, IEventSystem es, IUndoSystem us, IAssetDatabase ad)
        {
            spriteEditor = sw;
            m_EventSystem = es ?? new EventSystem();
            m_UndoSystem = us ?? new UndoSystem();
            m_AssetDatabase = ad ?? new AssetDatabaseSystem();
        }

        public override string moduleName => "Secondary Textures";

        public override bool CanBeActivated()
        {
            var dp = spriteEditor?.GetDataProvider<ISpriteEditorDataProvider>();
            return dp != null && dp.spriteImportMode != SpriteImportMode.None;
        }

        public override void OnModuleActivate()
        {
            m_SecondaryTextures.Clear();
            var secDp = spriteEditor?.GetDataProvider<ISecondaryTextureDataProvider>();
            if (secDp != null && secDp.textures != null)
                m_SecondaryTextures.AddRange(secDp.textures);
        }

        public override void OnModuleDeactivate()
        {
            m_SecondaryTextures.Clear();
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
            if (apply)
            {
                var secDp = spriteEditor?.GetDataProvider<ISecondaryTextureDataProvider>();
                if (secDp != null)
                    secDp.textures = m_SecondaryTextures.ToArray();
            }
            else
            {
                OnModuleActivate();
            }
            return true;
        }
    }
}
#endif
