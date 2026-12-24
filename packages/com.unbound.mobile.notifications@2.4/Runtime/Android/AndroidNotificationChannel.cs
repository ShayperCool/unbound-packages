// Copyright (c) Unbound Contributors. Licensed under the MIT License.

namespace Unity.Notifications.Android
{
    public enum Importance
    {
        None = 0,
        Low = 2,
        Default = 3,
        High = 4,
    }

    public enum LockScreenVisibility
    {
        Secret = -1,
        Private = 0,
        Public = 1,
    }

    public struct AndroidNotificationChannelGroup
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
    }

    public struct AndroidNotificationChannel
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public Importance Importance { get; set; }
        public bool CanBypassDnd { get; set; }
        public bool CanShowBadge { get; set; }
        public bool EnableLights { get; set; }
        public bool EnableVibration { get; set; }
        public bool Enabled { get; internal set; }
        public string Group { get; set; }
        public LockScreenVisibility LockScreenVisibility { get; set; }
        public long[] VibrationPattern { get; set; }

        public AndroidNotificationChannel(string id, string name, string description, Importance importance)
        {
            Id = id;
            Name = name;
            Description = description;
            Importance = importance;
            CanBypassDnd = false;
            CanShowBadge = true;
            EnableLights = false;
            EnableVibration = true;
            Enabled = true;
            Group = null;
            LockScreenVisibility = LockScreenVisibility.Public;
            VibrationPattern = null;
        }
    }
}
