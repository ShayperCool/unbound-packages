using UnityEngine;

namespace UnityEditor.U2D.Common
{
    internal class SettingsWindowUtils
    {
        public class GUIScope : GUI.Scope
        {
            private const float k_DefaultLabelWidth = 250f;
            private const float k_DefaultMargin = 10f;
            private readonly float m_PreviousLabelWidth;

            public GUIScope()
                : this(0f)
            {
            }

            public GUIScope(float layoutMaxWidth)
            {
                m_PreviousLabelWidth = EditorGUIUtility.labelWidth;
                EditorGUIUtility.labelWidth = k_DefaultLabelWidth;

                GUILayout.BeginHorizontal();
                GUILayout.Space(k_DefaultMargin);
                if (layoutMaxWidth > 0f)
                    GUILayout.BeginVertical(GUILayout.MaxWidth(layoutMaxWidth));
                else
                    GUILayout.BeginVertical();
                GUILayout.Space(k_DefaultMargin);
            }

            protected override void CloseScope()
            {
                GUILayout.EndVertical();
                GUILayout.Space(k_DefaultMargin);
                GUILayout.EndHorizontal();
                EditorGUIUtility.labelWidth = m_PreviousLabelWidth;
            }
        }
    }
}
