using UnityEngine;

namespace UnityEditor.Rendering.PostProcessing
{
    public static class Styling
    {
        public static readonly GUIStyle smallTickbox;
        public static readonly GUIStyle miniLabelButton;
        public static readonly GUIStyle headerLabel;
        public static readonly GUIStyle preLabel;
        public static readonly GUIStyle wheelThumb;
        public static readonly Vector2 wheelThumbSize;
        public static readonly GUIStyle wheelLabel;

        static readonly Color s_SplitterDark;
        static readonly Color s_SplitterLight;
        public static Color splitter => EditorGUIUtility.isProSkin ? s_SplitterDark : s_SplitterLight;

        static readonly Color s_HeaderBackgroundDark;
        static readonly Color s_HeaderBackgroundLight;
        public static Color headerBackground => EditorGUIUtility.isProSkin ? s_HeaderBackgroundDark : s_HeaderBackgroundLight;

        static readonly Texture2D s_PaneOptionsIconDark;
        static readonly Texture2D s_PaneOptionsIconLight;
        public static Texture2D paneOptionsIcon => EditorGUIUtility.isProSkin ? s_PaneOptionsIconDark : s_PaneOptionsIconLight;

        static Styling()
        {
            smallTickbox = new GUIStyle("ShurikenToggle");
            miniLabelButton = new GUIStyle(EditorStyles.miniLabel)
            {
                normal = { background = Texture2D.whiteTexture }
            };
            headerLabel = new GUIStyle(EditorStyles.miniLabel)
            {
                fontStyle = FontStyle.Bold
            };
            preLabel = new GUIStyle("ShurikenLabel");
            wheelThumb = new GUIStyle("ColorPicker2DThumb");
            wheelThumbSize = new Vector2(
                !Mathf.Approximately(wheelThumb.fixedWidth, 0f) ? wheelThumb.fixedWidth : wheelThumb.padding.horizontal,
                !Mathf.Approximately(wheelThumb.fixedHeight, 0f) ? wheelThumb.fixedHeight : wheelThumb.padding.vertical
            );
            wheelLabel = new GUIStyle(EditorStyles.miniLabel);

            s_SplitterDark = new Color(0.12f, 0.12f, 0.12f, 1.333f);
            s_SplitterLight = new Color(0.6f, 0.6f, 0.6f, 1.333f);

            s_HeaderBackgroundDark = new Color(0.1f, 0.1f, 0.1f, 0.2f);
            s_HeaderBackgroundLight = new Color(1f, 1f, 1f, 0.2f);

            s_PaneOptionsIconDark = (Texture2D)EditorGUIUtility.Load("Builtin Skins/DarkSkin/Images/pane options.png");
            s_PaneOptionsIconLight = (Texture2D)EditorGUIUtility.Load("Builtin Skins/LightSkin/Images/pane options.png");
        }
    }
}
