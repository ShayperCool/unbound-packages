using System;
using UnityEditor.Overlays;
using UnityEditor.ShortcutManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UIElements;

namespace UnityEditor.U2D.Common
{
    internal static class InternalEditorBridge
    {
        public class ShortcutContext : IShortcutContext
        {
            public Func<bool> isActive;
            public bool active => isActive != null ? isActive() : true;
            public object context { get; set; }

            public ShortcutContext()
            {
            }
        }

        internal class EditorLockTracker : EditorGUIUtility.EditorLockTracker
        {
            public EditorLockTracker()
            {
            }

            public bool IsLocked()
            {
                return isLocked;
            }

            public bool ShowButtonAtRect(Rect position, GUIStyle lockButtonStyle, bool disabled = false)
            {
                return ShowButton(position, lockButtonStyle, disabled);
            }
        }

        public static void RenderSortingLayerFields(SerializedProperty order, SerializedProperty layer)
        {
            SortingLayerEditorUtility.RenderSortingLayerFields(order, layer);
        }

        public static void RepaintImmediately(EditorWindow window)
        {
            if (window != null)
                window.RepaintImmediately();
        }

        public static ISpriteEditorDataProvider GetISpriteEditorDataProviderFromPath(string importedAsset)
        {
            if (string.IsNullOrEmpty(importedAsset))
                return null;
            var importer = AssetImporter.GetAtPath(importedAsset);
            if (importer == null)
                return null;
            var factory = new SpriteDataProviderFactories();
            factory.Init();
            return factory.GetSpriteEditorDataProviderFromObject(importer);
        }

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

        public static bool DoesHardwareSupportsFullNPOT()
        {
            return ShaderUtil.hardwareSupportsFullNPOT;
        }

        public static Texture2D CreateTemporaryDuplicate(Texture2D tex, int width, int height)
        {
            return UnityEditor.SpriteUtility.CreateTemporaryDuplicate(tex, width, height);
        }

        public static void ShowSpriteEditorWindow(UnityEngine.Object obj = null)
        {
            SpriteUtilityWindow.ShowSpriteEditorWindow(obj);
        }

        public static void ApplySpriteEditorWindow()
        {
            var windows = Resources.FindObjectsOfTypeAll<EditorWindow>();
            for (int i = 0; i < windows.Length; i++)
            {
                if (windows[i] is ISpriteEditor spriteEditor)
                {
                    spriteEditor.ApplyOrRevertModification(true);
                }
            }
        }

        public static void ResetSpriteEditorView(ISpriteEditor spriteEditor)
        {
            if (spriteEditor != null)
                spriteEditor.RequestRepaint();
        }

        public static void ApplyWireMaterial()
        {
            HandleUtility.ApplyWireMaterial();
        }

        public static void RegisterShortcutContext(ShortcutContext context)
        {
            if (context != null)
                ShortcutManager.RegisterContext(context);
        }

        public static void UnregisterShortcutContext(ShortcutContext context)
        {
            if (context != null)
                ShortcutManager.UnregisterContext(context);
        }

        public static void AddEditorApplicationProjectLoadedCallback(UnityAction callback)
        {
            EditorApplication.projectWasLoaded += callback;
        }

        public static void RemoveEditorApplicationProjectLoadedCallback(UnityAction callback)
        {
            EditorApplication.projectWasLoaded -= callback;
        }

        public static Rect GetEditorGUILayoutLastRect()
        {
            return EditorGUILayout.s_LastRect;
        }

        public static string GetProjectWindowActiveFolderPath()
        {
            return ProjectWindowUtil.GetActiveFolderPath();
        }

        public static GUIContent GetIconContent<T>() where T : UnityEngine.Object
        {
            return EditorGUIUtility.ObjectContent(null, typeof(T));
        }

        public static Vector2 GetOverlaySize(Overlay o)
        {
            return o != null ? o.size : Vector2.zero;
        }

        public static VisualElement SceneViewCameraViewVisualElement(SceneView sc)
        {
            return sc != null ? sc.cameraViewVisualElement : null;
        }

        public static int GetAssetCreationInstanceID_ForNonExistingAssets()
        {
            return ProjectBrowser.kAssetCreationInstanceID_ForNonExistingAssets;
        }

        public static Texture2D GetAssetPreview(int assetId, int clientId)
        {
            return AssetPreview.GetAssetPreview(assetId, clientId);
        }

        public static bool IsLoadingAssetPreview(int assetId, int clientId)
        {
            return AssetPreview.IsLoadingAssetPreview(assetId, clientId);
        }

        public static void SetAssetPreviewTextureCacheSize(int cacheSize, int clientId)
        {
            AssetPreview.SetPreviewTextureCacheSize(cacheSize, clientId);
        }

        public static void ClearAssetPreviews(int clientId)
        {
            AssetPreview.DeletePreviewTextureManagerByID(clientId);
        }

        public static bool InAnimationRecording()
        {
            return AnimationMode.InAnimationRecording();
        }

        public static bool InAnimationPlaybackMode()
        {
            return AnimationMode.InAnimationPlaybackMode();
        }

        public static bool IsAnimated(UnityEngine.Object obj, SerializedProperty property)
        {
            if (obj == null || property == null)
                return false;
            return AnimationMode.IsPropertyAnimated(obj, property.propertyPath);
        }

        public static bool IsCandidate(UnityEngine.Object obj, SerializedProperty property)
        {
            if (obj == null || property == null)
                return false;
            return AnimationMode.IsPropertyCandidate(obj, property.propertyPath);
        }

        public static string TextureImporterDefaultPlatformName()
        {
            string name = TextureImporter.defaultPlatformName;
            return string.IsNullOrEmpty(name) ? "DefaultTexturePlatform" : name;
        }
    }
}
