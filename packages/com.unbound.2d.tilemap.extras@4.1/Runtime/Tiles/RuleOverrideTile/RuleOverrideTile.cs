// Clean-room implementation for Unbound (MIT License).
// Copyright (c) Unbound Contributors

using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine.Scripting.APIUpdating;

namespace UnityEngine.Tilemaps
{
    [Serializable]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.2d.tilemap.extras@latest/index.html?subfolder=/manual/RuleOverrideTile.html")]
    [MovedFrom(true, "UnityEngine")]
    public class RuleOverrideTile : TileBase
    {
        [Serializable]
        public class TileSpritePair
        {
            public Sprite m_OriginalSprite;
            public Sprite m_OverrideSprite;
        }

        [Serializable]
        public class TileGameObjectPair
        {
            public GameObject m_OriginalGameObject;
            public GameObject m_OverrideGameObject;
        }

        public RuleTile m_Tile;
        public List<TileSpritePair> m_Sprites = new List<TileSpritePair>();
        public List<TileGameObjectPair> m_GameObjects = new List<TileGameObjectPair>();

        [HideInInspector]
        public RuleTile m_InstanceTile;

        public Sprite this[Sprite originalSprite]
        {
            get
            {
                if (m_Sprites == null)
                    return null;
                int count = m_Sprites.Count;
                for (int i = 0; i < count; i++)
                {
                    TileSpritePair pair = m_Sprites[i];
                    if (pair.m_OriginalSprite == originalSprite)
                        return pair.m_OverrideSprite;
                }
                return null;
            }
            set
            {
                if (m_Sprites == null)
                    m_Sprites = new List<TileSpritePair>();

                if (value == null)
                {
                    for (int i = m_Sprites.Count - 1; i >= 0; i--)
                    {
                        if (m_Sprites[i].m_OriginalSprite == originalSprite)
                            m_Sprites.RemoveAt(i);
                    }
                    return;
                }

                int count = m_Sprites.Count;
                for (int i = 0; i < count; i++)
                {
                    if (m_Sprites[i].m_OriginalSprite == originalSprite)
                    {
                        m_Sprites[i].m_OverrideSprite = value;
                        return;
                    }
                }

                m_Sprites.Add(new TileSpritePair
                {
                    m_OriginalSprite = originalSprite,
                    m_OverrideSprite = value
                });
            }
        }

        public GameObject this[GameObject originalGameObject]
        {
            get
            {
                if (m_GameObjects == null)
                    return null;
                int count = m_GameObjects.Count;
                for (int i = 0; i < count; i++)
                {
                    TileGameObjectPair pair = m_GameObjects[i];
                    if (pair.m_OriginalGameObject == originalGameObject)
                        return pair.m_OverrideGameObject;
                }
                return null;
            }
            set
            {
                if (m_GameObjects == null)
                    m_GameObjects = new List<TileGameObjectPair>();

                if (value == null)
                {
                    for (int i = m_GameObjects.Count - 1; i >= 0; i--)
                    {
                        if (m_GameObjects[i].m_OriginalGameObject == originalGameObject)
                            m_GameObjects.RemoveAt(i);
                    }
                    return;
                }

                int count = m_GameObjects.Count;
                for (int i = 0; i < count; i++)
                {
                    if (m_GameObjects[i].m_OriginalGameObject == originalGameObject)
                    {
                        m_GameObjects[i].m_OverrideGameObject = value;
                        return;
                    }
                }

                m_GameObjects.Add(new TileGameObjectPair
                {
                    m_OriginalGameObject = originalGameObject,
                    m_OverrideGameObject = value
                });
            }
        }

        public void ApplyOverrides(IList<KeyValuePair<Sprite, Sprite>> overrides)
        {
            if (overrides == null)
                throw new ArgumentNullException(nameof(overrides));

            for (int i = 0; i < overrides.Count; i++)
                this[overrides[i].Key] = overrides[i].Value;
        }

