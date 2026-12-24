// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using UnityEditor.Timeline.Actions;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace UnityEditor.Timeline
{
    public static class TimelineEditor
    {
        private static TimelineClip[] s_SelectedClips = Array.Empty<TimelineClip>();

        public static TimelineAsset inspectedAsset => TimelineWindow.instance != null ? TimelineWindow.instance.inspectedAssetInternal : null;

        public static PlayableDirector inspectedDirector => TimelineWindow.instance != null ? TimelineWindow.instance.inspectedDirectorInternal : null;

        public static TimelineAsset masterAsset => TimelineWindow.instance != null ? TimelineWindow.instance.masterAssetInternal : null;

        public static PlayableDirector masterDirector => TimelineWindow.instance != null ? TimelineWindow.instance.masterDirectorInternal : null;

        [Obsolete("playableDirector is ambiguous. Please select either inspectedDirector or masterDirector instead.", false)]
        public static PlayableDirector playableDirector => inspectedDirector;

        [Obsolete("timelineAsset is ambiguous. Please select either inspectedAsset or masterAsset instead.", false)]
        public static TimelineAsset timelineAsset => inspectedAsset;

        public static TimelineClip selectedClip
        {
            get => s_SelectedClips != null && s_SelectedClips.Length > 0 ? s_SelectedClips[0] : null;
            set => s_SelectedClips = value != null ? new[] { value } : Array.Empty<TimelineClip>();
        }

        public static TimelineClip[] selectedClips
        {
            get => s_SelectedClips ?? Array.Empty<TimelineClip>();
            set => s_SelectedClips = value ?? Array.Empty<TimelineClip>();
        }

        public static void Refresh(RefreshReason reason)
        {
            if (TimelineWindow.instance != null && (reason & RefreshReason.WindowNeedsRedraw) != 0)
                TimelineWindow.instance.Repaint();
        }

        public static double GetMasterTimeFromInspectedTime(double inspectedTime)
        {
            return inspectedTime;
        }

        public static double GetInspectedTimeFromMasterTime(double masterTime)
        {
            return masterTime;
        }

        public static TimelineEditorWindow GetWindow()
        {
            return TimelineWindow.instance;
        }

        public static TimelineEditorWindow GetOrCreateWindow()
        {
            if (TimelineWindow.instance != null)
                return TimelineWindow.instance;
            return EditorWindow.GetWindow<TimelineWindow>("Timeline");
        }
    }

    public abstract class TimelineEditorWindow : EditorWindow
    {
        public abstract bool locked { get; set; }
        public abstract TimelineNavigator navigator { get; }
        public abstract TimelinePlaybackControls playbackControls { get; }

        public abstract void SetTimeline(TimelineAsset sequence);
        public abstract void SetTimeline(PlayableDirector director);
        public abstract void ClearTimeline();
    }

    public sealed class TimelineNavigator
    {
        private readonly TimelineWindow m_Window;
        private readonly List<SequenceContext> m_Breadcrumbs = new List<SequenceContext>();

        internal TimelineNavigator(TimelineWindow window)
        {
            m_Window = window;
        }

        public SequenceContext GetCurrentContext()
        {
            if (m_Breadcrumbs.Count > 0)
                return m_Breadcrumbs[m_Breadcrumbs.Count - 1];
            if (m_Window != null && m_Window.inspectedDirectorInternal != null)
                return new SequenceContext(m_Window.inspectedDirectorInternal, null);
            return default;
        }

        public SequenceContext GetParentContext()
        {
            if (m_Breadcrumbs.Count >= 2)
                return m_Breadcrumbs[m_Breadcrumbs.Count - 2];
            return default;
        }

        public SequenceContext GetRootContext()
        {
            if (m_Breadcrumbs.Count > 0)
                return m_Breadcrumbs[0];
            if (m_Window != null && m_Window.masterDirectorInternal != null)
                return new SequenceContext(m_Window.masterDirectorInternal, null);
            return default;
        }

        public IEnumerable<SequenceContext> GetChildContexts()
        {
            return Array.Empty<SequenceContext>();
        }

        public IEnumerable<SequenceContext> GetBreadcrumbs()
        {
            return m_Breadcrumbs;
        }

        public void NavigateTo(SequenceContext context)
        {
            if (!context.IsValid())
                throw new ArgumentException("SequenceContext is invalid.", nameof(context));

            m_Breadcrumbs.Add(context);
            m_Window?.SetTimeline(context.director);
        }

        internal void ClearInternal()
        {
            m_Breadcrumbs.Clear();
        }
    }

    public sealed class TimelinePlaybackControls
    {
        public enum Context
        {
            Local = 0,
            Global = 1
        }

        private readonly TimelineWindow m_Window;
        private double m_CurrentTime;
        private bool m_IsPlaying;

        internal TimelinePlaybackControls(TimelineWindow window)
        {
            m_Window = window;
        }

        private double FrameRate
        {
            get
            {
                var asset = m_Window != null ? m_Window.inspectedAssetInternal : null;
                return asset != null && asset.editorSettings.frameRate > 0.0
                    ? asset.editorSettings.frameRate
                    : 60.0;
            }
        }

        public double GetCurrentTime(Context context = Context.Local)
        {
            var dir = m_Window != null ? m_Window.inspectedDirectorInternal : null;
            return dir != null ? dir.time : m_CurrentTime;
        }

        public void SetCurrentTime(double time, Context context = Context.Local)
        {
            m_CurrentTime = Math.Max(0.0, time);
            var dir = m_Window != null ? m_Window.inspectedDirectorInternal : null;
            if (dir != null)
                dir.time = m_CurrentTime;
        }

        public int GetCurrentFrame(Context context = Context.Local)
        {
            return (int)Math.Round(GetCurrentTime(context) * FrameRate);
        }

        public void SetCurrentFrame(int frame, Context context = Context.Local)
        {
            SetCurrentTime(Math.Max(0, frame) / FrameRate, context);
        }

        public void Play()
        {
            m_IsPlaying = true;
            var dir = m_Window != null ? m_Window.inspectedDirectorInternal : null;
            if (dir != null)
                dir.Play();
        }

        public void Pause()
        {
            m_IsPlaying = false;
            var dir = m_Window != null ? m_Window.inspectedDirectorInternal : null;
            if (dir != null)
                dir.Pause();
        }

        public void NextFrame()
        {
            SetCurrentFrame(GetCurrentFrame() + 1);
        }

        public void PreviousFrame()
        {
            SetCurrentFrame(Math.Max(0, GetCurrentFrame() - 1));
        }

        public void GoToFirstFrame()
        {
            SetCurrentTime(0.0);
        }

        public void GoToLastFrame()
        {
            var asset = m_Window != null ? m_Window.inspectedAssetInternal : null;
            SetCurrentTime(asset != null ? asset.duration : 0.0);
        }

        internal bool IsPlayingInternal => m_IsPlaying;
    }

    public static class AnimationTrackExtensions
    {
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<AnimationTrack, object> s_RecordingTracks =
            new System.Runtime.CompilerServices.ConditionalWeakTable<AnimationTrack, object>();
        private static readonly object s_Marker = new object();

        public static bool CanStartRecording(this AnimationTrack track)
        {
            return track != null && !track.lockedInHierarchy && !track.mutedInHierarchy;
        }

        public static bool IsRecording(this AnimationTrack track)
        {
            return track != null && s_RecordingTracks.TryGetValue(track, out _);
        }

        public static bool StartRecording(this AnimationTrack track)
        {
            if (!CanStartRecording(track))
                return false;
            s_RecordingTracks.Remove(track);
            s_RecordingTracks.Add(track, s_Marker);
            return true;
        }

        public static void StopRecording(this AnimationTrack track)
        {
            if (track != null)
                s_RecordingTracks.Remove(track);
        }
    }

    public static class TrackExtensions
    {
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<TrackAsset, object> s_CollapsedTracks =
            new System.Runtime.CompilerServices.ConditionalWeakTable<TrackAsset, object>();
        private static readonly object s_Marker = new object();

        public static bool IsCollapsed(this TrackAsset track)
        {
            return track != null && s_CollapsedTracks.TryGetValue(track, out _);
        }

        public static void SetCollapsed(this TrackAsset track, bool collapsed)
        {
            if (track == null)
                return;
            s_CollapsedTracks.Remove(track);
            if (collapsed)
                s_CollapsedTracks.Add(track, s_Marker);
        }

        public static bool IsVisibleInHierarchy(this TrackAsset track)
        {
            if (track == null)
                return false;
            var parent = track.parent as TrackAsset;
            while (parent != null)
            {
                if (s_CollapsedTracks.TryGetValue(parent, out _))
                    return false;
                parent = parent.parent as TrackAsset;
            }
            return true;
        }
    }

    public static class UndoExtensions
    {
        public static void RegisterTimeline(TimelineAsset asset, string undoTitle)
        {
            if (asset != null)
                Undo.RegisterCompleteObjectUndo(asset, undoTitle ?? "Modify Timeline");
        }

        public static void RegisterCompleteTimeline(TimelineAsset asset, string undoTitle)
        {
            if (asset == null)
                return;
            RegisterTimeline(asset, undoTitle);
            foreach (var track in asset.GetOutputTracks())
                RegisterTrack(track, undoTitle);
            if (asset.markerTrack != null)
                RegisterTrack(asset.markerTrack, undoTitle);
        }

        public static void RegisterTrack(TrackAsset asset, string undoTitle)
        {
            if (asset != null)
                Undo.RegisterCompleteObjectUndo(asset, undoTitle ?? "Modify Track");
        }

        public static void RegisterTracks(IEnumerable<TrackAsset> tracks, string undoTitle)
        {
            if (tracks == null)
                return;
            foreach (var track in tracks)
                RegisterTrack(track, undoTitle);
        }

        public static void RegisterClip(TimelineClip clip, string undoTitle, bool includePlayableAsset = true)
        {
            if (clip == null)
                return;
            var track = clip.GetParentTrack();
            if (track != null)
                RegisterTrack(track, undoTitle);
            if (includePlayableAsset && clip.asset != null)
                Undo.RegisterCompleteObjectUndo(clip.asset, undoTitle ?? "Modify Clip");
        }

        public static void RegisterClips(IEnumerable<TimelineClip> clips, string name, bool includePlayableAssets = true)
        {
            if (clips == null)
                return;
            foreach (var clip in clips)
                RegisterClip(clip, name, includePlayableAssets);
        }

        public static void RegisterMarker(IMarker marker, string undoTitle)
        {
            if (marker is UnityEngine.Object obj && obj != null)
                Undo.RegisterCompleteObjectUndo(obj, undoTitle ?? "Modify Marker");
            if (marker != null && marker.parent != null)
                RegisterTrack(marker.parent, undoTitle);
        }

        public static void RegisterMarkers(IEnumerable<IMarker> markers, string undoTitle)
        {
            if (markers == null)
                return;
            foreach (var marker in markers)
                RegisterMarker(marker, undoTitle);
        }

        public static void RegisterPlayableAsset(PlayableAsset asset, string undoTitle)
        {
            if (asset != null)
                Undo.RegisterCompleteObjectUndo(asset, undoTitle ?? "Modify PlayableAsset");
        }

        public static void RegisterContext(ActionContext context, string undoTitle)
        {
            if (context.timeline != null)
                RegisterTimeline(context.timeline, undoTitle);
            if (context.tracks != null)
                RegisterTracks(context.tracks, undoTitle);
            if (context.clips != null)
                RegisterClips(context.clips, undoTitle);
            if (context.markers != null)
                RegisterMarkers(context.markers, undoTitle);
        }
    }
}
