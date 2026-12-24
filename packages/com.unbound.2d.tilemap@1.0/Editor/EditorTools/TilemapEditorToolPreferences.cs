#if UNITY_EDITOR
using System;
using UnityEditor.EditorTools;
using UnityEngine;

namespace UnityEditor.Tilemaps
{
    internal class TilemapEditorToolPreferences : ScriptableSingleton<TilemapEditorToolPreferences>
    {
        private static readonly Type[] s_BuiltInToolTypes =
        {
            typeof(SelectTool),
            typeof(MoveTool),
            typeof(PaintTool),
            typeof(BoxTool),
            typeof(PickingTool),
            typeof(EraseTool),
            typeof(FillTool),
            typeof(RotateCounterClockwiseTool),
            typeof(RotateClockwiseTool),
            typeof(FlipXTool),
            typeof(FlipYTool)
        };

        [SerializeField]
        private EditorTool[] s_DefaultTilemapEditorTools;

        internal static EditorTool[] CreateDefaultTilemapEditorTools()
        {
            TilemapEditorToolPreferences inst = instance;
            if (inst.s_DefaultTilemapEditorTools != null && inst.s_DefaultTilemapEditorTools.Length == s_BuiltInToolTypes.Length)
            {
                bool allValid = true;
                for (int i = 0; i < inst.s_DefaultTilemapEditorTools.Length; i++)
                {
                    if (inst.s_DefaultTilemapEditorTools[i] == null)
                    {
                        allValid = false;
                        break;
                    }
                }
                if (allValid)
                    return inst.s_DefaultTilemapEditorTools;
            }

            var result = new EditorTool[s_BuiltInToolTypes.Length];
            for (int i = 0; i < s_BuiltInToolTypes.Length; i++)
                result[i] = TilemapEditorTool.GetOrCreateToolInstance(s_BuiltInToolTypes[i]);

            inst.s_DefaultTilemapEditorTools = result;
            return result;
        }
    }
}
#endif
