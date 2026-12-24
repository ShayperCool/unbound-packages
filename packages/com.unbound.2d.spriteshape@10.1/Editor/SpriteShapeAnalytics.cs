using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.U2D
{
    internal enum SpriteShapeAnalyticsEventType
    {
        SpriteShapeProfileCreated = 0,
        SpriteShapeRendererCreated = 1
    }

    [Serializable]
    internal struct SpriteShapeAnalyticsEvent
    {
        [SerializeField]
        public SpriteShapeAnalyticsEventType sub_type;

        [SerializeField]
        public string data;
    }

    internal class SpriteShapeJsonAnalyticsStorage
    {
        [Serializable]
        internal class SpriteShapeToolEvents
        {
            [SerializeField]
            public List<SpriteShapeAnalyticsEvent> events = new List<SpriteShapeAnalyticsEvent>();
        }
    }

    [Serializable]
    internal class SpriteShapeAnalytics
    {
        internal void SendUsageEvent(SpriteShapeAnalyticsEvent evt)
        {
            // Clean-room no-op telemetry stub
        }
    }
}
