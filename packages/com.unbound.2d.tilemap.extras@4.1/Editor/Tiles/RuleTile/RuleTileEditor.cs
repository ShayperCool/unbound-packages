// Clean-room implementation for Unbound (MIT License).
// Copyright (c) Unbound Contributors

using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace UnityEditor
{
    [CustomEditor(typeof(RuleTile), true)]
    [CanEditMultipleObjects]
    public class RuleTileEditor : Editor
    {
        public const float k_DefaultElementHeight = 48f;
        public const float k_LabelWidth = 80f;
        public const float k_PaddingBetweenRules = 8f;
        public const float k_SingleLineHeight = 18f;

        [Serializable]
        internal class RuleTileRuleWrapper
        {
            [SerializeField]
            public List<RuleTile.TilingRule> rules;
        }

        public bool extendNeighbor;
        public Grid m_PreviewGrid;
        public List<Tilemap> m_PreviewTilemaps;
        public List<TilemapRenderer> m_PreviewTilemapRenderers;
        public PreviewRenderUtility m_PreviewUtility;

        protected ReorderableList m_ReorderableList;

        private static Texture2D[] s_Arrows;
        private static Texture2D[] s_AutoTransforms;
        private static readonly Dictionary<Type, int[]> s_NeighborConstantsCache = new Dictionary<Type, int[]>();

        private static int[] GetNeighborConstants(Type neighborType)
        {
            if (neighborType == null)
                neighborType = typeof(RuleTile.TilingRuleOutput.Neighbor);

            if (s_NeighborConstantsCache.TryGetValue(neighborType, out int[] cached))
                return cached;

            List<int> values = new List<int> { 0 };
            FieldInfo[] fields = neighborType.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);
            for (int i = 0; i < fields.Length; i++)
            {
                FieldInfo f = fields[i];
                if (f.IsLiteral && !f.IsInitOnly && f.FieldType == typeof(int))
                {
                    int v = (int)f.GetRawConstantValue();
                    if (!values.Contains(v))
                        values.Add(v);
                }
            }
            values.Sort();
            int[] arr = values.ToArray();
            s_NeighborConstantsCache[neighborType] = arr;
            return arr;
        }

        public RuleTile tile => target as RuleTile;

        public static Texture2D[] arrows
        {
            get
            {
                if (s_Arrows == null || s_Arrows.Length < 10 || s_Arrows[0] == null)
                {
                    s_Arrows = new Texture2D[10];
                    for (int i = 0; i < s_Arrows.Length; i++)
                    {
                        s_Arrows[i] = CreateProceduralIcon(16, 16, i == 4 ? new Color(0.85f, 0.25f, 0.25f, 1f) : new Color(0.25f, 0.75f, 0.35f, 1f), i);
                    }
                }
                return s_Arrows;
            }
        }

        public static Texture2D[] autoTransforms
        {
            get
            {
                if (s_AutoTransforms == null || s_AutoTransforms.Length < 5 || s_AutoTransforms[0] == null)
                {
                    s_AutoTransforms = new Texture2D[5];
                    for (int i = 0; i < s_AutoTransforms.Length; i++)
                    {
                        s_AutoTransforms[i] = CreateProceduralIcon(16, 16, new Color(0.25f, 0.55f, 0.9f, 1f), i + 10);
                    }
                }
                return s_AutoTransforms;
            }
        }

        private static Texture2D CreateProceduralIcon(int width, int height, Color tint, int variant)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.HideAndDontSave;
            Color[] pixels = new Color[width * height];
            Color clear = new Color(0f, 0f, 0f, 0f);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    bool border = x == 2 || x == width - 3 || y == 2 || y == height - 3;
                    bool center = Math.Abs(x - width / 2) <= 2 && Math.Abs(y - height / 2) <= 2;
                    pixels[y * width + x] = (border || (center && (variant % 2 == 0))) ? tint : clear;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        public static Texture2D Base64ToTexture(string base64)
        {
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.HideAndDontSave;
            if (!string.IsNullOrEmpty(base64))
            {
                byte[] bytes = Convert.FromBase64String(base64);
                tex.LoadImage(bytes);
            }
            return tex;
        }

        public virtual void OnEnable()
        {
            if (tile == null)
                return;

            if (tile.m_TilingRules == null)
                tile.m_TilingRules = new List<RuleTile.TilingRule>();

            m_ReorderableList = new ReorderableList(tile.m_TilingRules, typeof(RuleTile.TilingRule), true, true, true, true)
            {
                drawHeaderCallback = OnDrawHeader,
                drawElementCallback = OnDrawElement,
                elementHeightCallback = GetElementHeightByIndex,
                onChangedCallback = ListUpdated,
                onAddCallback = OnAddElement
            };
        }

        public virtual void OnDisable()
        {
            DestroyPreview();
        }

        private void OnAddElement(ReorderableList list)
        {
            if (tile == null)
                return;

            Undo.RecordObject(tile, "Add Rule");
            int nextId = 0;
            for (int i = 0; i < tile.m_TilingRules.Count; i++)
            {
                if (tile.m_TilingRules[i] != null && tile.m_TilingRules[i].m_Id >= nextId)
                    nextId = tile.m_TilingRules[i].m_Id + 1;
            }
            RuleTile.TilingRule rule = new RuleTile.TilingRule { m_Id = nextId };
            tile.m_TilingRules.Add(rule);
            SaveTile();
        }

        private float GetElementHeightByIndex(int index)
        {
            if (tile == null || tile.m_TilingRules == null || index < 0 || index >= tile.m_TilingRules.Count)
                return k_DefaultElementHeight;
            return GetElementHeight(tile.m_TilingRules[index]);
        }

        public override void OnInspectorGUI()
        {
            if (tile == null)
                return;

            EditorGUI.BeginChangeCheck();
            tile.m_DefaultSprite = EditorGUILayout.ObjectField("Default Sprite", tile.m_DefaultSprite, typeof(Sprite), false) as Sprite;
            tile.m_DefaultGameObject = EditorGUILayout.ObjectField("Default GameObject", tile.m_DefaultGameObject, typeof(GameObject), false) as GameObject;
            tile.m_DefaultColliderType = (Tile.ColliderType)EditorGUILayout.EnumPopup("Default Collider", tile.m_DefaultColliderType);

            DrawCustomFields(false);

            extendNeighbor = EditorGUILayout.Toggle("Extend Neighbor", extendNeighbor);

            if (m_ReorderableList != null)
                m_ReorderableList.DoLayoutList();

            if (EditorGUI.EndChangeCheck())
                SaveTile();
        }

        public void DrawCustomFields(bool isOverrideInstance)
        {
            if (tile == null)
                return;

            FieldInfo[] customFields = tile.GetCustomFields(isOverrideInstance);
            if (customFields.Length == 0)
                return;

            serializedObject.Update();
            for (int i = 0; i < customFields.Length; i++)
            {
                SerializedProperty prop = serializedObject.FindProperty(customFields[i].Name);
                if (prop != null)
                    EditorGUILayout.PropertyField(prop, true);
            }
            serializedObject.ApplyModifiedProperties();
        }

        public void OnDrawHeader(Rect rect)
        {
            GUI.Label(rect, "Tiling Rules");
        }

        protected virtual void OnDrawElement(Rect rect, int index, bool isactive, bool isfocused)
        {
            if (tile == null || tile.m_TilingRules == null || index < 0 || index >= tile.m_TilingRules.Count)
                return;

            RuleTile.TilingRule rule = tile.m_TilingRules[index];
            if (rule == null)
                return;

            float yPos = rect.yMin + 2f;
            float height = rect.height - k_PaddingBetweenRules;
            BoundsInt bounds = GetRuleGUIBounds(rule.GetBounds(), rule);
            Vector2 matrixSize = GetMatrixSize(bounds);

            float inspectorWidth = Math.Max(0f, rect.width - matrixSize.x - k_DefaultElementHeight - 20f);
            Rect inspectorRect = new Rect(rect.xMin, yPos, inspectorWidth, height);
            Rect matrixRect = new Rect(inspectorRect.xMax + 4f, yPos, matrixSize.x, matrixSize.y);
            Rect spriteRect = new Rect(rect.xMax - k_DefaultElementHeight - 4f, yPos, k_DefaultElementHeight, k_DefaultElementHeight);

            RuleInspectorOnGUI(inspectorRect, rule);
            RuleMatrixOnGUI(tile, matrixRect, bounds, rule);
            SpriteOnGUI(spriteRect, rule);
        }

        public float GetElementHeight(RuleTile.TilingRule rule)
        {
            float height = GetElementHeight((RuleTile.TilingRuleOutput)rule);
            if (rule != null)
            {
                BoundsInt bounds = GetRuleGUIBounds(rule.GetBounds(), rule);
                Vector2 matrixSize = GetMatrixSize(bounds);
                height = Math.Max(height, matrixSize.y + k_PaddingBetweenRules);
            }
            return height;
        }

        public float GetElementHeight(RuleTile.TilingRuleOutput rule)
        {
            float height = k_DefaultElementHeight + k_PaddingBetweenRules;
            if (rule == null)
                return height;

            switch (rule.m_Output)
            {
                case RuleTile.TilingRuleOutput.OutputSprite.Animation:
                    height = Math.Max(height, k_SingleLineHeight * 5f + k_PaddingBetweenRules);
                    break;
                case RuleTile.TilingRuleOutput.OutputSprite.Random:
                    height = Math.Max(height, k_SingleLineHeight * 5f + k_PaddingBetweenRules);
                    break;
                default:
                    height = Math.Max(height, k_SingleLineHeight * 3f + k_PaddingBetweenRules);
                    break;
            }
            return height;
        }

        public void RuleInspectorOnGUI(Rect rect, RuleTile.TilingRuleOutput tilingRule)
        {
            if (tilingRule == null)
                return;

            float y = rect.yMin;
            Rect row = new Rect(rect.xMin, y, rect.width, k_SingleLineHeight);
            tilingRule.m_GameObject = EditorGUI.ObjectField(row, "GameObject", tilingRule.m_GameObject, typeof(GameObject), false) as GameObject;
            row.y += k_SingleLineHeight;
            tilingRule.m_ColliderType = (Tile.ColliderType)EditorGUI.EnumPopup(row, "Collider", tilingRule.m_ColliderType);
            row.y += k_SingleLineHeight;
            tilingRule.m_Output = (RuleTile.TilingRuleOutput.OutputSprite)EditorGUI.EnumPopup(row, "Output", tilingRule.m_Output);

            if (tilingRule.m_Output == RuleTile.TilingRuleOutput.OutputSprite.Animation)
            {
                row.y += k_SingleLineHeight;
                tilingRule.m_MinAnimationSpeed = EditorGUI.FloatField(row, "Min Speed", tilingRule.m_MinAnimationSpeed);
                row.y += k_SingleLineHeight;
                tilingRule.m_MaxAnimationSpeed = EditorGUI.FloatField(row, "Max Speed", tilingRule.m_MaxAnimationSpeed);
            }
            else if (tilingRule.m_Output == RuleTile.TilingRuleOutput.OutputSprite.Random)
            {
                row.y += k_SingleLineHeight;
                tilingRule.m_PerlinScale = EditorGUI.FloatField(row, "Noise", tilingRule.m_PerlinScale);
                row.y += k_SingleLineHeight;
                tilingRule.m_RandomTransform = (RuleTile.TilingRuleOutput.Transform)EditorGUI.EnumPopup(row, "Shuffle", tilingRule.m_RandomTransform);
            }
        }

        public virtual void SpriteOnGUI(Rect rect, RuleTile.TilingRuleOutput tilingRule)
        {
            if (tilingRule == null)
                return;

            if (tilingRule.m_Sprites == null || tilingRule.m_Sprites.Length == 0)
                tilingRule.m_Sprites = new Sprite[1];

            tilingRule.m_Sprites[0] = EditorGUI.ObjectField(rect, tilingRule.m_Sprites[0], typeof(Sprite), false) as Sprite;
        }

        public virtual BoundsInt GetRuleGUIBounds(BoundsInt bounds, RuleTile.TilingRule rule)
        {
            int expand = extendNeighbor ? 1 : 0;
            int minX = Math.Min(bounds.xMin, -1) - expand;
            int minY = Math.Min(bounds.yMin, -1) - expand;
            int maxX = Math.Max(bounds.xMax, 2) + expand;
            int maxY = Math.Max(bounds.yMax, 2) + expand;
            return new BoundsInt(minX, minY, 0, maxX - minX, maxY - minY, 1);
        }

        public virtual Vector2 GetMatrixSize(BoundsInt bounds)
        {
            return new Vector2(bounds.size.x * k_SingleLineHeight, bounds.size.y * k_SingleLineHeight);
        }

        public virtual void RuleMatrixOnGUI(RuleTile tile, Rect rect, BoundsInt bounds, RuleTile.TilingRule tilingRule)
        {
            if (tilingRule == null)
                return;

            Dictionary<Vector3Int, int> neighbors = tilingRule.GetNeighbors();
            float cellW = rect.width / Math.Max(1, bounds.size.x);
            float cellH = rect.height / Math.Max(1, bounds.size.y);

            for (int y = bounds.yMin; y < bounds.yMax; y++)
            {
                for (int x = bounds.xMin; x < bounds.xMax; x++)
                {
                    Vector3Int pos = new Vector3Int(x, y, 0);
                    Rect cellRect = new Rect(
                        rect.xMin + (x - bounds.xMin) * cellW,
                        rect.yMin + (bounds.yMax - 1 - y) * cellH,
                        cellW,
                        cellH);

                    RuleMatrixIconOnGUI(tilingRule, neighbors, pos, cellRect);
                }
            }
        }

        public void RuleMatrixIconOnGUI(RuleTile.TilingRule tilingRule, Dictionary<Vector3Int, int> neighbors, Vector3Int position, Rect rect)
        {
            if (position == Vector3Int.zero)
            {
                RuleTransformOnGUI(rect, tilingRule.m_RuleTransform);
                RuleTransformUpdate(rect, tilingRule);
            }
            else
            {
                if (neighbors != null && neighbors.TryGetValue(position, out int neighbor))
                {
                    RuleOnGUI(rect, position, neighbor);
                    RuleTooltipOnGUI(rect, neighbor);
                }
                RuleNeighborUpdate(rect, tilingRule, neighbors, position);
            }
        }

        public virtual void RuleOnGUI(Rect rect, Vector3Int position, int neighbor)
        {
            if (neighbor == RuleTile.TilingRuleOutput.Neighbor.This)
            {
                int idx = GetArrowIndex(position);
                if (idx >= 0 && idx < arrows.Length && arrows[idx] != null)
                    GUI.DrawTexture(rect, arrows[idx]);
            }
            else if (neighbor == RuleTile.TilingRuleOutput.Neighbor.NotThis)
            {
                if (arrows.Length > 4 && arrows[4] != null)
                    GUI.DrawTexture(rect, arrows[4]);
            }
        }

        public virtual void RuleTransformOnGUI(Rect rect, RuleTile.TilingRuleOutput.Transform ruleTransform)
        {
            int idx = (int)ruleTransform - 1;
            if (idx >= 0 && idx < autoTransforms.Length && autoTransforms[idx] != null)
                GUI.DrawTexture(rect, autoTransforms[idx]);
        }

        public void RuleTooltipOnGUI(Rect rect, int neighbor)
        {
            string label = neighbor == RuleTile.TilingRuleOutput.Neighbor.This
                ? "This"
                : neighbor == RuleTile.TilingRuleOutput.Neighbor.NotThis
                    ? "NotThis"
                    : neighbor.ToString();
            GUI.Label(rect, new GUIContent(string.Empty, label));
        }

        public virtual bool ContainsMousePosition(Rect rect)
        {
            Event e = Event.current;
            return e != null && rect.Contains(e.mousePosition);
        }

        public static int GetMouseChange()
        {
            Event e = Event.current;
            if (e != null && e.type == EventType.MouseDown)
            {
                if (e.button == 0)
                    return 1;
                if (e.button == 1)
                    return -1;
            }
            return 0;
        }

        public void RuleNeighborUpdate(Rect rect, RuleTile.TilingRule tilingRule, Dictionary<Vector3Int, int> neighbors, Vector3Int position)
        {
            if (tilingRule == null || neighbors == null || !ContainsMousePosition(rect))
                return;

            int change = GetMouseChange();
            if (change == 0)
                return;

            int[] allowed = GetNeighborConstants(tile != null ? tile.m_NeighborType : typeof(RuleTile.TilingRuleOutput.Neighbor));
            neighbors.TryGetValue(position, out int current);
            int curIdx = Array.IndexOf(allowed, current);
            if (curIdx < 0)
                curIdx = 0;
            int nextIdx = (curIdx + change + allowed.Length) % allowed.Length;
            int next = allowed[nextIdx];

            if (next == 0)
                neighbors.Remove(position);
            else
                neighbors[position] = next;

            tilingRule.ApplyNeighbors(neighbors);
            Event.current.Use();
            SaveTile();
        }

        public void RuleTransformUpdate(Rect rect, RuleTile.TilingRule tilingRule)
        {
            if (tilingRule == null || !ContainsMousePosition(rect))
                return;

            int change = GetMouseChange();
            if (change == 0)
                return;

            int count = Enum.GetValues(typeof(RuleTile.TilingRuleOutput.Transform)).Length;
            int next = ((int)tilingRule.m_RuleTransform + change + count) % count;
            tilingRule.m_RuleTransform = (RuleTile.TilingRuleOutput.Transform)next;
            Event.current.Use();
            SaveTile();
        }

        public virtual int GetArrowIndex(Vector3Int position)
        {
            if (position == Vector3Int.zero)
                return -1;

            int dx = Math.Sign(position.x);
            int dy = Math.Sign(position.y);
            return (1 - dy) * 3 + (dx + 1);
        }

        public void ListUpdated(ReorderableList list)
        {
            SaveTile();
        }

        public void SaveTile()
        {
            if (tile == null)
                return;

            EditorUtility.SetDirty(tile);
            tile.UpdateNeighborPositions();
            UpdateAffectedOverrideTiles(tile);
        }

        public static List<RuleOverrideTile> FindAffectedOverrideTiles(RuleTile target)
        {
            List<RuleOverrideTile> results = new List<RuleOverrideTile>();
            if (target == null)
                return results;

            string[] guids = AssetDatabase.FindAssets("t:RuleOverrideTile");
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                RuleOverrideTile ov = AssetDatabase.LoadAssetAtPath<RuleOverrideTile>(path);
                if (ov != null && ov.m_Tile == target)
                    results.Add(ov);
            }
            return results;
        }

        public static void UpdateAffectedOverrideTiles(RuleTile target)
        {
            List<RuleOverrideTile> affected = FindAffectedOverrideTiles(target);
            for (int i = 0; i < affected.Count; i++)
                affected[i].Override();
        }

        [MenuItem("CONTEXT/RuleTile/Copy All Rules")]
        public static void CopyAllRules(MenuCommand item)
        {
            RuleTile source = item.context as RuleTile;
            if (source == null)
                return;

            RuleTileRuleWrapper wrapper = new RuleTileRuleWrapper { rules = source.m_TilingRules };
            EditorGUIUtility.systemCopyBuffer = JsonUtility.ToJson(wrapper);
        }

        [MenuItem("CONTEXT/RuleTile/Paste Rules")]
        public static void PasteRules(MenuCommand item)
        {
            RuleTile dest = item.context as RuleTile;
            if (dest == null || string.IsNullOrEmpty(EditorGUIUtility.systemCopyBuffer))
                return;

            RuleTileRuleWrapper wrapper;
            try
            {
                wrapper = JsonUtility.FromJson<RuleTileRuleWrapper>(EditorGUIUtility.systemCopyBuffer);
            }
            catch (ArgumentException)
            {
                return;
            }

            if (wrapper == null || wrapper.rules == null)
                return;

            Undo.RecordObject(dest, "Paste Rules");
            int nextId = 0;
            for (int i = 0; i < dest.m_TilingRules.Count; i++)
            {
                if (dest.m_TilingRules[i] != null && dest.m_TilingRules[i].m_Id >= nextId)
                    nextId = dest.m_TilingRules[i].m_Id + 1;
            }

            for (int i = 0; i < wrapper.rules.Count; i++)
            {
                if (wrapper.rules[i] != null)
                {
                    RuleTile.TilingRule cloned = wrapper.rules[i].Clone();
                    cloned.m_Id = nextId++;
                    dest.m_TilingRules.Add(cloned);
                }
            }
            EditorUtility.SetDirty(dest);
            dest.UpdateNeighborPositions();
        }

        protected virtual void CreatePreview()
        {
            if (m_PreviewUtility == null)
                m_PreviewUtility = new PreviewRenderUtility(true);

            if (m_PreviewGrid == null)
            {
                GameObject gridGo = new GameObject("RuleTilePreviewGrid");
                gridGo.hideFlags = HideFlags.HideAndDontSave;
                m_PreviewGrid = gridGo.AddComponent<Grid>();
                m_PreviewTilemaps = new List<Tilemap>();
                m_PreviewTilemapRenderers = new List<TilemapRenderer>();

                GameObject tmGo = new GameObject("RuleTilePreviewTilemap");
                tmGo.hideFlags = HideFlags.HideAndDontSave;
                tmGo.transform.SetParent(gridGo.transform, false);
                m_PreviewTilemaps.Add(tmGo.AddComponent<Tilemap>());
                m_PreviewTilemapRenderers.Add(tmGo.AddComponent<TilemapRenderer>());
            }
        }

        protected virtual void DestroyPreview()
        {
            if (m_PreviewGrid != null)
            {
                DestroyImmediate(m_PreviewGrid.gameObject);
                m_PreviewGrid = null;
            }
            m_PreviewTilemaps = null;
            m_PreviewTilemapRenderers = null;

            if (m_PreviewUtility != null)
            {
                m_PreviewUtility.Cleanup();
                m_PreviewUtility = null;
            }
        }

        public override bool HasPreviewGUI()
        {
            return true;
        }

        public override void OnPreviewGUI(Rect rect, GUIStyle background)
        {
            if (Event.current == null || Event.current.type != EventType.Repaint)
                return;

            if (tile != null && tile.m_DefaultSprite != null)
            {
                Texture2D preview = AssetPreview.GetAssetPreview(tile.m_DefaultSprite);
                if (preview != null)
                    GUI.DrawTexture(rect, preview, ScaleMode.ScaleToFit);
            }
        }

        public override Texture2D RenderStaticPreview(string assetPath, UnityEngine.Object[] subAssets, int width, int height)
        {
            if (tile != null && tile.m_DefaultSprite != null)
            {
                Texture2D preview = AssetPreview.GetAssetPreview(tile.m_DefaultSprite);
                if (preview != null)
                {
                    Texture2D copy = new Texture2D(width, height, TextureFormat.RGBA32, false);
                    EditorUtility.CopySerialized(preview, copy);
                    return copy;
                }
            }
            return base.RenderStaticPreview(assetPath, subAssets, width, height);
        }
    }
}
