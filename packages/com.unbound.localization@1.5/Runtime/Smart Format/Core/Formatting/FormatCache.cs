// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using UnityEngine.Localization.SmartFormat.Core.Parsing;
using UnityEngine.Localization.SmartFormat.PersistentVariables;
using UnityEngine.Localization.Tables;

namespace UnityEngine.Localization.SmartFormat.Core.Formatting
{
    public partial class FormatCache
    {
        public LocalizationTable Table;
        private Dictionary<string, object> m_CachedObjects;
        private List<IVariableValueChanged> m_VariableTriggers;

        public Format Format { get; set; }
        public IVariableGroup LocalVariables { get; set; }

        public Dictionary<string, object> CachedObjects
        {
            get
            {
                if (m_CachedObjects == null)
                    m_CachedObjects = new Dictionary<string, object>();
                return m_CachedObjects;
            }
        }

        public List<IVariableValueChanged> VariableTriggers
        {
            get
            {
                if (m_VariableTriggers == null)
                    m_VariableTriggers = new List<IVariableValueChanged>();
                return m_VariableTriggers;
            }
        }

        public FormatCache() { }
    }
}
