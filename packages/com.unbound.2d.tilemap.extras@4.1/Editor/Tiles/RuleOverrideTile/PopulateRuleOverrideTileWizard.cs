// Clean-room implementation for Unbound (MIT License).
// Copyright (c) Unbound Contributors

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.Tilemaps;

namespace UnityEditor.Tilemaps
{
    [MovedFrom(true, "UnityEditor")]
    public class PopulateRuleOverideTileWizard : ScriptableWizard
    {
        public Texture2D m_spriteSet;

        private RuleOverrideTile m_tileset;

        public static void CreateWizard(RuleOverrideTile target)
        {
            PopulateRuleOverideTileWizard wizard = DisplayWizard<PopulateRuleOverideTileWizard>("Populate Override", "Populate");
            wizard.m_tileset = target;
        }

        public static void CloneWizard(PopulateRuleOverideTileWizard oldWizard)
        {
            if (oldWizard == null)
                return;

            PopulateRuleOverideTileWizard wizard = DisplayWizard<PopulateRuleOverideTileWizard>("Populate Override", "Populate");
            wizard.m_tileset = oldWizard.m_tileset;
            wizard.m_spriteSet = oldWizard.m_spriteSet;
        }

        private void OnWizardCreate()
        {
            if (m_tileset == null || m_spriteSet == null)
                return;

            string path = AssetDatabase.GetAssetPath(m_spriteSet);
            if (string.IsNullOrEmpty(path))
                return;

            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
            List<Sprite> replacementSprites = new List<Sprite>();
            for (int i = 0; i < assets.Length; i++)
            {
                if (assets[i] is Sprite sp)
                    replacementSprites.Add(sp);
            }

            List<KeyValuePair<Sprite, Sprite>> overrides = new List<KeyValuePair<Sprite, Sprite>>();
            int validCount = 0;
            m_tileset.GetOverrides(overrides, ref validCount);

            int limit = validCount < replacementSprites.Count ? validCount : replacementSprites.Count;
            for (int i = 0; i < limit; i++)
            {
                overrides[i] = new KeyValuePair<Sprite, Sprite>(overrides[i].Key, replacementSprites[i]);
            }

            m_tileset.ApplyOverrides(overrides);
            m_tileset.Override();
            EditorUtility.SetDirty(m_tileset);
        }
    }
}
