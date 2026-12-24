// Clean-room implementation for Unbound (MIT License).
// Copyright (c) Unbound Contributors

using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine.Serialization;
using UnityEngine.Tilemaps;

namespace UnityEngine
{
    public class RuleTile<T> : RuleTile
    {
        public sealed override Type m_NeighborType => typeof(T);
    }

    [Serializable]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.2d.tilemap.extras@latest/index.html?subfolder=/manual/RuleTile.html")]
    public class RuleTile : TileBase
    {
        public virtual Type m_NeighborType => typeof(TilingRuleOutput.Neighbor);

        public Sprite m_DefaultSprite;
        public GameObject m_DefaultGameObject;
        public Tile.ColliderType m_DefaultColliderType = Tile.ColliderType.Sprite;

        public virtual int m_RotationAngle => 90;
        public int m_RotationCount => 360 / m_RotationAngle;

        [Serializable]
        public class TilingRuleOutput
        {
            public int m_Id;
            public Sprite[] m_Sprites = new Sprite[1];
            public GameObject m_GameObject;

            [FormerlySerializedAs("m_AnimationSpeed")]
            public float m_MinAnimationSpeed = 1f;

            [FormerlySerializedAs("m_AnimationSpeed")]
            public float m_MaxAnimationSpeed = 1f;

            public float m_PerlinScale = 0.5f;
            public OutputSprite m_Output = OutputSprite.Single;
            public Tile.ColliderType m_ColliderType = Tile.ColliderType.Sprite;
            public Transform m_RandomTransform;

            public class Neighbor
            {
                public const int This = 1;
                public const int NotThis = 2;
            }

            public enum Transform
            {
                Fixed = 0,
                Rotated = 1,
                MirrorX = 2,
                MirrorY = 3,
                MirrorXY = 4,
                RotatedMirror = 5
            }

            public enum OutputSprite
            {
                Single = 0,
                Random = 1,
                Animation = 2
            }
        }

        [Serializable]
        public class TilingRule : TilingRuleOutput
        {
            public List<int> m_Neighbors = new List<int>();
            public List<Vector3Int> m_NeighborPositions = new List<Vector3Int>()
            {
                new Vector3Int(-1, 1, 0),
                new Vector3Int(0, 1, 0),
                new Vector3Int(1, 1, 0),
                new Vector3Int(-1, 0, 0),
                new Vector3Int(1, 0, 0),
                new Vector3Int(-1, -1, 0),
                new Vector3Int(0, -1, 0),
                new Vector3Int(1, -1, 0),
            };
            public Transform m_RuleTransform;

            public TilingRule Clone()
            {
                TilingRule copy = new TilingRule
                {
                    m_Neighbors = m_Neighbors != null ? new List<int>(m_Neighbors) : new List<int>(),
                    m_NeighborPositions = m_NeighborPositions != null ? new List<Vector3Int>(m_NeighborPositions) : new List<Vector3Int>(),
                    m_RuleTransform = m_RuleTransform,
                    m_Sprites = m_Sprites != null ? (Sprite[])m_Sprites.Clone() : null,
                    m_GameObject = m_GameObject,
                    m_MinAnimationSpeed = m_MinAnimationSpeed,
                    m_MaxAnimationSpeed = m_MaxAnimationSpeed,
                    m_PerlinScale = m_PerlinScale,
                    m_Output = m_Output,
                    m_ColliderType = m_ColliderType,
                    m_RandomTransform = m_RandomTransform,
                };
                return copy;
            }

            public Dictionary<Vector3Int, int> GetNeighbors()
            {
                Dictionary<Vector3Int, int> dict = new Dictionary<Vector3Int, int>();
                if (m_Neighbors == null || m_NeighborPositions == null)
                    return dict;
                int count = Math.Min(m_Neighbors.Count, m_NeighborPositions.Count);
                for (int i = 0; i < count; i++)
                {
                    dict[m_NeighborPositions[i]] = m_Neighbors[i];
                }
                return dict;
            }

