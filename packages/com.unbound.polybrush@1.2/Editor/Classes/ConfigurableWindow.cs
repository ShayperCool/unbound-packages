// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using UnityEngine;

namespace UnityEditor.Polybrush
{
    internal class ConfigurableWindow : EditorWindow
    {
        protected bool isFloatingWindow { get; set; }

        protected virtual void OpenAsFloatingWindow()
        {
            isFloatingWindow = true;
            PrefUtility.floatingEditorWindow.value = true;
            PolybrushSettings.Save();
            ShowUtility();
        }

        protected virtual void OpenAsDockableWindow()
        {
            isFloatingWindow = false;
            PrefUtility.floatingEditorWindow.value = false;
            PolybrushSettings.Save();
            Show();
        }

        protected void DrawWindowModeMenu(GenericMenu menu)
        {
            if (menu == null)
                return;

            menu.AddItem(new GUIContent("Open as Floating Window"), isFloatingWindow, OpenAsFloatingWindow);
            menu.AddItem(new GUIContent("Open as Dockable Window"), !isFloatingWindow, OpenAsDockableWindow);
        }
    }
}
