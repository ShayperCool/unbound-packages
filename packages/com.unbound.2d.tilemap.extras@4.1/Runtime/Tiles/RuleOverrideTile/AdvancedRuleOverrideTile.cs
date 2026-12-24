// Clean-room implementation for Unbound (MIT License).
// Copyright (c) Unbound Contributors

using System;
using System.Collections.Generic;
using UnityEngine.Scripting.APIUpdating;

namespace UnityEngine.Tilemaps
{
    [Serializable]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.2d.tilemap.extras@latest/index.html?subfolder=/manual/RuleOverrideTile.html")]
    [MovedFrom(true, "UnityEngine")]
    public class AdvancedRuleOverrideTile : RuleOverrideTile
    {
        public Sprite m_DefaultSprite;
        public GameObject m_DefaultGameObject;
        public Tile.ColliderType m_DefaultColliderType = Tile.ColliderType.Sprite;
        public List<RuleTile.TilingRuleOutput> m_OverrideTilingRules = new List<RuleTile.TilingRuleOutput>();

        public RuleTile.TilingRuleOutput this[RuleTile.TilingRule originalRule]
        {
            get
            {
                if (originalRule == null || m_OverrideTilingRules == null)
                    return null;

                int count = m_OverrideTilingRules.Count;
                int id = originalRule.m_Id;
                for (int i = 0; i < count; i++)
                {
                    RuleTile.TilingRuleOutput candidate = m_OverrideTilingRules[i];
                    if (candidate != null && candidate.m_Id == id)
                        return candidate;
                }
                return null;
            }
            set
            {
                if (originalRule == null)
                    return;

                if (m_OverrideTilingRules == null)
                    m_OverrideTilingRules = new List<RuleTile.TilingRuleOutput>();

                int id = originalRule.m_Id;
                for (int i = m_OverrideTilingRules.Count - 1; i >= 0; i--)
                {
                    if (m_OverrideTilingRules[i] == null || m_OverrideTilingRules[i].m_Id == id)
                        m_OverrideTilingRules.RemoveAt(i);
                }

                if (value != null)
                {
                    RuleTile.TilingRuleOutput copy = CloneRuleOutput(value, id);
                    m_OverrideTilingRules.Add(copy);
                }
            }
        }

        private static RuleTile.TilingRuleOutput CloneRuleOutput(RuleTile.TilingRuleOutput source, int id)
        {
            return new RuleTile.TilingRuleOutput
            {
                m_Id = id,
                m_Sprites = source.m_Sprites != null ? (Sprite[])source.m_Sprites.Clone() : null,
                m_GameObject = source.m_GameObject,
                m_MinAnimationSpeed = source.m_MinAnimationSpeed,
                m_MaxAnimationSpeed = source.m_MaxAnimationSpeed,
                m_PerlinScale = source.m_PerlinScale,
                m_Output = source.m_Output,
                m_ColliderType = source.m_ColliderType,
                m_RandomTransform = source.m_RandomTransform,
            };
        }

        public void ApplyOverrides(IList<KeyValuePair<RuleTile.TilingRule, RuleTile.TilingRuleOutput>> overrides)
        {
            if (overrides == null)
                throw new ArgumentNullException(nameof(overrides));

            for (int i = 0; i < overrides.Count; i++)
                this[overrides[i].Key] = overrides[i].Value;
        }

        public void GetOverrides(List<KeyValuePair<RuleTile.TilingRule, RuleTile.TilingRuleOutput>> overrides, ref int validCount)
        {
            if (overrides == null)
                throw new ArgumentNullException(nameof(overrides));

            overrides.Clear();

            if (m_Tile != null && m_Tile.m_TilingRules != null)
            {
                for (int i = 0; i < m_Tile.m_TilingRules.Count; i++)
                {
                    RuleTile.TilingRule rule = m_Tile.m_TilingRules[i];
                    overrides.Add(new KeyValuePair<RuleTile.TilingRule, RuleTile.TilingRuleOutput>(rule, this[rule]));
                }
            }

            validCount = overrides.Count;

            if (m_OverrideTilingRules != null)
            {
                for (int i = 0; i < m_OverrideTilingRules.Count; i++)
                {
                    RuleTile.TilingRuleOutput overrideRule = m_OverrideTilingRules[i];
                    if (overrideRule == null)
                        continue;

                    bool existsInBase = false;
                    if (m_Tile != null && m_Tile.m_TilingRules != null)
                    {
                        for (int j = 0; j < m_Tile.m_TilingRules.Count; j++)
                        {
                            if (m_Tile.m_TilingRules[j] != null && m_Tile.m_TilingRules[j].m_Id == overrideRule.m_Id)
                            {
                                existsInBase = true;
                                break;
                            }
                        }
                    }

                    if (!existsInBase)
                    {
                        RuleTile.TilingRule placeholder = new RuleTile.TilingRule { m_Id = overrideRule.m_Id };
                        overrides.Add(new KeyValuePair<RuleTile.TilingRule, RuleTile.TilingRuleOutput>(placeholder, overrideRule));
                    }
                }
            }
        }

        public override void Override()
        {
            if (!m_Tile || !m_InstanceTile)
                return;

            PrepareOverride();

            m_InstanceTile.m_DefaultSprite = m_DefaultSprite;
            m_InstanceTile.m_DefaultGameObject = m_DefaultGameObject;
            m_InstanceTile.m_DefaultColliderType = m_DefaultColliderType;

            if (m_InstanceTile.m_TilingRules != null)
            {
                for (int i = 0; i < m_InstanceTile.m_TilingRules.Count; i++)
                {
                    RuleTile.TilingRule rule = m_InstanceTile.m_TilingRules[i];
                    if (rule == null)
                        continue;

                    RuleTile.TilingRuleOutput overrideOutput = this[rule];
                    if (overrideOutput != null)
                    {
                        rule.m_Sprites = overrideOutput.m_Sprites != null ? (Sprite[])overrideOutput.m_Sprites.Clone() : null;
                        rule.m_GameObject = overrideOutput.m_GameObject;
                        rule.m_MinAnimationSpeed = overrideOutput.m_MinAnimationSpeed;
                        rule.m_MaxAnimationSpeed = overrideOutput.m_MaxAnimationSpeed;
                        rule.m_PerlinScale = overrideOutput.m_PerlinScale;
                        rule.m_Output = overrideOutput.m_Output;
                        rule.m_ColliderType = overrideOutput.m_ColliderType;
                        rule.m_RandomTransform = overrideOutput.m_RandomTransform;
                    }
                }
            }

            m_InstanceTile.UpdateNeighborPositions();
        }
    }
}