            public void ApplyNeighbors(Dictionary<Vector3Int, int> dict)
            {
                if (m_NeighborPositions == null)
                    m_NeighborPositions = new List<Vector3Int>();
                else
                    m_NeighborPositions.Clear();

                if (m_Neighbors == null)
                    m_Neighbors = new List<int>();
                else
                    m_Neighbors.Clear();

                if (dict == null)
                    return;

                foreach (KeyValuePair<Vector3Int, int> kvp in dict)
                {
                    m_NeighborPositions.Add(kvp.Key);
                    m_Neighbors.Add(kvp.Value);
                }
            }

            public BoundsInt GetBounds()
            {
                int minX = 0;
                int minY = 0;
                int maxX = 1;
                int maxY = 1;

                if (m_Neighbors != null && m_NeighborPositions != null)
                {
                    int count = Math.Min(m_Neighbors.Count, m_NeighborPositions.Count);
                    for (int i = 0; i < count; i++)
                    {
                        Vector3Int pos = m_NeighborPositions[i];
                        if (pos.x < minX) minX = pos.x;
                        if (pos.y < minY) minY = pos.y;
                        if (pos.x + 1 > maxX) maxX = pos.x + 1;
                        if (pos.y + 1 > maxY) maxY = pos.y + 1;
                    }
                }

                return new BoundsInt(minX, minY, 0, maxX - minX, maxY - minY, 1);
            }
        }

        public class DontOverride : Attribute
        {
        }

        [HideInInspector]
        public List<TilingRule> m_TilingRules = new List<TilingRule>();

        private readonly HashSet<Vector3Int> m_NeighborPositions = new HashSet<Vector3Int>();
        private bool m_HasAnimationRule;
        private bool m_HasAnimationRuleValid;
        private int m_CachedRuleCount = -1;

        public HashSet<Vector3Int> neighborPositions
        {
            get
            {
                if (m_NeighborPositions.Count == 0)
                {
                    PopulateNeighborPositions();
                    if (m_NeighborPositions.Count > 0)
                        unchecked { s_NeighborPositionsVersion++; }
                }
                return m_NeighborPositions;
            }
        }

        private sealed class TilemapCacheEntry
        {
            public Tilemap Tilemap;
            public TileBase[] UsedTiles = Array.Empty<TileBase>();
            public int UsedTileCount;
            public int NeighborPositionsVersion;
            public readonly HashSet<Vector3Int> NeighborPositionSet = new HashSet<Vector3Int>();
            public readonly List<Vector3Int> NeighborPositionList = new List<Vector3Int>();
        }

        private static readonly Dictionary<Tilemap, int> s_TilemapCacheIndex = new Dictionary<Tilemap, int>();
        private static readonly List<TilemapCacheEntry> s_TilemapCacheEntries = new List<TilemapCacheEntry>();
        private static TileBase[] s_UsedTilesScratch = new TileBase[16];
        private static bool s_NeedsSweep;
        private static int s_SweepCursor;
        private static int s_NeighborPositionsVersion = 1;

        private void OnValidate()
        {
            m_HasAnimationRuleValid = false;
            m_NeighborPositions.Clear();
            unchecked { s_NeighborPositionsVersion++; }
        }

        public void UpdateNeighborPositions()
        {
            m_HasAnimationRuleValid = false;
            PopulateNeighborPositions();
            unchecked { s_NeighborPositionsVersion++; }
        }

