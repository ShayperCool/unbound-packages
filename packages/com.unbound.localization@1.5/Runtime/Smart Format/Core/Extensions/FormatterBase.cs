// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;

namespace UnityEngine.Localization.SmartFormat.Core.Extensions
{
    [Serializable]
    public abstract partial class FormatterBase : ISerializationCallbackReceiver, IFormatter
    {
        [SerializeField]
        private string[] m_Names;

        public abstract string[] DefaultNames { get; }

        public string[] Names
        {
            get
            {
                if (m_Names == null || m_Names.Length == 0)
                    m_Names = DefaultNames;
                return m_Names;
            }
            set => m_Names = value;
        }

        public abstract bool TryEvaluateFormat(IFormattingInfo formattingInfo);

        public virtual void OnBeforeSerialize()
        {
            if (m_Names == null || m_Names.Length == 0)
                m_Names = DefaultNames;
        }

        public virtual void OnAfterDeserialize()
        {
            if (m_Names == null || m_Names.Length == 0)
                m_Names = DefaultNames;
        }
    }
}
