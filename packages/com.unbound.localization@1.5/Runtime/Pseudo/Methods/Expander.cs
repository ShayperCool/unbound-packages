// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;

namespace UnityEngine.Localization.Pseudo
{
    [Serializable]
    public partial class Expander : IPseudoLocalizationMethod
    {
        public enum InsertLocation
        {
            Start = 0,
            End = 1,
            Both = 2,
        }

        [Serializable]
        public partial struct ExpansionRule : IComparable<ExpansionRule>
        {
            [SerializeField]
            private int m_MinCharacters;

            [SerializeField]
            private int m_MaxCharacters;

            [SerializeField]
            private float m_ExpansionAmount;

            public int MinCharacters
            {
                get => m_MinCharacters;
                set => m_MinCharacters = value;
            }

            public int MaxCharacters
            {
                get => m_MaxCharacters;
                set => m_MaxCharacters = value;
            }

            public float ExpansionAmount
            {
                get => m_ExpansionAmount;
                set => m_ExpansionAmount = value;
            }

            public ExpansionRule(int minCharacters, int maxCharacters, float expansionAmount)
            {
                m_MinCharacters = minCharacters;
                m_MaxCharacters = maxCharacters;
                m_ExpansionAmount = expansionAmount;
            }

            public int CompareTo(ExpansionRule other)
            {
                int cmp = m_MinCharacters.CompareTo(other.m_MinCharacters);
                return cmp != 0 ? cmp : m_MaxCharacters.CompareTo(other.m_MaxCharacters);
            }
        }

        [SerializeField]
        private List<ExpansionRule> m_ExpansionRules = new List<ExpansionRule>();

        [SerializeField]
        private InsertLocation m_Location = InsertLocation.End;

        [SerializeField]
        private int m_MinimumStringLength;

        [SerializeField]
        private List<char> m_PaddingCharacters = new List<char> { '_' };

        public List<ExpansionRule> ExpansionRules => m_ExpansionRules;
        public InsertLocation Location { get => m_Location; set => m_Location = value; }
        public int MinimumStringLength { get => m_MinimumStringLength; set => m_MinimumStringLength = value; }
        public List<char> PaddingCharacters => m_PaddingCharacters;

        public Expander() { }

        public Expander(char paddingCharacter)
        {
            m_PaddingCharacters = new List<char> { paddingCharacter };
        }

        public Expander(char start, char end)
        {
            m_PaddingCharacters = new List<char>();
            AddCharacterRange(start, end);
        }

        public void AddCharacterRange(char start, char end)
        {
            for (char c = start; c <= end; c++)
                m_PaddingCharacters.Add(c);
        }

        public void AddExpansionRule(int minCharacters, int maxCharacters, float expansion)
        {
            m_ExpansionRules.Add(new ExpansionRule
            {
                MinCharacters = minCharacters,
                MaxCharacters = maxCharacters,
                ExpansionAmount = expansion
            });
        }

        public void SetConstantExpansion(float expansion)
        {
            m_ExpansionRules.Clear();
            AddExpansionRule(0, int.MaxValue, expansion);
        }

        public void Transform(Message message)
        {
            if (message == null || m_PaddingCharacters == null || m_PaddingCharacters.Count == 0)
                return;
            int len = message.Length;
            float ratio = 0f;
            for (int i = 0; i < m_ExpansionRules.Count; i++)
            {
                var r = m_ExpansionRules[i];
                if (len >= r.MinCharacters && len <= r.MaxCharacters)
                {
                    ratio = r.ExpansionAmount;
                    break;
                }
            }
            int extra = Math.Max((int)Math.Ceiling(len * ratio), m_MinimumStringLength - len);
            if (extra <= 0)
                return;
            var pad = new char[extra];
            for (int i = 0; i < extra; i++)
                pad[i] = m_PaddingCharacters[i % m_PaddingCharacters.Count];
            var frag = message.CreateReadonlyTextFragment(new string(pad));
            if (m_Location == InsertLocation.Start)
            {
                message.Fragments.Insert(0, frag);
            }
            else if (m_Location == InsertLocation.Both)
            {
                message.Fragments.Insert(0, frag);
                message.Fragments.Add(message.CreateReadonlyTextFragment(new string(pad)));
            }
            else
            {
                message.Fragments.Add(frag);
            }
        }
    }
}