        private void PopulateNeighborPositions()
        {
            m_NeighborPositions.Clear();

            if (m_TilingRules == null)
                return;

            int ruleCount = m_TilingRules.Count;
            for (int r = 0; r < ruleCount; r++)
            {
                TilingRule rule = m_TilingRules[r];
                if (rule == null || rule.m_Neighbors == null || rule.m_NeighborPositions == null)
                    continue;

                int minCount = Math.Min(rule.m_Neighbors.Count, rule.m_NeighborPositions.Count);
                for (int i = 0; i < minCount; i++)
                {
                    Vector3Int position = rule.m_NeighborPositions[i];
                    m_NeighborPositions.Add(position);

                    switch (rule.m_RuleTransform)
                    {
                        case TilingRuleOutput.Transform.Rotated:
                            for (int angle = m_RotationAngle; angle < 360; angle += m_RotationAngle)
                                m_NeighborPositions.Add(GetRotatedPosition(position, angle));
                            break;
                        case TilingRuleOutput.Transform.MirrorX:
                            m_NeighborPositions.Add(GetMirroredPosition(position, true, false));
                            break;
                        case TilingRuleOutput.Transform.MirrorY:
                            m_NeighborPositions.Add(GetMirroredPosition(position, false, true));
                            break;
                        case TilingRuleOutput.Transform.MirrorXY:
                            m_NeighborPositions.Add(GetMirroredPosition(position, true, false));
                            m_NeighborPositions.Add(GetMirroredPosition(position, false, true));
                            m_NeighborPositions.Add(GetMirroredPosition(position, true, true));
                            break;
                        case TilingRuleOutput.Transform.RotatedMirror:
                            for (int angle = 0; angle < 360; angle += m_RotationAngle)
                            {
                                if (angle != 0)
                                    m_NeighborPositions.Add(GetRotatedPosition(position, angle));
                                m_NeighborPositions.Add(GetRotatedPosition(GetMirroredPosition(position, true, false), angle));
                            }
                            break;
                    }
                }
            }
        }

        private bool HasAnimationRule()
        {
            int count = m_TilingRules != null ? m_TilingRules.Count : 0;
            if (m_HasAnimationRuleValid && m_CachedRuleCount == count)
                return m_HasAnimationRule;

            bool found = false;
            for (int i = 0; i < count; i++)
            {
                TilingRule rule = m_TilingRules[i];
                if (rule != null && rule.m_Output == TilingRuleOutput.OutputSprite.Animation)
                {
                    found = true;
                    break;
                }
            }

            m_HasAnimationRule = found;
            m_CachedRuleCount = count;
            m_HasAnimationRuleValid = true;
            return found;
        }

        public override bool StartUp(Vector3Int position, ITilemap tilemap, GameObject instantiatedGameObject)
        {
            if (instantiatedGameObject != null)
            {
                Tilemap tmpMap = tilemap != null ? tilemap.GetComponent<Tilemap>() : null;
                Matrix4x4 orientMatrix = tmpMap != null ? tmpMap.orientationMatrix : Matrix4x4.identity;

                Matrix4x4 gameObjectTransform = Matrix4x4.identity;
                if (m_TilingRules != null && tilemap != null)
                {
                    for (int i = 0; i < m_TilingRules.Count; i++)
                    {
                        TilingRule rule = m_TilingRules[i];
                        if (rule == null)
                            continue;
                        if (RuleMatches(rule, position, tilemap, ref gameObjectTransform))
                            break;
                    }
                }

                Matrix4x4 combined = orientMatrix * gameObjectTransform;
                Vector3 translation = new Vector3(combined.m03, combined.m13, combined.m23);
                Vector3 col1 = new Vector3(combined.m01, combined.m11, combined.m21);
                Vector3 col2 = new Vector3(combined.m02, combined.m12, combined.m22);

                Vector3 cellLocal = tmpMap != null
                    ? tmpMap.CellToLocalInterpolated(position + tmpMap.tileAnchor)
                    : (Vector3)position;

                instantiatedGameObject.transform.localPosition = translation + cellLocal;
                instantiatedGameObject.transform.localRotation = Quaternion.LookRotation(col2, col1);
                instantiatedGameObject.transform.localScale = combined.lossyScale;
            }

            return true;
        }

