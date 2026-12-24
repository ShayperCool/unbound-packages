// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using UnityEditor.ShortcutManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace UnityEditor.Timeline.Actions
{
    internal interface IAction
    {
    }

    public struct ActionContext
    {
        private IEnumerable<TrackAsset> m_Tracks;
        private IEnumerable<TimelineClip> m_Clips;
        private IEnumerable<IMarker> m_Markers;

        public TimelineAsset timeline;
        public PlayableDirector director;
        public double? invocationTime;

        public IEnumerable<TrackAsset> tracks
        {
            get => m_Tracks ?? Array.Empty<TrackAsset>();
            set => m_Tracks = value;
        }

        public IEnumerable<TimelineClip> clips
        {
            get => m_Clips ?? Array.Empty<TimelineClip>();
            set => m_Clips = value;
        }

        public IEnumerable<IMarker> markers
        {
            get => m_Markers ?? Array.Empty<IMarker>();
            set => m_Markers = value;
        }
    }

    public enum ActionValidity
    {
        Valid = 0,
        NotApplicable = 1,
        Invalid = 2
    }

    [AttributeUsage(AttributeTargets.Class)]
    public class ActiveInModeAttribute : Attribute
    {
        public TimelineModes modes { get; }

        public ActiveInModeAttribute(TimelineModes timelineModes)
        {
            modes = timelineModes;
        }
    }

    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
    public class ApplyDefaultUndoAttribute : Attribute
    {
        public string UndoTitle;

        public ApplyDefaultUndoAttribute(string undoTitle = null)
        {
            UndoTitle = undoTitle;
        }
    }

    [AttributeUsage(AttributeTargets.Class)]
    public class MenuEntryAttribute : Attribute
    {
        internal readonly string path;
        internal readonly int priority;

        public MenuEntryAttribute(string path = null, int priority = MenuPriority.defaultPriority)
        {
            this.path = path;
            this.priority = priority;
        }
    }

    public class TimelineShortcutAttribute : ShortcutAttribute
    {
        public TimelineShortcutAttribute(
            string id,
            KeyCode defaultKeyCode,
            ShortcutModifiers defaultShortcutModifiers = ShortcutModifiers.None)
            : base(id, typeof(TimelineWindow), defaultKeyCode, defaultShortcutModifiers)
        {
        }
    }

    [ActiveInMode(TimelineModes.Default)]
    public abstract class TimelineAction : IAction
    {
        public abstract bool Execute(ActionContext context);
        public abstract ActionValidity Validate(ActionContext context);
    }

    [ActiveInMode(TimelineModes.Default)]
    public abstract class TrackAction : IAction
    {
        public abstract bool Execute(IEnumerable<TrackAsset> tracks);
        public abstract ActionValidity Validate(IEnumerable<TrackAsset> tracks);
    }

    [ActiveInMode(TimelineModes.Default)]
    public abstract class ClipAction : IAction
    {
        public abstract bool Execute(IEnumerable<TimelineClip> clips);
        public abstract ActionValidity Validate(IEnumerable<TimelineClip> clips);
    }

    [ActiveInMode(TimelineModes.Default)]
    public abstract class MarkerAction : IAction
    {
        public abstract bool Execute(IEnumerable<IMarker> markers);
        public abstract ActionValidity Validate(IEnumerable<IMarker> markers);
    }

    public static class Invoker
    {
        public static bool Invoke<T>(this ActionContext context) where T : TimelineAction
        {
            var action = (T)Activator.CreateInstance(typeof(T));
            return action.Validate(context) == ActionValidity.Valid && action.Execute(context);
        }

        public static bool Invoke<T>(this IEnumerable<TrackAsset> tracks) where T : TrackAction
        {
            var action = (T)Activator.CreateInstance(typeof(T));
            return action.Validate(tracks) == ActionValidity.Valid && action.Execute(tracks);
        }

        public static bool Invoke<T>(this IEnumerable<TimelineClip> clips) where T : ClipAction
        {
            var action = (T)Activator.CreateInstance(typeof(T));
            return action.Validate(clips) == ActionValidity.Valid && action.Execute(clips);
        }

        public static bool Invoke<T>(this IEnumerable<IMarker> markers) where T : MarkerAction
        {
            var action = (T)Activator.CreateInstance(typeof(T));
            return action.Validate(markers) == ActionValidity.Valid && action.Execute(markers);
        }

        public static bool InvokeWithSelected<T>() where T : TimelineAction
        {
            var ctx = new ActionContext
            {
                timeline = TimelineEditor.inspectedAsset,
                director = TimelineEditor.inspectedDirector,
                clips = TimelineEditor.selectedClips
            };
            return ctx.Invoke<T>();
        }

        public static bool InvokeWithSelectedTracks<T>() where T : TrackAction
        {
            return Array.Empty<TrackAsset>().Invoke<T>();
        }

        public static bool InvokeWithSelectedClips<T>() where T : ClipAction
        {
            return TimelineEditor.selectedClips.Invoke<T>();
        }

        public static bool InvokeWithSelectedMarkers<T>() where T : MarkerAction
        {
            return Array.Empty<IMarker>().Invoke<T>();
        }
    }

    public static class MenuPriority
    {
        public const int defaultPriority = 9000;
        public const int separatorAt = 1000;

        public static class TimelineActionSection
        {
            public const int start = 1000;
            public const int copy = 1100;
            public const int paste = 1200;
            public const int duplicate = 1300;
            public const int delete = 1400;
            public const int keyAllAnimated = 1450;
            public const int matchContent = 1500;
        }

        public static class TrackActionSection
        {
            public const int start = 2000;
            public const int lockTrack = 2100;
            public const int lockSelected = 2150;
            public const int mute = 2200;
            public const int muteSelected = 2250;
            public const int showHideMarkers = 2300;
            public const int removeInvalidMarkers = 2400;
            public const int editInAnimationWindow = 2800;
        }

        public static class AddTrackMenu
        {
            public const int start = 3000;
            public const int addLayerTrack = 3000;
        }

        public static class ClipEditActionSection
        {
            public const int start = 4000;
            public const int editInAnimationWindow = 4100;
            public const int editSubTimeline = 4200;
        }

        public static class ClipActionSection
        {
            public const int start = 5000;
            public const int trimStart = 5100;
            public const int trimEnd = 5110;
            public const int split = 5120;
            public const int tile = 5300;
            public const int findSourceAsset = 5400;
            public const int completeLastLoop = 6000;
            public const int trimLastLoop = 6110;
            public const int matchDuration = 6120;
            public const int doubleSpeed = 7000;
            public const int halfSpeed = 7110;
            public const int resetDuration = 8000;
            public const int resetSpeed = 8110;
            public const int resetAll = 8120;
        }

        public static class MarkerActionSection
        {
            public const int start = 6000;
        }

        public static class CustomTimelineActionSection
        {
            public const int start = 7000;
        }

        public static class CustomTrackActionSection
        {
            public const int start = 8000;
            public const int convertToClipMode = 8100;
            public const int convertFromClipMode = 8200;
            public const int applyTrackOffset = 8300;
            public const int applySceneOffset = 8310;
            public const int applyAutoOffset = 8320;
            public const int addOverrideTrack = 8500;
            public const int customTrackAction = 8900;
        }

        public static class CustomClipActionSection
        {
            public const int start = 9000;
            public const int matchPrevious = 9100;
            public const int matchNext = 9110;
            public const int resetOffset = 9120;
            public const int customClipAction = 9900;
        }

        public static class AddItem
        {
            public const int addGroup = 10000;
            public const int addTrack = 11000;
            public const int addCustomTrack = 12000;
            public const int addClip = 13000;
            public const int addCustomClip = 14000;
            public const int addMarker = 15000;
            public const int addCustomMarker = 16000;
        }
    }
}
