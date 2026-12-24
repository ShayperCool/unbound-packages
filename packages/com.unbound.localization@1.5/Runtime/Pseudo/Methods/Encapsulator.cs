// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;

namespace UnityEngine.Localization.Pseudo
{
    [Serializable]
    public partial class Encapsulator : IPseudoLocalizationMethod
    {
        [SerializeField]
        private string m_Start = "[";

        [SerializeField]
        private string m_End = "]";

        public string Start
        {
            get => m_Start;
            set => m_Start = value;
        }

        public string End
        {
            get => m_End;
            set => m_End = value;
        }

        public Encapsulator() { }

        public void Transform(Message message)
        {
            if (message == null)
                return;
            if (!string.IsNullOrEmpty(m_Start))
                message.Fragments.Insert(0, message.CreateReadonlyTextFragment(m_Start));
            if (!string.IsNullOrEmpty(m_End))
                message.Fragments.Add(message.CreateReadonlyTextFragment(m_End));
        }
    }
}