        public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData tileData)
        {
            Matrix4x4 iden = Matrix4x4.identity;
            tileData.sprite = m_DefaultSprite;
            tileData.gameObject = m_DefaultGameObject;
            tileData.colliderType = m_DefaultColliderType;
            tileData.flags = TileFlags.LockTransform;
            tileData.transform = iden;

            if (m_TilingRules == null)
                return;

            Matrix4x4 transform = iden;
            int ruleCount = m_TilingRules.Count;
            for (int i = 0; i < ruleCount; i++)
            {
                TilingRule rule = m_TilingRules[i];
                if (rule == null)
                    continue;

                if (RuleMatches(rule, position, tilemap, ref transform))
                {
                    switch (rule.m_Output)
                    {
                        case TilingRuleOutput.OutputSprite.Single:
                        case TilingRuleOutput.OutputSprite.Animation:
                            if (rule.m_Sprites != null && rule.m_Sprites.Length > 0)
                                tileData.sprite = rule.m_Sprites[0];
                            break;
                        case TilingRuleOutput.OutputSprite.Random:
                            if (rule.m_Sprites != null && rule.m_Sprites.Length > 0)
                            {
                                int index = Mathf.Clamp(
                                    Mathf.FloorToInt(GetPerlinValue(position, rule.m_PerlinScale, 100000f) * rule.m_Sprites.Length),
                                    0,
                                    rule.m_Sprites.Length - 1);
                                tileData.sprite = rule.m_Sprites[index];
                            }
                            if (rule.m_RandomTransform != TilingRuleOutput.Transform.Fixed)
                                transform = ApplyRandomTransform(rule.m_RandomTransform, transform, rule.m_PerlinScale, position);
                            break;
                    }

                    tileData.transform = transform;
                    tileData.gameObject = rule.m_GameObject;
                    tileData.colliderType = rule.m_ColliderType;
                    break;
                }
            }
        }

        public static float GetPerlinValue(Vector3Int position, float scale, float offset)
        {
            return Mathf.PerlinNoise((position.x + offset) * scale, (position.y + offset) * scale);
        }

        public override bool GetTileAnimationData(Vector3Int position, ITilemap tilemap, ref TileAnimationData tileAnimationData)
        {
            if (!HasAnimationRule())
                return false;

            Matrix4x4 transform = Matrix4x4.identity;
            int ruleCount = m_TilingRules.Count;
            for (int i = 0; i < ruleCount; i++)
            {
                TilingRule rule = m_TilingRules[i];
                if (rule == null)
                    continue;

                if (RuleMatches(rule, position, tilemap, ref transform))
                {
                    if (rule.m_Output == TilingRuleOutput.OutputSprite.Animation)
                    {
                        tileAnimationData.animatedSprites = rule.m_Sprites;
                        tileAnimationData.animationSpeed = UnityEngine.Random.Range(rule.m_MinAnimationSpeed, rule.m_MaxAnimationSpeed);
                        return true;
                    }
                    return false;
                }
            }

            return false;
        }

        public override void RefreshTile(Vector3Int position, ITilemap tilemap)
        {
            base.RefreshTile(position, tilemap);

            if (tilemap == null)
                return;

            Tilemap tm = tilemap.GetComponent<Tilemap>();
            if (tm == null)
                return;

            TilemapCacheEntry entry = GetOrUpdateTilemapCache(tm);
            List<Vector3Int> offsets = entry.NeighborPositionList;
            int offsetCount = offsets.Count;

            for (int i = 0; i < offsetCount; i++)
            {
                Vector3Int offset = offsets[i];
                Vector3Int offsetPosition = GetOffsetPositionReverse(position, offset);
                TileBase tile = tilemap.GetTile(offsetPosition);
                if (tile == null)
                    continue;

                RuleTile ruleTile = UnwrapRuleTile(tile);
                if (ruleTile != null && (ruleTile == this || ruleTile.neighborPositions.Contains(offset)))
                {
                    base.RefreshTile(offsetPosition, tilemap);
                }
            }
        }

        private static RuleTile UnwrapRuleTile(TileBase tile)
        {
            if (tile is RuleTile rt)
                return rt;
            if (tile is RuleOverrideTile rot)
                return rot.m_Tile;
            return null;
        }

        private static void RemoveCacheEntryAt(int index)
        {
            int last = s_TilemapCacheEntries.Count - 1;
            TilemapCacheEntry dead = s_TilemapCacheEntries[index];
            s_TilemapCacheIndex.Remove(dead.Tilemap);

            if (index != last)
            {
                TilemapCacheEntry moved = s_TilemapCacheEntries[last];
                s_TilemapCacheEntries[index] = moved;
                s_TilemapCacheIndex[moved.Tilemap] = index;
            }
            s_TilemapCacheEntries.RemoveAt(last);
        }

