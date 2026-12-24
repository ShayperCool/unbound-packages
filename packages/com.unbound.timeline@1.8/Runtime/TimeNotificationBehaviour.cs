// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using UnityEngine.Playables;

namespace UnityEngine.Timeline
{
    public class TimeNotificationBehaviour : PlayableBehaviour
    {
        private struct NotificationEntry
        {
            public double time;
            public INotification payload;
            public bool notificationFired;
            public NotificationFlags flags;

            public bool triggerInEditMode => (flags & NotificationFlags.TriggerInEditMode) != 0;
            public bool retroactive => (flags & NotificationFlags.Retroactive) != 0;
            public bool triggerOnce => (flags & NotificationFlags.TriggerOnce) != 0;
        }

        private readonly List<NotificationEntry> m_Notifications = new List<NotificationEntry>();
        private double m_PreviousTime;
        private bool m_NeedSortNotifications;
        private bool m_FirstFrame = true;
        private Playable m_TimeSource;
        private DirectorWrapMode m_LoopMode = DirectorWrapMode.None;
        private double m_Duration = double.MaxValue;
        private bool m_HasSyncedTimeSourceFlags;
        private bool m_SyncedTimeSourceSought;
        private bool m_SyncedTimeSourceLooped;

        public Playable timeSource
        {
            set => m_TimeSource = value;
        }

        internal void SetTimeSourceFlags(bool seekOccurred, bool timeLooped)
        {
            m_HasSyncedTimeSourceFlags = true;
            m_SyncedTimeSourceSought = seekOccurred;
            m_SyncedTimeSourceLooped = timeLooped;
        }

        public static ScriptPlayable<TimeNotificationBehaviour> Create(
            PlayableGraph graph,
            double duration,
            DirectorWrapMode loopMode)
        {
            var playable = ScriptPlayable<TimeNotificationBehaviour>.Create(graph);
            playable.SetDuration(duration);
            playable.SetTimeWrapMode(loopMode);
            var behaviour = playable.GetBehaviour();
            behaviour.m_Duration = duration;
            behaviour.m_LoopMode = loopMode;
            return playable;
        }

        public void AddNotification(
            double time,
            INotification payload,
            NotificationFlags flags = NotificationFlags.Retroactive)
        {
            if (payload == null)
                return;

            m_Notifications.Add(new NotificationEntry
            {
                time = Math.Max(0.0, time),
                payload = payload,
                notificationFired = false,
                flags = flags
            });
            m_NeedSortNotifications = true;
        }

        public override void OnGraphStart(Playable playable)
        {
            SortNotifications();
            m_FirstFrame = true;
            m_PreviousTime = 0.0;
            m_HasSyncedTimeSourceFlags = false;
            m_SyncedTimeSourceSought = false;
            m_SyncedTimeSourceLooped = false;

            int count = m_Notifications.Count;
            for (int i = 0; i < count; i++)
            {
                var entry = m_Notifications[i];
                entry.notificationFired = false;
                m_Notifications[i] = entry;
            }
        }

        public override void OnBehaviourPause(Playable playable, FrameData info)
        {
            if (!playable.IsDone())
                return;

            if (info.evaluationType == FrameData.EvaluationType.Evaluate)
                return;

            int count = m_Notifications.Count;
            if (count == 0)
                return;

            if (m_NeedSortNotifications)
                SortNotifications();

            double currentTime = GetCurrentTime(playable);
            TriggerNotificationsInRange(m_PreviousTime, currentTime, info, playable, false);
            m_PreviousTime = currentTime;
        }

