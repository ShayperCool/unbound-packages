// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;

namespace UnityEngine.Localization.Pseudo
{
    [Serializable]
    public partial class PreserveTags : IPseudoLocalizationMethod
    {
        [SerializeField]
        private char m_Opening = '<';

        [SerializeField]
        private char m_Closing = '>';

        public char Opening
        {
            get => m_Opening;
            set => m_Opening = value;
        }

        public char Closing
        {
            get => m_Closing;
            set => m_Closing = value;
        }

        public PreserveTags() { }

        public void Transform(Message message)
        {
            if (message == null || message.Fragments == null)
                return;

            var output = new List<MessageFragment>(message.Fragments.Count);
            for (int f = 0; f < message.Fragments.Count; f++)
            {
                var frag = message.Fragments[f];
                if (frag is not WritableMessageFragment wf)
                {
                    output.Add(frag);
                    continue;
                }

                string text = wf.ToString();
                int pos = 0;
                while (pos < text.Length)
                {
                    int open = text.IndexOf(m_Opening, pos);
                    if (open < 0)
                    {
                        output.Add(message.CreateTextFragment(text, pos, text.Length));
                        break;
                    }
                    int close = text.IndexOf(m_Closing, open + 1);
                    if (close < 0)
                    {
                        output.Add(message.CreateTextFragment(text, pos, text.Length));
                        break;
                    }
                    if (open > pos)
                        output.Add(message.CreateTextFragment(text, pos, open));
                    output.Add(message.CreateReadonlyTextFragment(text, open, close + 1));
                    pos = close + 1;
                }
            }

            message.Fragments.Clear();
            message.Fragments.AddRange(output);
        }
    }
}