        private static void SweepDeadTilemaps()
        {
            for (int i = s_TilemapCacheEntries.Count - 1; i >= 0; i--)
            {
                if (s_TilemapCacheEntries[i].Tilemap == null)
                    RemoveCacheEntryAt(i);
            }
            s_NeedsSweep = false;
        }

        private static TilemapCacheEntry GetOrUpdateTilemapCache(Tilemap tm)
        {
            TilemapCacheEntry entry;
            if (s_TilemapCacheIndex.TryGetValue(tm, out int idx))
            {
                entry = s_TilemapCacheEntries[idx];
                if (s_NeedsSweep)
                {
                    SweepDeadTilemaps();
                }
                else if (s_TilemapCacheEntries.Count > 1)
                {
                    if (s_SweepCursor >= s_TilemapCacheEntries.Count)
                        s_SweepCursor = 0;
                    if (s_TilemapCacheEntries[s_SweepCursor].Tilemap == null)
                        RemoveCacheEntryAt(s_SweepCursor);
                    else
                        s_SweepCursor++;
                }
            }
            else
            {
                SweepDeadTilemaps();
                entry = new TilemapCacheEntry { Tilemap = tm };
                int newIndex = s_TilemapCacheEntries.Count;
                s_TilemapCacheEntries.Add(entry);
                s_TilemapCacheIndex[tm] = newIndex;
                s_NeedsSweep = true;
            }

            int usedCount = tm.GetUsedTilesCount();
            if (s_UsedTilesScratch.Length < usedCount)
            {
                int newLen = s_UsedTilesScratch.Length;
                while (newLen < usedCount)
                    newLen = Math.Max(16, newLen * 2);
                s_UsedTilesScratch = new TileBase[newLen];
            }

            int actualCount = tm.GetUsedTilesNonAlloc(s_UsedTilesScratch);
            int currentVersion = s_NeighborPositionsVersion;
            bool unchanged = entry.NeighborPositionsVersion == currentVersion && actualCount == entry.UsedTileCount;
            if (unchanged)
            {
                TileBase[] cached = entry.UsedTiles;
                for (int i = 0; i < actualCount; i++)
                {
                    if (!ReferenceEquals(cached[i], s_UsedTilesScratch[i]))
                    {
                        unchanged = false;
                        break;
                    }
                }
            }

            if (!unchanged)
            {
                if (entry.UsedTiles.Length < actualCount)
                    entry.UsedTiles = new TileBase[actualCount];

                for (int i = 0; i < actualCount; i++)
                    entry.UsedTiles[i] = s_UsedTilesScratch[i];

                // Clear trailing stale references so destroyed tiles can be GC'd
                for (int i = actualCount; i < entry.UsedTileCount; i++)
                    entry.UsedTiles[i] = null;

                entry.UsedTileCount = actualCount;
                entry.NeighborPositionSet.Clear();
                entry.NeighborPositionList.Clear();

                for (int i = 0; i < actualCount; i++)
                {
                    RuleTile rt = UnwrapRuleTile(s_UsedTilesScratch[i]);
                    if (rt == null)
                        continue;

                    HashSet<Vector3Int> positions = rt.neighborPositions;
                    foreach (Vector3Int p in positions)
                    {
                        if (entry.NeighborPositionSet.Add(p))
                            entry.NeighborPositionList.Add(p);
                    }
                }

                entry.NeighborPositionsVersion = s_NeighborPositionsVersion;
            }

            // Clear scratch slots to avoid retaining strong references to tiles
            for (int i = 0; i < actualCount; i++)
                s_UsedTilesScratch[i] = null;

            return entry;
        }

