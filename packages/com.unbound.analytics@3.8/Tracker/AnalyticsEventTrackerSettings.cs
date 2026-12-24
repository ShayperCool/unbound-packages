// Copyright (c) Unbound Contributors. Licensed under the MIT License.

namespace UnityEngine.Analytics
{
    public static class AnalyticsEventTrackerSettings
    {
        public static readonly int paramCountMax = 10;
        public static readonly int triggerRuleCountMax = 5;
    }

    public enum TriggerType
    {
        Lifecycle = 0,
        External = 1,
        Timer = 2,
        ExposedMethod = 3
    }

    public enum TriggerLifecycleEvent
    {
        None = 0,
        Awake = 1,
        Start = 2,
        OnEnable = 3,
        OnDisable = 4,
        OnApplicationPause = 5,
        OnApplicationUnpause = 6,
        OnDestroy = 7
    }

    public enum TriggerBool
    {
        All = 0,
        Any = 1,
        None = 2
    }

    public enum TriggerOperator
    {
        Equals = 0,
        DoesNotEqual = 1,
        IsGreaterThan = 2,
        IsGreaterThanOrEqualTo = 3,
        IsLessThan = 4,
        IsLessThanOrEqualTo = 5,
        IsBetween = 6,
        IsBetweenOrEqualTo = 7
    }
}
