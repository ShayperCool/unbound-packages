// Clean-room implementation for Unbound (MIT License).
// Copyright (c) Unbound Contributors

using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.Tilemaps;

namespace UnityEditor.Tilemaps
{
    [CustomEditor(typeof(AnimatedTile))]
    [MovedFrom(true, "UnityEngine.Tilemaps", "Unity.2D.Tilemap.Extras")]
    public class AnimatedTileEditor : Editor
    {
        private AnimatedTile tile => target as AnimatedTile;

        public override void OnInspectorGUI()
        {
            if (tile == null)
                return;

            EditorGUI.BeginChangeCheck();

            int count = tile.m_AnimatedSprites != null ? tile.m_AnimatedSprites.Length : 0;
            int newCount = EditorGUILayout.DelayedIntField("Number of Animated Sprites", count);
            if (newCount < 0)
                newCount = 0;

            Sprite[] sprites = tile.m_AnimatedSprites;
            if (newCount != count)
            {
                Undo.RecordObject(tile, "Edit AnimatedTile");
                Sprite[] resized = new Sprite[newCount];
                if (sprites != null)
                {
                    int copyLen = newCount < sprites.Length ? newCount : sprites.Length;
                    for (int i = 0; i < copyLen; i++)
                        resized[i] = sprites[i];
                }
                tile.m_AnimatedSprites = resized;
                sprites = resized;
            }

            if (sprites != null)
            {
                for (int i = 0; i < sprites.Length; i++)
                {
                    Sprite nextSprite = EditorGUILayout.ObjectField(
                        "Sprite " + (i + 1),
                        sprites[i],
                        typeof(Sprite),
                        false) as Sprite;
                    if (nextSprite != sprites[i])
                    {
                        Undo.RecordObject(tile, "Edit AnimatedTile");
                        sprites[i] = nextSprite;
                    }
                }
            }

            float minSpeed = EditorGUILayout.FloatField("Minimum Speed", tile.m_MinSpeed);
            float maxSpeed = EditorGUILayout.FloatField("Maximum Speed", tile.m_MaxSpeed);
            if (minSpeed < 0f) minSpeed = 0f;
            if (maxSpeed < minSpeed) maxSpeed = minSpeed;

            float startTime = EditorGUILayout.FloatField("Start Time", tile.m_AnimationStartTime);
            int startFrame = EditorGUILayout.IntField("Start Frame", tile.m_AnimationStartFrame);
            Tile.ColliderType colliderType = (Tile.ColliderType)EditorGUILayout.EnumPopup("Collider Type", tile.m_TileColliderType);
            TileAnimationFlags animFlags = (TileAnimationFlags)EditorGUILayout.EnumFlagsField("Flags", tile.m_TileAnimationFlags);

            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(tile, "Edit AnimatedTile");
                tile.m_MinSpeed = minSpeed;
                tile.m_MaxSpeed = maxSpeed;
                tile.m_AnimationStartTime = startTime;
                tile.m_AnimationStartFrame = startFrame;
                tile.m_TileColliderType = colliderType;
                tile.m_TileAnimationFlags = animFlags;
                EditorUtility.SetDirty(tile);
            }
        }
    }
}
