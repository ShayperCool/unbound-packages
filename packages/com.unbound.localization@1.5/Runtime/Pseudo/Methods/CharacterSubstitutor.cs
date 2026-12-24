// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;

namespace UnityEngine.Localization.Pseudo
{
    [Serializable]
    public partial class CharacterSubstitutor : IPseudoLocalizationMethod, ISerializationCallbackReceiver
    {
        public enum ListSelectionMethod
        {
            Random = 0,
            LoopFromPrevious = 1,
            LoopFromStart = 2,
        }

        public enum SubstitutionMethod
        {
            ToUpper = 0,
            ToLower = 1,
            List = 2,
            Map = 3,
        }

        [Serializable]
        internal partial class CharReplacement
        {
            [SerializeField]
            public char original;

            [SerializeField]
            public char replacement;
        }

        [SerializeField]
        private SubstitutionMethod m_SubstitutionMethod = SubstitutionMethod.Map;

        [SerializeField]
        private ListSelectionMethod m_ListMode = ListSelectionMethod.LoopFromStart;

        [SerializeField]
        private List<CharReplacement> m_ReplacementsMap = new List<CharReplacement>();

        [SerializeField]
        private List<char> m_ReplacementList = new List<char>();

        [NonSerialized]
        private Dictionary<char, char> m_Map = new Dictionary<char, char>();

        public SubstitutionMethod Method
        {
            get => m_SubstitutionMethod;
            set => m_SubstitutionMethod = value;
        }

        public ListSelectionMethod ListMode
        {
            get => m_ListMode;
            set => m_ListMode = value;
        }

        public Dictionary<char, char> ReplacementMap
        {
            get
            {
                if (m_Map == null)
                    m_Map = new Dictionary<char, char>();
                return m_Map;
            }
        }

        public List<char> ReplacementList
        {
            get
            {
                if (m_ReplacementList == null)
                    m_ReplacementList = new List<char>();
                return m_ReplacementList;
            }
        }

        public CharacterSubstitutor() { }

        public void Transform(Message message)
        {
            if (message == null || message.Fragments == null)
                return;

            int listIdx = 0;
            for (int f = 0; f < message.Fragments.Count; f++)
            {
                if (message.Fragments[f] is not WritableMessageFragment wf)
                    continue;
                int len = wf.Length;
                for (int i = 0; i < len; i++)
                {
                    char c = wf[i];
                    switch (m_SubstitutionMethod)
                    {
                        case SubstitutionMethod.ToUpper:
                            wf[i] = char.ToUpperInvariant(c);
                            break;
                        case SubstitutionMethod.ToLower:
                            wf[i] = char.ToLowerInvariant(c);
                            break;
                        case SubstitutionMethod.List:
                            if (m_ReplacementList != null && m_ReplacementList.Count > 0)
                            {
                                wf[i] = m_ReplacementList[listIdx % m_ReplacementList.Count];
                                listIdx++;
                            }
                            break;
                        case SubstitutionMethod.Map:
                            if (m_Map != null && m_Map.TryGetValue(c, out char rep))
                                wf[i] = rep;
                            break;
                    }
                }
            }
        }

        public void OnBeforeSerialize()
        {
            if (m_ReplacementsMap == null)
                m_ReplacementsMap = new List<CharReplacement>();
            m_ReplacementsMap.Clear();
            if (m_Map != null)
            {
                foreach (var kv in m_Map)
                    m_ReplacementsMap.Add(new CharReplacement { original = kv.Key, replacement = kv.Value });
            }
        }

        public void OnAfterDeserialize()
        {
            if (m_Map == null)
                m_Map = new Dictionary<char, char>();
            else
                m_Map.Clear();
            if (m_ReplacementsMap != null)
            {
                for (int i = 0; i < m_ReplacementsMap.Count; i++)
                {
                    var r = m_ReplacementsMap[i];
                    if (r != null)
                        m_Map[r.original] = r.replacement;
                }
            }
        }
    }
}
