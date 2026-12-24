using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.PostProcessing;

namespace UnityEditor.Rendering.PostProcessing
{
    public static class EditorUtilities
    {
        static readonly Dictionary<string, GUIContent> s_GUIContentCache = new Dictionary<string, GUIContent>();
        static readonly Dictionary<Type, AttributeDecorator> s_AttributeDecorators = new Dictionary<Type, AttributeDecorator>();
        static bool s_DecoratorsLoaded;

        public static bool isTargetingAndroid => EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android;

        public static bool isTargetingMobiles
        {
            get
            {
                var t = EditorUserBuildSettings.activeBuildTarget;
                return t == BuildTarget.Android || t == BuildTarget.iOS;
            }
        }

        public static bool isTargetingConsoles
        {
            get
            {
                var t = EditorUserBuildSettings.activeBuildTarget;
                return t == BuildTarget.PS4 || t == BuildTarget.PS5 || t == BuildTarget.XboxOne || t == BuildTarget.Switch;
            }
        }

        public static bool isTargetingConsolesOrMobiles => isTargetingConsoles || isTargetingMobiles;

        public static bool isTargetingWebGL => EditorUserBuildSettings.activeBuildTarget == BuildTarget.WebGL;

        public static bool isTargetingOpenGLES
        {
            get
            {
                var apis = PlayerSettings.GetGraphicsAPIs(EditorUserBuildSettings.activeBuildTarget);
                if (apis == null)
                    return false;
                for (int i = 0; i < apis.Length; i++)
                {
                    if (apis[i] == GraphicsDeviceType.OpenGLES3)
                        return true;
                }
                return false;
            }
        }

        public static GUIContent GetContent(string textAndTooltip)
        {
            if (string.IsNullOrEmpty(textAndTooltip))
                return GUIContent.none;

            if (!s_GUIContentCache.TryGetValue(textAndTooltip, out var content))
            {
                string[] parts = textAndTooltip.Split('|');
                content = new GUIContent(parts[0]);
                if (parts.Length > 1 && !string.IsNullOrEmpty(parts[1]))
                    content.tooltip = parts[1];
                s_GUIContentCache.Add(textAndTooltip, content);
            }
            return content;
        }

        public static void DrawFixMeBox(string text, Action action)
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
            EditorGUILayout.LabelField(text, EditorStyles.wordWrappedMiniLabel);
            if (GUILayout.Button("Fix", GUILayout.Width(60f)))
                action?.Invoke();
            EditorGUILayout.EndHorizontal();
        }

        public static void DrawSplitter()
        {
            var rect = GUILayoutUtility.GetRect(1f, 1f);
            rect.xMin = 0f;
            rect.width += 4f;
            if (Event.current != null && Event.current.type == EventType.Repaint)
                EditorGUI.DrawRect(rect, Styling.splitter);
        }

        public static void DrawHeaderLabel(string title)
        {
            EditorGUILayout.LabelField(title, Styling.headerLabel);
        }

        public static void DrawOverrideCheckbox(Rect rect, SerializedProperty property)
        {
            if (property != null)
                property.boolValue = GUI.Toggle(rect, property.boolValue, GUIContent.none, Styling.smallTickbox);
        }

        internal static AttributeDecorator GetDecorator(Type attributeType)
        {
            if (!s_DecoratorsLoaded)
            {
                s_DecoratorsLoaded = true;
                foreach (var type in RuntimeUtilities.GetAllTypesDerivedFrom<AttributeDecorator>())
                {
                    if (type.IsAbstract)
                        continue;
                    var attr = type.GetAttribute<DecoratorAttribute>();
                    if (attr != null)
                        s_AttributeDecorators[attr.attributeType] = (AttributeDecorator)Activator.CreateInstance(type);
                }
            }

            s_AttributeDecorators.TryGetValue(attributeType, out var decorator);
            return decorator;
        }
    }
}
