// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using UnityEngine;

namespace Unity.Android.Logcat
{
    [Serializable]
    internal class TagInformation
    {
        [SerializeField]
        private string m_Name;

        [SerializeField]
        private bool m_Selected;

        internal string Name
        {
            get => m_Name;
            set => m_Name = value;
        }

        internal bool Selected
        {
            get => m_Selected;
            set => m_Selected = value;
        }

        internal TagInformation()
        {
        }

        internal TagInformation(string name, bool selected = false)
        {
            m_Name = name;
            m_Selected = selected;
        }

        public override string ToString()
        {
            return $"{Name ?? "<null>"} {Selected}";
        }
    }
}
