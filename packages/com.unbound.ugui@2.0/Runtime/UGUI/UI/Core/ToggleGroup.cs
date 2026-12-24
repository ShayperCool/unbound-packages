// Clean-room Unbound UGUI ToggleGroup (MIT License)
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace UnityEngine.UI
{
    [DisallowMultipleComponent]
    public partial class ToggleGroup : UIBehaviour
    {
        [SerializeField] private bool m_AllowSwitchOff = false;

        protected List<Toggle> m_Toggles = new List<Toggle>();

        protected ToggleGroup() { }

        public bool allowSwitchOff
        {
            get => m_AllowSwitchOff;
            set => m_AllowSwitchOff = value;
        }

        protected override void Start()
        {
            EnsureValidState();
            base.Start();
        }

        protected override void OnEnable()
        {
            EnsureValidState();
            base.OnEnable();
        }

        private void ValidateToggleIsInGroup(Toggle toggle)
        {
            if (toggle == null || !m_Toggles.Contains(toggle))
                throw new ArgumentException(string.Format("Toggle {0} is not part of ToggleGroup {1}", toggle, this));
        }

        public void NotifyToggleOn(Toggle toggle, bool sendCallback = true)
        {
            ValidateToggleIsInGroup(toggle);
            for (int i = 0; i < m_Toggles.Count; i++)
            {
                if (m_Toggles[i] == toggle)
                    continue;
                if (sendCallback)
                    m_Toggles[i].isOn = false;
                else
                    m_Toggles[i].SetIsOnWithoutNotify(false);
            }
        }

        public void UnregisterToggle(Toggle toggle)
        {
            m_Toggles.Remove(toggle);
        }

        public void RegisterToggle(Toggle toggle)
        {
            if (toggle != null && !m_Toggles.Contains(toggle))
                m_Toggles.Add(toggle);
        }

        public void EnsureValidState()
        {
            if (!allowSwitchOff && !AnyTogglesOn() && m_Toggles.Count != 0)
            {
                m_Toggles[0].isOn = true;
                NotifyToggleOn(m_Toggles[0]);
            }

            Toggle first = null;
            for (int i = 0; i < m_Toggles.Count; i++)
            {
                var t = m_Toggles[i];
                if (t != null && t.isOn)
                {
                    if (first == null) first = t;
                    else t.isOn = false;
                }
            }
        }

        public bool AnyTogglesOn()
        {
            for (int i = 0; i < m_Toggles.Count; i++)
            {
                if (m_Toggles[i] != null && m_Toggles[i].isOn)
                    return true;
            }
            return false;
        }

        public IEnumerable<Toggle> ActiveToggles()
        {
            var result = new List<Toggle>();
            for (int i = 0; i < m_Toggles.Count; i++)
            {
                if (m_Toggles[i] != null && m_Toggles[i].isOn)
                    result.Add(m_Toggles[i]);
            }
            return result;
        }

        public Toggle GetFirstActiveToggle()
        {
            for (int i = 0; i < m_Toggles.Count; i++)
            {
                if (m_Toggles[i] != null && m_Toggles[i].isOn)
                    return m_Toggles[i];
            }
            return null;
        }

        public void SetAllTogglesOff(bool sendCallback = true)
        {
            bool oldAllowSwitchOff = m_AllowSwitchOff;
            m_AllowSwitchOff = true;
            for (int i = 0; i < m_Toggles.Count; i++)
            {
                if (m_Toggles[i] == null) continue;
                if (sendCallback)
                    m_Toggles[i].isOn = false;
                else
                    m_Toggles[i].SetIsOnWithoutNotify(false);
            }
            m_AllowSwitchOff = oldAllowSwitchOff;
        }
    }
}