        private static readonly Matrix4x4 s_IdentityMatrix = Matrix4x4.identity;
        private static readonly Matrix4x4 s_MirrorXMatrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(-1f, 1f, 1f));
        private static readonly Matrix4x4 s_MirrorYMatrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(1f, -1f, 1f));
        private static readonly Matrix4x4 s_MirrorXYMatrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(-1f, -1f, 1f));
        private static readonly Matrix4x4 s_Rot90Matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0f, 0f, -90f), Vector3.one);
        private static readonly Matrix4x4 s_Rot180Matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0f, 0f, -180f), Vector3.one);
        private static readonly Matrix4x4 s_Rot270Matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0f, 0f, -270f), Vector3.one);

        private static Matrix4x4 GetRotationMatrix(int angle)
        {
            switch (angle)
            {
                case 0: return s_IdentityMatrix;
                case 90: return s_Rot90Matrix;
                case 180: return s_Rot180Matrix;
                case 270: return s_Rot270Matrix;
                default: return Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0f, 0f, -angle), Vector3.one);
            }
        }

        public virtual bool RuleMatches(TilingRule rule, Vector3Int position, ITilemap tilemap, ref Matrix4x4 transform)
        {
            if (RuleMatches(rule, position, tilemap, 0))
            {
                transform = s_IdentityMatrix;
                return true;
            }

            if (rule.m_RuleTransform == TilingRuleOutput.Transform.Rotated)
            {
                for (int angle = m_RotationAngle; angle < 360; angle += m_RotationAngle)
                {
                    if (RuleMatches(rule, position, tilemap, angle))
                    {
                        transform = GetRotationMatrix(angle);
                        return true;
                    }
                }
            }
            else if (rule.m_RuleTransform == TilingRuleOutput.Transform.MirrorXY)
            {
                if (RuleMatches(rule, position, tilemap, true, true))
                {
                    transform = s_MirrorXYMatrix;
                    return true;
                }
                if (RuleMatches(rule, position, tilemap, true, false))
                {
                    transform = s_MirrorXMatrix;
                    return true;
                }
                if (RuleMatches(rule, position, tilemap, false, true))
                {
                    transform = s_MirrorYMatrix;
                    return true;
                }
            }
            else if (rule.m_RuleTransform == TilingRuleOutput.Transform.MirrorX)
            {
                if (RuleMatches(rule, position, tilemap, true, false))
                {
                    transform = s_MirrorXMatrix;
                    return true;
                }
            }
            else if (rule.m_RuleTransform == TilingRuleOutput.Transform.MirrorY)
            {
                if (RuleMatches(rule, position, tilemap, false, true))
                {
                    transform = s_MirrorYMatrix;
                    return true;
                }
            }
            else if (rule.m_RuleTransform == TilingRuleOutput.Transform.RotatedMirror)
            {
                for (int angle = 0; angle < 360; angle += m_RotationAngle)
                {
                    if (angle != 0 && RuleMatches(rule, position, tilemap, angle))
                    {
                        transform = GetRotationMatrix(angle);
                        return true;
                    }
                    if (RuleMatches(rule, position, tilemap, angle, true))
                    {
                        transform = Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0f, 0f, -angle), new Vector3(-1f, 1f, 1f));
                        return true;
                    }
                }
            }

            return false;
        }

        public virtual Matrix4x4 ApplyRandomTransform(TilingRuleOutput.Transform type, Matrix4x4 original, float perlinScale, Vector3Int position)
        {
            float perlin = GetPerlinValue(position, perlinScale, 200000f);
            switch (type)
            {
                case TilingRuleOutput.Transform.MirrorXY:
                    return original * Matrix4x4.TRS(
                        Vector3.zero,
                        Quaternion.identity,
                        new Vector3(Math.Abs(perlin - 0.5) > 0.25 ? 1f : -1f, perlin < 0.5 ? 1f : -1f, 1f));
                case TilingRuleOutput.Transform.MirrorX:
                    return perlin < 0.5 ? original : original * s_MirrorXMatrix;
                case TilingRuleOutput.Transform.MirrorY:
                    return perlin < 0.5 ? original : original * s_MirrorYMatrix;
                case TilingRuleOutput.Transform.Rotated:
                {
                    int angle = Mathf.Clamp(Mathf.FloorToInt(perlin * m_RotationCount), 0, m_RotationCount - 1) * m_RotationAngle;
                    return GetRotationMatrix(angle);
                }
                case TilingRuleOutput.Transform.RotatedMirror:
                {
                    int angle = Mathf.Clamp(Mathf.FloorToInt(perlin * m_RotationCount), 0, m_RotationCount - 1) * m_RotationAngle;
                    return perlin < 0.5
                        ? GetRotationMatrix(angle)
                        : Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0f, 0f, -angle), new Vector3(-1f, 1f, 1f));
                }
                default:
                    return original;
            }
        }

        public FieldInfo[] GetCustomFields(bool isOverrideInstance)
        {
            FieldInfo[] fields = GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            List<FieldInfo> custom = new List<FieldInfo>();
            for (int i = 0; i < fields.Length; i++)
            {
                FieldInfo field = fields[i];
                if (field.DeclaringType == typeof(RuleTile))
                    continue;
                if (!field.IsPublic && !field.IsDefined(typeof(SerializeField), false))
                    continue;
                if (field.IsDefined(typeof(HideInInspector), false))
                    continue;
                if (isOverrideInstance && field.IsDefined(typeof(DontOverride), false))
                    continue;
                custom.Add(field);
            }
            return custom.ToArray();
        }

        public virtual bool RuleMatch(int neighbor, TileBase other)
        {
            if (other is RuleOverrideTile ot)
                other = ot.m_InstanceTile;

            switch (neighbor)
            {
                case TilingRuleOutput.Neighbor.This:
                    return other == this;
                case TilingRuleOutput.Neighbor.NotThis:
                    return other != this;
                default:
                    return true;
            }
        }

        public bool RuleMatches(TilingRule rule, Vector3Int position, ITilemap tilemap, int angle, bool mirrorX = false)
        {
            if (rule == null || rule.m_Neighbors == null || rule.m_NeighborPositions == null)
                return true;

            int minCount = Math.Min(rule.m_Neighbors.Count, rule.m_NeighborPositions.Count);
            for (int i = 0; i < minCount; i++)
            {
                int neighbor = rule.m_Neighbors[i];
                Vector3Int neighborPos = rule.m_NeighborPositions[i];
                if (mirrorX)
                    neighborPos = GetMirroredPosition(neighborPos, true, false);
                Vector3Int positionOffset = GetRotatedPosition(neighborPos, angle);
                TileBase tile = tilemap.GetTile(GetOffsetPosition(position, positionOffset));
                if (!RuleMatch(neighbor, tile))
                    return false;
            }
            return true;
        }

        public bool RuleMatches(TilingRule rule, Vector3Int position, ITilemap tilemap, bool mirrorX, bool mirrorY)
        {
            if (rule == null || rule.m_Neighbors == null || rule.m_NeighborPositions == null)
                return true;

            int minCount = Math.Min(rule.m_Neighbors.Count, rule.m_NeighborPositions.Count);
            for (int i = 0; i < minCount; i++)
            {
                int neighbor = rule.m_Neighbors[i];
                Vector3Int positionOffset = GetMirroredPosition(rule.m_NeighborPositions[i], mirrorX, mirrorY);
                TileBase tile = tilemap.GetTile(GetOffsetPosition(position, positionOffset));
                if (!RuleMatch(neighbor, tile))
                    return false;
            }
            return true;
        }

        public virtual Vector3Int GetRotatedPosition(Vector3Int position, int rotation)
        {
            switch (rotation)
            {
                case 0:
                    return position;
                case 90:
                    return new Vector3Int(position.y, -position.x, 0);
                case 180:
                    return new Vector3Int(-position.x, -position.y, 0);
                case 270:
                    return new Vector3Int(-position.y, position.x, 0);
                default:
                    return position;
            }
        }

        public virtual Vector3Int GetMirroredPosition(Vector3Int position, bool mirrorX, bool mirrorY)
        {
            if (mirrorX)
                position.x = -position.x;
            if (mirrorY)
                position.y = -position.y;
            return position;
        }

        public virtual Vector3Int GetOffsetPosition(Vector3Int position, Vector3Int offset)
        {
            return position + offset;
        }

        public virtual Vector3Int GetOffsetPositionReverse(Vector3Int position, Vector3Int offset)
        {
            return position - offset;
        }
    }
}
