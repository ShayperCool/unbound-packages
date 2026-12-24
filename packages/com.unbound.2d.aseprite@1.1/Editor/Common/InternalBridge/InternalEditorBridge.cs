#if UNITY_EDITOR
using System;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace UnityEditor.U2D.Aseprite.Common
{
    internal static class InternalEditorBridge
    {
        public static void GenerateOutline(
            Texture2D texture,
            Rect rect,
            float detail,
            byte alphaTolerance,
            bool holeDetection,
            out Vector2[][] paths)
        {
            UnityEditor.Sprites.SpriteUtility.GenerateOutline(texture, rect, detail, alphaTolerance, holeDetection, out paths);
        }

        public static void GenerateOutlineFromSprite(
            Sprite sprite,
            float detail,
            byte alphaTolerance,
            bool holeDetection,
            out Vector2[][] paths)
        {
            UnityEditor.Sprites.SpriteUtility.GenerateOutlineFromSprite(sprite, detail, alphaTolerance, holeDetection, out paths);
        }

        public static void ShowSpriteEditorWindow(UnityEngine.Object obj = null)
        {
            if (obj != null)
                Selection.activeObject = obj;
        }

        public static bool DoesHardwareSupportsFullNPOT()
        {
            return ShaderUtil.hardwareSupportsFullNPOT;
        }

        public static Texture2D CreateTemporaryDuplicate(Texture2D tex, int width, int height)
        {
            return UnityEditor.SpriteUtility.CreateTemporaryDuplicate(tex, width, height);
        }

        public static bool IsTextureFormatSquareOnly(TextureFormat format)
        {
            return format == TextureFormat.PVRTC_RGB2 ||
                   format == TextureFormat.PVRTC_RGBA2 ||
                   format == TextureFormat.PVRTC_RGB4 ||
                   format == TextureFormat.PVRTC_RGBA4;
        }

        public static bool IsImporterFormatSquareOnly(TextureImporterFormat format)
        {
            return format == TextureImporterFormat.PVRTC_RGB2 ||
                   format == TextureImporterFormat.PVRTC_RGBA2 ||
                   format == TextureImporterFormat.PVRTC_RGB4 ||
                   format == TextureImporterFormat.PVRTC_RGBA4;
        }
    }
}
#endif