        public override void PrepareFrame(Playable playable, FrameData info)
        {
            double currentTime = GetCurrentTime(playable);
            bool hasSynced = m_HasSyncedTimeSourceFlags;
            bool syncedSought = m_SyncedTimeSourceSought;
            bool syncedLooped = m_SyncedTimeSourceLooped;
            m_HasSyncedTimeSourceFlags = false;

            // Scrubbing / manual Evaluate() must never fire playback notifications,
            // and must sync m_PreviousTime so subsequent resume does not fire skipped non-retroactive markers.
            if (info.evaluationType == FrameData.EvaluationType.Evaluate)
            {
                m_PreviousTime = currentTime;
                return;
            }

            int count = m_Notifications.Count;
            if (count == 0)
            {
                m_PreviousTime = currentTime;
                return;
            }

            if (m_NeedSortNotifications)
                SortNotifications();

            bool useTimeSource = m_TimeSource.IsValid();
            DirectorWrapMode wrapMode = useTimeSource ? m_TimeSource.GetTimeWrapMode() : m_LoopMode;
            double duration = useTimeSource ? m_TimeSource.GetDuration() : m_Duration;
            double expectedDelta = Math.Max(0.0, info.deltaTime * info.effectiveSpeed);
            double jumpTol = Math.Max(1e-3, expectedDelta * 0.5);

            bool sourceSought;
            bool sourceLooped;

            if (useTimeSource)
            {
                if (hasSynced)
                {
                    sourceSought = syncedSought;
                    sourceLooped = !sourceSought && syncedLooped;
                }
                else
                {
                    // External timeSource without TimelinePlayable flag forwarding:
                    // never read playable's own clock flags; infer wrap vs seek with target verification.
                    bool validDuration = duration > 0.0 && !double.IsInfinity(duration);
                    bool wrappedTargetMatches = validDuration &&
                        m_PreviousTime + expectedDelta + 1e-3 >= duration &&
                        Math.Abs(currentTime - ((m_PreviousTime + expectedDelta) % duration)) <= jumpTol;
                    sourceLooped = wrapMode == DirectorWrapMode.Loop &&
                        currentTime < m_PreviousTime &&
                        wrappedTargetMatches;
                    sourceSought = !sourceLooped &&
                        (currentTime < m_PreviousTime || Math.Abs((currentTime - m_PreviousTime) - expectedDelta) > jumpTol);
                }
            }
            else
            {
                sourceSought = info.seekOccurred;
                bool crossedDuration = duration > 0.0 && !double.IsInfinity(duration) &&
                    (m_PreviousTime + expectedDelta + 1e-3 >= duration);
                sourceLooped = !sourceSought &&
                    (info.timeLooped || (wrapMode == DirectorWrapMode.Loop && currentTime < m_PreviousTime && crossedDuration));
            }

            if (m_FirstFrame)
            {
                m_FirstFrame = false;
                double deltaFromPrev = currentTime - m_PreviousTime;
                bool firstFrameAdvancedSmoothly = !sourceSought &&
                    deltaFromPrev >= 0.0 &&
                    deltaFromPrev <= expectedDelta + 1e-4;

                if (firstFrameAdvancedSmoothly)
                {
                    TriggerNotificationsInRange(m_PreviousTime, currentTime, info, playable, true);
                }
                else
                {
                    // Initial seek / initialTime > 0: fire only retroactive entries (or exact timestamp match) <= currentTime
                    for (int i = 0; i < count; i++)
                    {
                        var entry = m_Notifications[i];
                        if (entry.time > currentTime)
                            break;
                        if (entry.triggerOnce && entry.notificationFired)
                            continue;

                        if (entry.retroactive || entry.time == currentTime)
                            TriggerNotification(playable, info, i, entry);
                    }
                }
                m_PreviousTime = currentTime;
                return;
            }

            if (sourceLooped)
            {
                // Wrapped around: finish previous loop tail (m_PreviousTime, duration], then start [0, currentTime]
                TriggerNotificationsInRange(m_PreviousTime, duration, info, playable, false);
                TriggerNotificationsInRange(0.0, currentTime, info, playable, true);
                m_PreviousTime = currentTime;
                return;
            }

            // Detect explicit seek or discontinuous time jump (forward or backward)
            double actualDelta = currentTime - m_PreviousTime;
            bool jumpedForward = actualDelta > expectedDelta + jumpTol;
            bool sought = sourceSought || currentTime < m_PreviousTime || jumpedForward;

            if (sought)
            {
                // On a backward seek, scan from 0; on a forward seek, only scan entries strictly after m_PreviousTime
                // so already-passed retroactive markers do not fire a second time.
                int startIndex = currentTime >= m_PreviousTime ? FindFirstIndex(m_PreviousTime, false) : 0;
                for (int i = startIndex; i < count; i++)
                {
                    var entry = m_Notifications[i];
                    if (entry.time > currentTime)
                        break;
                    if (entry.triggerOnce && entry.notificationFired)
                        continue;

                    if (entry.retroactive || entry.time == currentTime)
                        TriggerNotification(playable, info, i, entry);
                }
            }
            else if (currentTime > m_PreviousTime)
            {
                TriggerNotificationsInRange(m_PreviousTime, currentTime, info, playable, false);
            }

            m_PreviousTime = currentTime;
        }

        private double GetCurrentTime(Playable playable)
        {
            return m_TimeSource.IsValid() ? m_TimeSource.GetTime() : playable.GetTime();
        }

        private int FindFirstIndex(double start, bool inclusive)
        {
            int lo = 0;
            int hi = m_Notifications.Count;
            while (lo < hi)
            {
                int mid = lo + ((hi - lo) >> 1);
                double t = m_Notifications[mid].time;
                if (inclusive ? (t < start) : (t <= start))
                    lo = mid + 1;
                else
                    hi = mid;
            }
            return lo;
        }

        private void TriggerNotificationsInRange(
            double start,
            double end,
            FrameData info,
            Playable playable,
            bool checkStartInclusive)
        {
            int count = m_Notifications.Count;
            if (count == 0 || end < start)
                return;

            int startIndex = FindFirstIndex(start, checkStartInclusive);
            for (int i = startIndex; i < count; i++)
            {
                var entry = m_Notifications[i];
                if (entry.time > end)
                    break;

                if (!entry.triggerOnce || !entry.notificationFired)
                {
                    TriggerNotification(playable, info, i, entry);
                }
            }
        }

        private void TriggerNotification(Playable playable, FrameData info, int index, NotificationEntry entry)
        {
            if (entry.payload == null)
                return;
            if (!Application.isPlaying && !entry.triggerInEditMode)
                return;

            info.output.PushNotification(playable, entry.payload);
            entry.notificationFired = true;
            m_Notifications[index] = entry;
        }

        private void SortNotifications()
        {
            m_NeedSortNotifications = false;
            // In-place insertion sort: 0 B allocation, preserves insertion order for equal times
            int count = m_Notifications.Count;
            for (int i = 1; i < count; i++)
            {
                var key = m_Notifications[i];
                int j = i - 1;
                while (j >= 0 && m_Notifications[j].time > key.time)
                {
                    m_Notifications[j + 1] = m_Notifications[j];
                    j--;
                }
                m_Notifications[j + 1] = key;
            }
        }
    }
}
