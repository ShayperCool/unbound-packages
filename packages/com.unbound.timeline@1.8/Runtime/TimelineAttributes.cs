// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;

namespace UnityEngine.Timeline
{
    [AttributeUsage(AttributeTargets.Class)]
    public class CustomStyleAttribute : Attribute
    {
        public readonly string ussStyle;

        public CustomStyleAttribute(string ussStyle)
        {
            this.ussStyle = ussStyle;
        }
    }

    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public class HideInMenuAttribute : Attribute
    {
        public HideInMenuAttribute()
        {
        }
    }

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Field)]
    public class NotKeyableAttribute : Attribute
    {
        public NotKeyableAttribute()
        {
        }
    }

    [AttributeUsage(AttributeTargets.Class)]
    public class TrackBindingTypeAttribute : Attribute
    {
        public readonly Type type;
        public readonly TrackBindingFlags flags;

        public TrackBindingTypeAttribute(Type type)
            : this(type, TrackBindingFlags.All)
        {
        }

        public TrackBindingTypeAttribute(Type type, TrackBindingFlags flags)
        {
            this.type = type;
            this.flags = flags;
        }
    }

    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
    public class TrackClipTypeAttribute : Attribute
    {
        public readonly Type inspectedType;
        public readonly bool allowAutoCreate;

        public TrackClipTypeAttribute(Type clipClass)
            : this(clipClass, true)
        {
        }

        public TrackClipTypeAttribute(Type clipClass, bool allowAutoCreate)
        {
            inspectedType = clipClass;
            this.allowAutoCreate = allowAutoCreate;
        }
    }

    [AttributeUsage(AttributeTargets.Class)]
    public class TrackColorAttribute : Attribute
    {
        private readonly Color m_Color;

        public Color color => m_Color;

        public TrackColorAttribute(float r, float g, float b)
        {
            m_Color = new Color(r, g, b);
        }
    }

    [AttributeUsage(AttributeTargets.Class)]
    [Obsolete("TrackMediaType has been deprecated. It is no longer required, and will be removed in a future release.", false)]
    public class TrackMediaType : Attribute
    {
        public readonly TimelineAsset.MediaType m_MediaType;

        public TrackMediaType(TimelineAsset.MediaType mt)
        {
            m_MediaType = mt;
        }
    }

    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    internal class TimelineHelpURLAttribute : Attribute
    {
        public readonly Type type;

        public TimelineHelpURLAttribute(Type type)
        {
            this.type = type;
        }
    }

    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    internal class SupportsChildTracksAttribute : Attribute
    {
        public readonly Type childType;
        public readonly int levels;

        public SupportsChildTracksAttribute(Type childType = null, int levels = int.MaxValue)
        {
            this.childType = childType;
            this.levels = levels;
        }
    }

    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
    internal class IgnoreOnPlayableTrackAttribute : Attribute
    {
    }
}
