// Clean-room implementation for Unbound (MIT License).
// Copyright (c) Unbound Contributors

using System;
using System.Collections.Generic;
using UnityEditor.Tilemaps;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace UnityEditor
{
    [CustomEditor(typeof(RuleOverrideTile))]
    public class RuleOverrideTileEditor : Editor
    {
        public static float k_SpriteElementHeight = 48f;
        public static float k_GameObjectElementHeight = 16f;
        public static float k_PaddingBetweenRules = 4f;

        public List<KeyValuePair<Sprite, Sprite>> m_Sprites = new List<KeyValuePair<Sprite, Sprite>>();
        public List<KeyValuePair<GameObject, GameObject>> m_GameObjects = new List<KeyValuePair<GameObject, GameObject>>();

        private ReorderableList m_SpriteList;
        private ReorderableList m_GameObjectList;
        private RuleTileEditor m_RuleTileEditor;
        private int m_ValidSpriteCount;
        private int m_ValidGameObjectCount;

        public RuleOverrideTile overrideTile => target as RuleOverrideTile;

        public RuleTileEditor ruleTileEditor
        {
            get
            {
                if (overrideTile == null || overrideTile.m_InstanceTile == null)
                    return null;

                if (m_RuleTileEditor == null || m_RuleTileEditor.target != overrideTile.m_InstanceTile)
                {
                    if (m_RuleTileEditor != null)
                        DestroyImmediate(m_RuleTileEditor);
                    m_RuleTileEditor = CreateEditor(overrideTile.m_InstanceTile) as RuleTileEditor;
                }
                return m_RuleTileEditor;
            }
        }

        public virtual void OnEnable()
        {
            if (overrideTile == null)
                return;

            overrideTile.GetOverrides(m_Sprites, ref m_ValidSpriteCount);
            overrideTile.GetOverrides(m_GameObjects, ref m_ValidGameObjectCount);

            m_SpriteList = new ReorderableList(m_Sprites, typeof(KeyValuePair<Sprite, Sprite>), false, true, false, false)
            {
                drawHeaderCallback = DrawSpriteListHeader,
                drawElementCallback = DrawSpriteElement,
                elementHeightCallback = GetSpriteElementHeight
            };

            m_GameObjectList = new ReorderableList(m_GameObjects, typeof(KeyValuePair<GameObject, GameObject>), false, true, false, false)
            {
                drawHeaderCallback = DrawGameObjectListHeader,
                drawElementCallback = DrawGameObjectElement,
                elementHeightCallback = GetGameObjectElementHeight
            };
        }

        public virtual void OnDisable()
        {
            if (m_RuleTileEditor != null)
            {
                DestroyImmediate(m_RuleTileEditor);
                m_RuleTileEditor = null;
            }
        }

        public override void OnInspectorGUI()
        {
            if (overrideTile == null)
                return;

            DrawTileField();
            DrawCustomFields();

            overrideTile.GetOverrides(m_Sprites, ref m_ValidSpriteCount);
            overrideTile.GetOverrides(m_GameObjects, ref m_ValidGameObjectCount);

            EditorGUI.BeginChangeCheck();
            if (m_SpriteList != null)
                m_SpriteList.DoLayoutList();
            if (m_GameObjectList != null)
                m_GameObjectList.DoLayoutList();

            if (GUILayout.Button("Populate From Sprite Sheet"))
            {
                PopulateRuleOverideTileWizard.CreateWizard(overrideTile);
            }

            if (EditorGUI.EndChangeCheck())
            {
                overrideTile.ApplyOverrides(m_Sprites);
                overrideTile.ApplyOverrides(m_GameObjects);
                SaveTile();
            }
        }

        internal void EnsureInstanceTile()
        {
            if (overrideTile == null)
                return;

            if (overrideTile.m_Tile == null)
            {
                if (overrideTile.m_InstanceTile != null)
                {
                    if (m_RuleTileEditor != null && m_RuleTileEditor.target == overrideTile.m_InstanceTile)
                    {
                        DestroyImmediate(m_RuleTileEditor);
                        m_RuleTileEditor = null;
                    }
                    DestroyImmediate(overrideTile.m_InstanceTile, true);
                    overrideTile.m_InstanceTile = null;
                }
                return;
            }

            Type expectedType = overrideTile.m_Tile.GetType();
            if (overrideTile.m_InstanceTile != null && overrideTile.m_InstanceTile.GetType() != expectedType)
            {
                if (m_RuleTileEditor != null && m_RuleTileEditor.target == overrideTile.m_InstanceTile)
                {
                    DestroyImmediate(m_RuleTileEditor);
                    m_RuleTileEditor = null;
                }
                DestroyImmediate(overrideTile.m_InstanceTile, true);
                overrideTile.m_InstanceTile = null;
            }

            if (overrideTile.m_InstanceTile == null)
            {
                RuleTile instance = CreateInstance(expectedType) as RuleTile;
                if (instance != null)
                {
                    instance.hideFlags = HideFlags.NotEditable;
                    instance.name = overrideTile.m_Tile.name + " (Override)";
                    if (AssetDatabase.Contains(overrideTile))
                        AssetDatabase.AddObjectToAsset(instance, overrideTile);
                    overrideTile.m_InstanceTile = instance;
                }
            }
        }

        public void DrawTileField()
        {
            if (overrideTile == null)
                return;

            EditorGUI.BeginChangeCheck();
            RuleTile newTile = EditorGUILayout.ObjectField("Tile", overrideTile.m_Tile, typeof(RuleTile), false) as RuleTile;
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(overrideTile, "Change Base RuleTile");
                overrideTile.m_Tile = newTile;
                EnsureInstanceTile();
                SaveTile();
            }
        }

        public void DrawCustomFields()
        {
            if (ruleTileEditor != null)
                ruleTileEditor.DrawCustomFields(true);
        }

        public void DrawSpriteListHeader(Rect rect)
        {
            float half = rect.width * 0.5f;
            GUI.Label(new Rect(rect.xMin, rect.yMin, half, rect.height), "Original");
            GUI.Label(new Rect(rect.xMin + half, rect.yMin, half, rect.height), "Override");
        }

        public void DrawSpriteElement(Rect rect, int index, bool active, bool focused)
        {
            if (index < 0 || index >= m_Sprites.Count)
                return;

            KeyValuePair<Sprite, Sprite> pair = m_Sprites[index];
            float half = rect.width * 0.5f;
            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUI.ObjectField(new Rect(rect.xMin, rect.yMin + 2f, half - 4f, k_SpriteElementHeight), pair.Key, typeof(Sprite), false);
            }
            Sprite updated = EditorGUI.ObjectField(new Rect(rect.xMin + half, rect.yMin + 2f, half, k_SpriteElementHeight), pair.Value, typeof(Sprite), false) as Sprite;
            if (updated != pair.Value)
                m_Sprites[index] = new KeyValuePair<Sprite, Sprite>(pair.Key, updated);
        }

        public float GetSpriteElementHeight(int index)
        {
            return k_SpriteElementHeight + k_PaddingBetweenRules;
        }

        public void DrawGameObjectListHeader(Rect rect)
        {
            float half = rect.width * 0.5f;
            GUI.Label(new Rect(rect.xMin, rect.yMin, half, rect.height), "Original GameObject");
            GUI.Label(new Rect(rect.xMin + half, rect.yMin, half, rect.height), "Override GameObject");
        }

        public void DrawGameObjectElement(Rect rect, int index, bool active, bool focused)
        {
            if (index < 0 || index >= m_GameObjects.Count)
                return;

            KeyValuePair<GameObject, GameObject> pair = m_GameObjects[index];
            float half = rect.width * 0.5f;
            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUI.ObjectField(new Rect(rect.xMin, rect.yMin + 1f, half - 4f, k_GameObjectElementHeight), pair.Key, typeof(GameObject), false);
            }
            GameObject updated = EditorGUI.ObjectField(new Rect(rect.xMin + half, rect.yMin + 1f, half, k_GameObjectElementHeight), pair.Value, typeof(GameObject), false) as GameObject;
            if (updated != pair.Value)
                m_GameObjects[index] = new KeyValuePair<GameObject, GameObject>(pair.Key, updated);
        }

        public float GetGameObjectElementHeight(int index)
        {
            return k_GameObjectElementHeight + k_PaddingBetweenRules;
        }

        public void SaveTile()
        {
            if (overrideTile == null)
                return;

            EditorUtility.SetDirty(overrideTile);
            overrideTile.Override();
        }

        public override bool HasPreviewGUI()
        {
            return ruleTileEditor != null && ruleTileEditor.HasPreviewGUI();
        }

        public override void OnPreviewGUI(Rect rect, GUIStyle background)
        {
            if (ruleTileEditor != null)
                ruleTileEditor.OnPreviewGUI(rect, background);
        }

        public override void OnPreviewSettings()
        {
            if (ruleTileEditor != null)
                ruleTileEditor.OnPreviewSettings();
        }

        public override Texture2D RenderStaticPreview(string assetPath, UnityEngine.Object[] subAssets, int width, int height)
        {
            if (ruleTileEditor != null)
                return ruleTileEditor.RenderStaticPreview(assetPath, subAssets, width, height);
            return base.RenderStaticPreview(assetPath, subAssets, width, height);
        }
    }
}
