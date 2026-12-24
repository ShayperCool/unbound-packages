// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;

namespace Unity.Notifications.iOS
{
    [Flags]
    public enum iOSNotificationActionOptions
    {
        None = 0,
        Required = 1,
        Destructive = 2,
        Foreground = 4,
    }

    public class iOSNotificationAction
    {
        private string m_SystemImageName;
        private string m_TemplateImageName;

        public string Id { get; set; }
        public string Title { get; set; }
        public iOSNotificationActionOptions Options { get; set; }

        public string SystemImageName
        {
            get => m_SystemImageName;
            set
            {
                m_SystemImageName = value;
                m_TemplateImageName = null;
            }
        }

        public string TemplateImageName
        {
            get => m_TemplateImageName;
            set
            {
                m_TemplateImageName = value;
                m_SystemImageName = null;
            }
        }

        public iOSNotificationAction(string id, string title)
            : this(id, title, iOSNotificationActionOptions.None)
        {
        }

        public iOSNotificationAction(string id, string title, iOSNotificationActionOptions options)
        {
            Id = id;
            Title = title;
            Options = options;
        }
    }

    public class iOSTextInputNotificationAction : iOSNotificationAction
    {
        public string TextInputButtonTitle { get; set; }
        public string TextInputPlaceholder { get; set; }

        public iOSTextInputNotificationAction(string id, string title, string buttonTitle)
            : this(id, title, iOSNotificationActionOptions.None, buttonTitle)
        {
        }

        public iOSTextInputNotificationAction(string id, string title, iOSNotificationActionOptions options, string buttonTitle)
            : base(id, title, options)
        {
            TextInputButtonTitle = buttonTitle;
        }
    }
}
