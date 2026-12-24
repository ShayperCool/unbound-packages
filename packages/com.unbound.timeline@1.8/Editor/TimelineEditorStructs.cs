// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace UnityEditor.Timeline
{
    public struct ClipBackgroundRegion
    {
        public Rect position { get; }
        public double startTime { get; }
        public double endTime { get; }

        public ClipBackgroundRegion(Rect _position, double _startTime, double _endTime)
        {
            position = _position;
            startTime = _startTime;
            endTime = _endTime;
        }

        public bool Equals(ClipBackgroundRegion other)
        {
            return position.Equals(other.position) &&
                   startTime.Equals(other.startTime) &&
                   endTime.Equals(other.endTime);
        }

        public override bool Equals(object obj)
        {
            return obj is ClipBackgroundRegion other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(position, startTime, endTime);
        }

        public static bool operator ==(ClipBackgroundRegion region1, ClipBackgroundRegion region2) => region1.Equals(region2);
        public static bool operator !=(ClipBackgroundRegion region1, ClipBackgroundRegion region2) => !region1.Equals(region2);
    }

    public struct ClipDrawOptions
    {
        private bool m_DisplayClipNameInitialized;
        private bool m_DisplayClipName;
        private IEnumerable<Texture2D> m_Icons;

        public string errorText { get; set; }
        public string tooltip { get; set; }
        public Color highlightColor { get; set; }
        public bool hideScaleIndicator { get; set; }

        public IEnumerable<Texture2D> icons
        {
            get => m_Icons ?? Array.Empty<Texture2D>();
            set => m_Icons = value;
        }

        public bool displayClipName
        {
            get => !m_DisplayClipNameInitialized || m_DisplayClipName;
            set
            {
                m_DisplayClipNameInitialized = true;
                m_DisplayClipName = value;
            }
        }

        public bool Equals(ClipDrawOptions other)
        {
            return string.Equals(errorText, other.errorText, StringComparison.Ordinal) &&
                   string.Equals(tooltip, other.tooltip, StringComparison.Ordinal) &&
                   highlightColor.Equals(other.highlightColor) &&
                   hideScaleIndicator == other.hideScaleIndicator &&
                   displayClipName == other.displayClipName &&
                   Equals(m_Icons, other.m_Icons);
        }

        public override bool Equals(object obj)
        {
            return obj is ClipDrawOptions other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(errorText, tooltip, highlightColor, hideScaleIndicator, displayClipName, m_Icons);
        }

        public static bool operator ==(ClipDrawOptions options1, ClipDrawOptions options2) => options1.Equals(options2);
        public static bool operator !=(ClipDrawOptions options1, ClipDrawOptions options2) => !options1.Equals(options2);
    }

    public struct MarkerDrawOptions
    {
        public string tooltip { get; set; }
        public string errorText { get; set; }

        public bool Equals(MarkerDrawOptions other)
        {
            return string.Equals(tooltip, other.tooltip, StringComparison.Ordinal) &&
                   string.Equals(errorText, other.errorText, StringComparison.Ordinal);
        }

        public override bool Equals(object obj)
        {
            return obj is MarkerDrawOptions other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(tooltip, errorText);
        }

        public static bool operator ==(MarkerDrawOptions options1, MarkerDrawOptions options2) => options1.Equals(options2);
        public static bool operator !=(MarkerDrawOptions options1, MarkerDrawOptions options2) => !options1.Equals(options2);
    }

    public struct MarkerOverlayRegion
    {
        private readonly float m_TrackOffset;

        public Rect markerRegion { get; }
        public Rect timelineRegion { get; }
        public double startTime { get; }
        public double endTime { get; }

        public Rect trackRegion => new Rect(timelineRegion.x, timelineRegion.y + m_TrackOffset, timelineRegion.width, timelineRegion.height);

        public MarkerOverlayRegion(Rect _markerRegion, Rect _timelineRegion, double _startTime, double _endTime)
            : this(_markerRegion, _timelineRegion, _startTime, _endTime, 0f)
        {
        }

        public MarkerOverlayRegion(Rect _markerRegion, Rect _timelineRegion, double _startTime, double _endTime, float _trackOffset)
        {
            markerRegion = _markerRegion;
            timelineRegion = _timelineRegion;
            startTime = _startTime;
            endTime = _endTime;
            m_TrackOffset = _trackOffset;
        }

        public bool Equals(MarkerOverlayRegion other)
        {
            return markerRegion.Equals(other.markerRegion) &&
                   timelineRegion.Equals(other.timelineRegion) &&
                   startTime.Equals(other.startTime) &&
                   endTime.Equals(other.endTime) &&
                   m_TrackOffset.Equals(other.m_TrackOffset);
        }

        public override bool Equals(object obj)
        {
            return obj is MarkerOverlayRegion other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(markerRegion, timelineRegion, startTime, endTime, m_TrackOffset);
        }

        public static bool operator ==(MarkerOverlayRegion region1, MarkerOverlayRegion region2) => region1.Equals(region2);
        public static bool operator !=(MarkerOverlayRegion region1, MarkerOverlayRegion region2) => !region1.Equals(region2);
    }

    public struct TrackDrawOptions
    {
        public string errorText { get; set; }
        public Color trackColor { get; set; }
        public float minimumHeight { get; set; }
        public Texture2D icon { get; set; }

        public bool Equals(TrackDrawOptions other)
        {
            return string.Equals(errorText, other.errorText, StringComparison.Ordinal) &&
                   trackColor.Equals(other.trackColor) &&
                   minimumHeight.Equals(other.minimumHeight) &&
                   icon == other.icon;
        }

        public override bool Equals(object obj)
        {
            return obj is TrackDrawOptions other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(errorText, trackColor, minimumHeight, icon);
        }

        public static bool operator ==(TrackDrawOptions options1, TrackDrawOptions options2) => options1.Equals(options2);
        public static bool operator !=(TrackDrawOptions options1, TrackDrawOptions options2) => !options1.Equals(options2);
    }

    public readonly struct SequenceContext : IEquatable<SequenceContext>
    {
        public PlayableDirector director { get; }
        public TimelineClip clip { get; }

        public SequenceContext(PlayableDirector director, TimelineClip clip)
        {
            if (director == null)
                throw new ArgumentNullException(nameof(director));
            this.director = director;
            this.clip = clip;
        }

        public bool IsValid()
        {
            return director != null;
        }

        public bool Equals(SequenceContext other)
        {
            return director == other.director && ReferenceEquals(clip, other.clip);
        }

        public override bool Equals(object obj)
        {
            return obj is SequenceContext other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(director, clip);
        }

        public static bool operator ==(SequenceContext left, SequenceContext right) => left.Equals(right);
        public static bool operator !=(SequenceContext left, SequenceContext right) => !left.Equals(right);
    }
}