        public void ApplyOverrides(IList<KeyValuePair<GameObject, GameObject>> overrides)
        {
            if (overrides == null)
                throw new ArgumentNullException(nameof(overrides));

            for (int i = 0; i < overrides.Count; i++)
                this[overrides[i].Key] = overrides[i].Value;
        }

        public void GetOverrides(List<KeyValuePair<Sprite, Sprite>> overrides, ref int validCount)
        {
            if (overrides == null)
                throw new ArgumentNullException(nameof(overrides));

            overrides.Clear();
            List<Sprite> seen = new List<Sprite>();

            if (m_Tile != null)
            {
                if (m_Tile.m_DefaultSprite != null && !seen.Contains(m_Tile.m_DefaultSprite))
                    seen.Add(m_Tile.m_DefaultSprite);

                if (m_Tile.m_TilingRules != null)
                {
                    for (int r = 0; r < m_Tile.m_TilingRules.Count; r++)
                    {
                        RuleTile.TilingRule rule = m_Tile.m_TilingRules[r];
                        if (rule == null || rule.m_Sprites == null)
                            continue;
                        for (int s = 0; s < rule.m_Sprites.Length; s++)
                        {
                            Sprite sp = rule.m_Sprites[s];
                            if (sp != null && !seen.Contains(sp))
                                seen.Add(sp);
                        }
                    }
                }
            }

            validCount = seen.Count;
            for (int i = 0; i < seen.Count; i++)
            {
                Sprite orig = seen[i];
                overrides.Add(new KeyValuePair<Sprite, Sprite>(orig, this[orig]));
            }

            if (m_Sprites != null)
            {
                for (int i = 0; i < m_Sprites.Count; i++)
                {
                    TileSpritePair pair = m_Sprites[i];
                    if (pair.m_OriginalSprite != null && !seen.Contains(pair.m_OriginalSprite))
                    {
                        seen.Add(pair.m_OriginalSprite);
                        overrides.Add(new KeyValuePair<Sprite, Sprite>(pair.m_OriginalSprite, pair.m_OverrideSprite));
                    }
                }
            }
        }

        public void GetOverrides(List<KeyValuePair<GameObject, GameObject>> overrides, ref int validCount)
        {
            if (overrides == null)
                throw new ArgumentNullException(nameof(overrides));

            overrides.Clear();
            List<GameObject> seen = new List<GameObject>();

            if (m_Tile != null)
            {
                if (m_Tile.m_DefaultGameObject != null && !seen.Contains(m_Tile.m_DefaultGameObject))
                    seen.Add(m_Tile.m_DefaultGameObject);

                if (m_Tile.m_TilingRules != null)
                {
                    for (int r = 0; r < m_Tile.m_TilingRules.Count; r++)
                    {
                        RuleTile.TilingRule rule = m_Tile.m_TilingRules[r];
                        if (rule != null && rule.m_GameObject != null && !seen.Contains(rule.m_GameObject))
                            seen.Add(rule.m_GameObject);
                    }
                }
            }

            validCount = seen.Count;
            for (int i = 0; i < seen.Count; i++)
            {
                GameObject orig = seen[i];
                overrides.Add(new KeyValuePair<GameObject, GameObject>(orig, this[orig]));
            }

            if (m_GameObjects != null)
            {
                for (int i = 0; i < m_GameObjects.Count; i++)
                {
                    TileGameObjectPair pair = m_GameObjects[i];
                    if (pair.m_OriginalGameObject != null && !seen.Contains(pair.m_OriginalGameObject))
                    {
                        seen.Add(pair.m_OriginalGameObject);
                        overrides.Add(new KeyValuePair<GameObject, GameObject>(pair.m_OriginalGameObject, pair.m_OverrideGameObject));
                    }
                }
            }
        }

        public void OnEnable()
        {
            if (m_Tile == null)
                return;

            if (m_InstanceTile == null)
                Override();
        }

