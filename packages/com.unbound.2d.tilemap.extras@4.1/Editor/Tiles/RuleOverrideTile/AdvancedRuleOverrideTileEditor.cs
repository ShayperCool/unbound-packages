// Clean-room implementation for Unbound (MIT License).
// Copyright (c) Unbound Contributors

using System;
using System.Collections.Generic;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace UnityEditor
{
    [CustomEditor(typeof(AdvancedRuleOverrideTile))]
    public class AdvancedRuleOverrideTileEditor : RuleOverrideTileEditor
    {
        private readonly List<KeyValuePair<RuleTile.TilingRule, RuleTile.TilingRuleOutput>> m_Rules =
            new List<KeyValuePair<RuleTile.TilingRule, RuleTile.TilingRuleOutput>>();

        private ReorderableList m_RuleList;
        private int m_ValidRuleCount;

        public new AdvancedRuleOverrideTile overrideTile => target as AdvancedRuleOverrideTile;

        public override void OnEnable()
        {
            if (overrideTile == null)
                return;

            if (overrideTile.m_Tile != null && overrideTile.m_InstanceTile == null)
            {
                EnsureInstanceTile();
                overrideTile.Override();
            }

            overrideTile.GetOverrides(m_Rules, ref m_ValidRuleCount);
            m_RuleList = new ReorderableList(m_Rules, typeof(KeyValuePair<RuleTile.TilingRule, RuleTile.TilingRuleOutput>), false, true, false, false)
            {
                drawHeaderCallback = DrawRulesHeader,
                drawElementCallback = DrawRuleElement,
                elementHeightCallback = GetRuleElementHeight
            };
        }

        public override void OnInspectorGUI()
        {
            if (overrideTile == null)
                return;

            DrawTileField();
            if (overrideTile.m_Tile != null && overrideTile.m_InstanceTile == null)
            {
                EnsureInstanceTile();
                overrideTile.Override();
            }
            DrawCustomFields();

            EditorGUI.BeginChangeCheck();
            overrideTile.m_DefaultSprite = EditorGUILayout.ObjectField("Default Sprite", overrideTile.m_DefaultSprite, typeof(Sprite), false) as Sprite;
            overrideTile.m_DefaultGameObject = EditorGUILayout.ObjectField("Default GameObject", overrideTile.m_DefaultGameObject, typeof(GameObject), false) as GameObject;
            overrideTile.m_DefaultColliderType = (Tile.ColliderType)EditorGUILayout.EnumPopup("Default Collider", overrideTile.m_DefaultColliderType);

            overrideTile.GetOverrides(m_Rules, ref m_ValidRuleCount);
            if (m_RuleList != null)
                m_RuleList.DoLayoutList();

            if (EditorGUI.EndChangeCheck())
            {
                SaveTile();
            }
        }

        public void DrawRulesHeader(Rect rect)
        {
            GUI.Label(rect, "Tiling Rules");
        }

        public void DrawRuleElement(Rect rect, int index, bool active, bool focused)
        {
            if (index < 0 || index >= m_Rules.Count)
                return;

            KeyValuePair<RuleTile.TilingRule, RuleTile.TilingRuleOutput> pair = m_Rules[index];
            bool isMissing = index >= m_ValidRuleCount;
            bool isOverride = pair.Value != null;
            RuleTile.TilingRuleOutput displayRule = isOverride ? pair.Value : pair.Key;
            DrawRule(rect, displayRule, isOverride, pair.Key, isMissing);
        }

        public void DrawRule(Rect rect, RuleTile.TilingRuleOutput rule, bool isOverride, RuleTile.TilingRule originalRule, bool isMissing)
        {
            if (overrideTile == null || rule == null)
                return;

            float toggleWidth = 20f;
            Rect toggleRect = new Rect(rect.xMin, rect.yMin + 2f, toggleWidth, RuleTileEditor.k_SingleLineHeight);
            bool newOverride = EditorGUI.Toggle(toggleRect, isOverride);
            if (newOverride != isOverride && originalRule != null)
            {
                overrideTile[originalRule] = newOverride ? originalRule : null;
                SaveTile();
                return;
            }

            Rect contentRect = new Rect(rect.xMin + toggleWidth, rect.yMin + 2f, Math.Max(0f, rect.width - toggleWidth), rect.height);
            using (new EditorGUI.DisabledScope(!isOverride || isMissing))
            {
                if (ruleTileEditor != null)
                {
                    ruleTileEditor.RuleInspectorOnGUI(contentRect, rule);
                }
            }
        }

        public float GetRuleElementHeight(int index)
        {
            if (index < 0 || index >= m_Rules.Count)
                return RuleTileEditor.k_DefaultElementHeight;

            KeyValuePair<RuleTile.TilingRule, RuleTile.TilingRuleOutput> pair = m_Rules[index];
            if (ruleTileEditor != null)
            {
                return ruleTileEditor.GetElementHeight(pair.Value ?? (RuleTile.TilingRuleOutput)pair.Key);
            }
            return RuleTileEditor.k_DefaultElementHeight + RuleTileEditor.k_PaddingBetweenRules;
        }
    }
}
