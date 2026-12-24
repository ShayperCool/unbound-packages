// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Collections.Generic;

namespace UnityEngine.Analytics
{
    [Serializable]
    public class AnalyticsEventParam
    {
        public enum RequirementType
        {
            None = 0,
            Required = 1,
            Optional = 2
        }

        [SerializeField]
        private RequirementType m_RequirementType;

        [SerializeField]
        private string m_GroupID;

        [SerializeField]
        private string m_Tooltip;

        [SerializeField]
        private string m_Name;

        [SerializeField]
        private ValueProperty m_Value = new ValueProperty();

        public AnalyticsEventParam(string name)
        {
            m_Name = name;
        }

        public RequirementType requirementType => m_RequirementType;

        public string groupID => m_GroupID;

        public string name => m_Name;

        public ValueProperty valueProperty => m_Value;

        public object value => m_Value != null ? m_Value.ResolveRuntimeValue() : null;
    }

    [Serializable]
    public class AnalyticsEventParamListContainer
    {
        [SerializeField]
        private List<AnalyticsEventParam> m_Parameters = new List<AnalyticsEventParam>();

        public AnalyticsEventParamListContainer()
        {
        }

        public List<AnalyticsEventParam> parameters
        {
            get => m_Parameters;
            set => m_Parameters = value;
        }
    }
}
