using UnityEditor;

namespace UnityEditor.U2D
{
    internal class SpriteShapeEditorAnalytics : ScriptableSingleton<SpriteShapeEditorAnalytics>
    {
        private readonly SpriteShapeAnalytics m_Analytics = new SpriteShapeAnalytics();

        internal SpriteShapeAnalytics analytics => m_Analytics;
    }
}