        public virtual void Override()
        {
            if (!m_Tile)
                return;

            if (!m_InstanceTile)
            {
                m_InstanceTile = CreateInstance(m_Tile.GetType()) as RuleTile;
                if (m_InstanceTile == null)
                    return;
                m_InstanceTile.hideFlags = HideFlags.NotEditable;
                m_InstanceTile.name = m_Tile.name + " (Override)";
#if UNITY_EDITOR
                if (UnityEditor.AssetDatabase.Contains(this))
                {
                    UnityEditor.AssetDatabase.AddObjectToAsset(m_InstanceTile, this);
                }
#endif
            }

            PrepareOverride();

            Sprite defaultSpriteOverride = this[m_InstanceTile.m_DefaultSprite];
            if (defaultSpriteOverride != null)
                m_InstanceTile.m_DefaultSprite = defaultSpriteOverride;

            GameObject defaultGoOverride = this[m_InstanceTile.m_DefaultGameObject];
            if (defaultGoOverride != null)
                m_InstanceTile.m_DefaultGameObject = defaultGoOverride;

            if (m_InstanceTile.m_TilingRules != null)
            {
                for (int r = 0; r < m_InstanceTile.m_TilingRules.Count; r++)
                {
                    RuleTile.TilingRule rule = m_InstanceTile.m_TilingRules[r];
                    if (rule == null)
                        continue;

                    if (rule.m_Sprites != null)
                    {
                        for (int s = 0; s < rule.m_Sprites.Length; s++)
                        {
                            Sprite spriteOverride = this[rule.m_Sprites[s]];
                            if (spriteOverride != null)
                                rule.m_Sprites[s] = spriteOverride;
                        }
                    }

                    GameObject goOverride = this[rule.m_GameObject];
                    if (goOverride != null)
                        rule.m_GameObject = goOverride;
                }
            }

            m_InstanceTile.UpdateNeighborPositions();
        }

        public void PrepareOverride()
        {
            if (!m_Tile || !m_InstanceTile)
                return;

            FieldInfo[] customFields = m_InstanceTile.GetCustomFields(true);
            object[] preservedValues = null;
            RuleTile snapshot = null;

            if (customFields.Length > 0)
            {
                snapshot = Instantiate(m_InstanceTile);
                preservedValues = new object[customFields.Length];
                for (int i = 0; i < customFields.Length; i++)
                    preservedValues[i] = customFields[i].GetValue(snapshot);
            }

            try
            {
                string tileJson = JsonUtility.ToJson(m_Tile);
                JsonUtility.FromJsonOverwrite(tileJson, m_InstanceTile);

                if (preservedValues != null)
                {
                    for (int i = 0; i < customFields.Length; i++)
                        customFields[i].SetValue(m_InstanceTile, preservedValues[i]);
                }
            }
            finally
            {
                if (snapshot != null)
                {
#if UNITY_EDITOR
                    DestroyImmediate(snapshot);
#else
                    Destroy(snapshot);
#endif
                }
            }
        }

        public override bool GetTileAnimationData(Vector3Int position, ITilemap tilemap, ref TileAnimationData tileAnimationData)
        {
            if (!m_InstanceTile)
                return false;
            return m_InstanceTile.GetTileAnimationData(position, tilemap, ref tileAnimationData);
        }

        public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData tileData)
        {
            if (!m_InstanceTile)
                return;
            m_InstanceTile.GetTileData(position, tilemap, ref tileData);
        }

        public override void RefreshTile(Vector3Int position, ITilemap tilemap)
        {
            if (!m_InstanceTile)
                return;
            m_InstanceTile.RefreshTile(position, tilemap);
        }

        public override bool StartUp(Vector3Int position, ITilemap tilemap, GameObject go)
        {
            if (!m_InstanceTile)
                return true;
            return m_InstanceTile.StartUp(position, tilemap, go);
        }
    }
}
