#if UNITY_EDITOR
using System;
using System.Collections.Generic;

namespace UnityEditor.Tilemaps
{
    [AttributeUsage(AttributeTargets.Class)]
    public class BrushToolsAttribute : Attribute
    {
        private readonly List<Type> m_ToolList;

        internal List<Type> toolList => m_ToolList;

        public BrushToolsAttribute(params Type[] tools)
        {
            m_ToolList = new List<Type>();
            if (tools == null)
                return;

            Type baseToolType = typeof(TilemapEditorTool);
            for (int i = 0; i < tools.Length; i++)
            {
                Type t = tools[i];
                if (t != null && t.IsSubclassOf(baseToolType) && !m_ToolList.Contains(t))
                    m_ToolList.Add(t);
            }
        }
    }
}
#endif
