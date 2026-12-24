// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;

namespace UnityEngine.Analytics
{
    public class AnalyticsEventAttribute : Attribute
    {
        public AnalyticsEventAttribute()
        {
        }
    }

    public class AnalyticsEventParameter : AnalyticsEventAttribute
    {
        public string sendName;
        public string tooltip;
        public string groupId;

        public AnalyticsEventParameter(string sendName, string tooltip, string groupId = null)
        {
            this.sendName = sendName;
            this.tooltip = tooltip;
            this.groupId = groupId;
        }
    }

    [AttributeUsage(AttributeTargets.Field)]
    public class RequiredParameter : AnalyticsEventParameter
    {
        public RequiredParameter(string sendName, string tooltip, string groupId = null)
            : base(sendName, tooltip, groupId)
        {
        }
    }

    [AttributeUsage(AttributeTargets.Field)]
    public class OptionalParameter : AnalyticsEventParameter
    {
        public OptionalParameter(string sendName, string tooltip)
            : base(sendName, tooltip, null)
        {
        }
    }

    [AttributeUsage(AttributeTargets.Field)]
    public class CustomizableEnum : AnalyticsEventAttribute
    {
        public bool Customizable;

        public CustomizableEnum(bool customizable)
        {
            Customizable = customizable;
        }
    }

    [AttributeUsage(AttributeTargets.Struct)]
    public class StandardEventName : AnalyticsEventAttribute
    {
        public string sendName;
        public string path;
        public string tooltip;

        public StandardEventName(string sendName, string path, string tooltip)
        {
            this.sendName = sendName;
            this.path = path;
            this.tooltip = tooltip;
        }
    }

    public class EnumCase : AnalyticsEventAttribute
    {
        public enum Styles
        {
            None = 0,
            Snake = 1,
            Lower = 2
        }

        public Styles Style;

        public EnumCase(Styles style)
        {
            Style = style;
        }
    }
}
