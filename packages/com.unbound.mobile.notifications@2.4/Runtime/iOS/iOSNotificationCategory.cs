// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Collections.Generic;

namespace Unity.Notifications.iOS
{
    [Flags]
    public enum iOSNotificationCategoryOptions
    {
        None = 0,
        CustomDismissAction = 1,
        AllowInCarPlay = 2,
        HiddenPreviewsShowTitle = 4,
        HiddenPreviewsShowSubtitle = 8,
    }

    public class iOSNotificationCategory
    {
        private readonly List<iOSNotificationAction> m_Actions = new List<iOSNotificationAction>();
        private readonly List<string> m_IntentIdentifiers = new List<string>();

        public string Id { get; set; }
        public iOSNotificationCategoryOptions Options { get; set; }
        public string HiddenPreviewsBodyPlaceholder { get; set; }
        public string SummaryFormat { get; set; }

        public iOSNotificationAction[] Actions =>
            m_Actions.Count == 0 ? Array.Empty<iOSNotificationAction>() : m_Actions.ToArray();

        public string[] IntentIdentifiers =>
            m_IntentIdentifiers.Count == 0 ? Array.Empty<string>() : m_IntentIdentifiers.ToArray();

        public iOSNotificationCategory(string id)
        {
            Id = id;
        }

        public iOSNotificationCategory(string id, IEnumerable<iOSNotificationAction> actions)
            : this(id)
        {
            if (actions != null)
                AddActions(actions);
        }

        public iOSNotificationCategory(
            string id,
            IEnumerable<iOSNotificationAction> actions,
            IEnumerable<string> intentIdentifiers)
            : this(id, actions)
        {
            if (intentIdentifiers != null)
                AddIntentIdentifiers(intentIdentifiers);
        }

        public void AddAction(iOSNotificationAction action)
        {
            if (action == null)
                throw new ArgumentException("Cannot add null action", nameof(action));
            m_Actions.Add(action);
        }

        public void AddActions(IEnumerable<iOSNotificationAction> actions)
        {
            if (actions == null)
                throw new ArgumentException("Cannot add null actions collection", nameof(actions));

            if (actions is iOSNotificationAction[] arr)
            {
                for (int i = 0; i < arr.Length; i++)
                    AddAction(arr[i]);
                return;
            }

            if (actions is List<iOSNotificationAction> list)
            {
                for (int i = 0; i < list.Count; i++)
                    AddAction(list[i]);
                return;
            }

            foreach (var action in actions)
                AddAction(action);
        }

        public void AddIntentIdentifier(string identifier)
        {
            if (identifier == null)
                throw new ArgumentException("Cannot add null intent identifier", nameof(identifier));
            m_IntentIdentifiers.Add(identifier);
        }

        public void AddIntentIdentifiers(IEnumerable<string> identifiers)
        {
            if (identifiers == null)
                throw new ArgumentException("Cannot add null intent identifiers collection", nameof(identifiers));

            if (identifiers is string[] arr)
            {
                for (int i = 0; i < arr.Length; i++)
                    AddIntentIdentifier(arr[i]);
                return;
            }

            if (identifiers is List<string> list)
            {
                for (int i = 0; i < list.Count; i++)
                    AddIntentIdentifier(list[i]);
                return;
            }

            foreach (var id in identifiers)
                AddIntentIdentifier(id);
        }
    }
}
