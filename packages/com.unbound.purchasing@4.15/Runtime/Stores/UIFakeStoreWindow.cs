// Clean-room Unbound implementation of UIFakeStoreWindow (MIT License)

using System;
using System.Collections.Generic;

namespace UnityEngine.Purchasing
{
    internal class UIFakeStoreWindow : MonoBehaviour
    {
        private string m_QueryText = string.Empty;
        private string m_OkText = "OK";
        private string m_CancelText = "Cancel";
        private Action m_OnOk;
        private Action m_OnCancel;
        private Action<int> m_OnDropdown;
        private bool m_CancelEnabled;
        private bool m_DropdownEnabled;
        private List<string> m_DropdownOptions;
        private int m_SelectedOption;
        private Vector2 m_ScrollPosition;

        public void ConfigureMainDialogText(string queryText, string okText, string cancelText)
        {
            m_QueryText = queryText ?? string.Empty;
            m_OkText = okText ?? "OK";
            m_CancelText = cancelText ?? "Cancel";
        }

        public void ConfigureDropdownOptions(List<string> options)
        {
            m_DropdownOptions = options;
            m_DropdownEnabled = options != null && options.Count > 0;
            m_SelectedOption = 0;
        }

        public void AssignCallbacks(Action onOk, Action onCancel, Action<int> onDropdown)
        {
            m_OnOk = onOk;
            m_OnCancel = onCancel;
            m_OnDropdown = onDropdown;
            m_CancelEnabled = onCancel != null;
        }

        private void OnGUI()
        {
            Rect windowRect = new Rect(
                Mathf.Max(20f, (Screen.width - 420f) * 0.5f),
                Mathf.Max(20f, (Screen.height - 260f) * 0.5f),
                Mathf.Min(420f, Mathf.Max(260f, Screen.width - 40f)),
                Mathf.Min(260f, Mathf.Max(180f, Screen.height - 40f)));
            GUI.ModalWindow(794102, windowRect, DrawDialog, "FakeStore");
        }

        private void DrawDialog(int windowId)
        {
            GUILayout.BeginVertical();
            GUILayout.Label(m_QueryText);

            if (m_DropdownEnabled && m_DropdownOptions != null)
            {
                m_ScrollPosition = GUILayout.BeginScrollView(m_ScrollPosition, GUILayout.Height(110f));
                for (int i = 0; i < m_DropdownOptions.Count; i++)
                {
                    bool selected = i == m_SelectedOption;
                    if (GUILayout.Toggle(selected, m_DropdownOptions[i]) && !selected)
                    {
                        m_SelectedOption = i;
                        m_OnDropdown?.Invoke(i);
                    }
                }
                GUILayout.EndScrollView();
            }

            GUILayout.FlexibleSpace();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(m_OkText))
            {
                Action cb = m_OnOk;
                Destroy(gameObject);
                cb?.Invoke();
            }
            if (m_CancelEnabled && GUILayout.Button(m_CancelText))
            {
                Action cb = m_OnCancel;
                Destroy(gameObject);
                cb?.Invoke();
            }
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
        }
    }
}
