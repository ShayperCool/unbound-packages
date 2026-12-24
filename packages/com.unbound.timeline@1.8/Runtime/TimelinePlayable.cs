// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using UnityEngine.Animations;
using UnityEngine.Audio;
using UnityEngine.Playables;

namespace UnityEngine.Timeline
{
    public class TimelinePlayable : PlayableBehaviour
    {
        private struct CompiledClip
        {
            public TimelineClip Clip;
            public Playable Playable;
            public double EffectiveStart;
            public double EffectiveEnd;
            public double MaxEndUpToHere;
            public int InputIndex;
            public double LastSpeed;
            public float LastWeight;
            public bool IsActive;
        }

        private sealed class CompiledTrack
        {
            public Playable Mixer;
            public CompiledClip[] Clips;
            public int[] ActiveIndices;
            public int ActiveCount;
            public int[] NextActiveIndices;
            public float[] NextWeights;
            public int LastCursor;
            public Playable InfinitePlayable;
            public double InfiniteTimeOffset;
            public double InfiniteClipLength;
            public TimelineClip.ClipExtrapolation InfinitePreExtrap;
            public TimelineClip.ClipExtrapolation InfinitePostExtrap;
            public bool InfiniteActive;
        }

        private static readonly Comparison<TimelineClip> s_CompareClipsByStart =
            (a, b) => a.start.CompareTo(b.start);

        private static readonly Comparison<CompiledClip> s_CompareCompiledByEffectiveStart =
            (a, b) => a.EffectiveStart.CompareTo(b.EffectiveStart);

        private CompiledTrack[] m_Tracks = Array.Empty<CompiledTrack>();
        private TimeNotificationBehaviour[] m_NotificationBehaviours = Array.Empty<TimeNotificationBehaviour>();
        private static readonly List<INotificationReceiver> s_ReceiverScratch = new List<INotificationReceiver>(4);

        public static ScriptPlayable<TimelinePlayable> Create(
            PlayableGraph graph,
            IEnumerable<TrackAsset> tracks,
            GameObject go,
            bool autoRebalance,
            bool createOutputs)
        {
            if (tracks == null)
                throw new ArgumentNullException(nameof(tracks));

            var playable = ScriptPlayable<TimelinePlayable>.Create(graph);
            playable.SetTraversalMode(PlayableTraversalMode.Passthrough);
            playable.GetBehaviour().Compile(graph, playable, tracks, go, autoRebalance, createOutputs);
            return playable;
        }

        public void Compile(
            PlayableGraph graph,
            Playable timelinePlayable,
            IEnumerable<TrackAsset> tracks,
            GameObject go,
            bool autoRebalance,
            bool createOutputs)
        {
            if (tracks == null)
                throw new ArgumentNullException(nameof(tracks));

            timelinePlayable.SetTraversalMode(PlayableTraversalMode.Passthrough);

            var compiledList = new List<CompiledTrack>();
            var notifList = new List<TimeNotificationBehaviour>();
            int portIndex = 0;

            PlayableDirector director = go != null ? go.GetComponent<PlayableDirector>() : null;
            DirectorWrapMode wrapMode = director != null ? director.extrapolationMode : DirectorWrapMode.None;
            double timelineDuration = director != null && director.playableAsset != null
                ? director.playableAsset.duration
                : double.MaxValue;

            foreach (var track in tracks)
            {
                if (track == null || track.mutedInHierarchy)
                    continue;

                if (track is GroupTrack)
                    continue;

                Playable trackRoot = CompileTrackGraph(
                    graph,
                    timelinePlayable,
                    track,
                    go,
                    wrapMode,
                    timelineDuration,
                    compiledList,
                    notifList);

                if (!trackRoot.IsValid())
                    continue;

                int port = portIndex++;
                if (timelinePlayable.GetInputCount() <= port)
                    timelinePlayable.SetInputCount(port + 1);
                if (timelinePlayable.GetOutputCount() <= port)
                    timelinePlayable.SetOutputCount(port + 1);

                graph.Connect(trackRoot, 0, timelinePlayable, port);
                timelinePlayable.SetInputWeight(port, 1f);

                if (createOutputs)
                {
                    CreateOutputForTrack(graph, timelinePlayable, port, track, go);
                }

                // If an AnimationTrack or AudioTrack also carries markers, attach a single companion notification output
                if ((track is AnimationTrack || track is AudioTrack) && track.supportsNotifications && track.GetMarkerCount() > 0)
                {
                    var notifPlayable = CreateTrackNotificationPlayable(graph, timelinePlayable, track, timelineDuration, wrapMode, notifList);
                    if (notifPlayable.IsValid())
                    {
                        int notifPort = portIndex++;
                        if (timelinePlayable.GetInputCount() <= notifPort)
                            timelinePlayable.SetInputCount(notifPort + 1);
                        if (timelinePlayable.GetOutputCount() <= notifPort)
                            timelinePlayable.SetOutputCount(notifPort + 1);
                        graph.Connect(notifPlayable, 0, timelinePlayable, notifPort);
                        timelinePlayable.SetInputWeight(notifPort, 1f);
                        if (createOutputs)
                        {
                            var notifOutput = ScriptPlayableOutput.Create(graph, track.name + " (Markers)");
                            notifOutput.SetReferenceObject(track);
                            notifOutput.SetSourcePlayable(timelinePlayable, notifPort);
                        }
                    }
                }
            }

            m_Tracks = compiledList.Count > 0 ? compiledList.ToArray() : Array.Empty<CompiledTrack>();
            m_NotificationBehaviours = notifList.Count > 0 ? notifList.ToArray() : Array.Empty<TimeNotificationBehaviour>();
        }

        private static Playable CompileTrackGraph(
            PlayableGraph graph,
            Playable timelinePlayable,
            TrackAsset track,
            GameObject go,
            DirectorWrapMode wrapMode,
            double timelineDuration,
            List<CompiledTrack> compiledList,
            List<TimeNotificationBehaviour> notifList)
        {
            Playable mainPlayable = CompileSingleTrackPlayable(graph, track, go, compiledList);

            // Handle sub-tracks for ILayerable tracks (e.g., AnimationTrack override layers) and base avatarMask
            if (track is ILayerable layerable)
            {
                var childTracks = track.GetChildTracksListInternal();
                List<TrackAsset> activeChildren = null;
                for (int i = 0; i < childTracks.Count; i++)
                {
                    var child = childTracks[i];
                    if (child != null && !child.mutedInHierarchy)
                    {
                        if (activeChildren == null)
                            activeChildren = new List<TrackAsset>();
                        activeChildren.Add(child);
                    }
                }

                AnimationTrack baseAnimTrack = track as AnimationTrack;
                bool hasBaseMask = baseAnimTrack != null && baseAnimTrack.applyAvatarMask && baseAnimTrack.avatarMask != null;
                bool hasChildren = activeChildren != null && activeChildren.Count > 0;

                if (hasChildren || hasBaseMask)
                {
                    int layerCount = 1 + (hasChildren ? activeChildren.Count : 0);
                    Playable layerMixer = layerable.CreateLayerMixer(graph, go, layerCount);
                    if (mainPlayable.IsValid())
                    {
                        graph.Connect(mainPlayable, 0, layerMixer, 0);
                        layerMixer.SetInputWeight(0, 1f);
                    }

                    bool isAnimLayerMixer = layerMixer.IsPlayableOfType<AnimationLayerMixerPlayable>();
                    AnimationLayerMixerPlayable animLayerMixer = isAnimLayerMixer
                        ? (AnimationLayerMixerPlayable)layerMixer
                        : default;

                    if (isAnimLayerMixer && hasBaseMask)
                    {
                        animLayerMixer.SetLayerMaskFromAvatarMask(0u, baseAnimTrack.avatarMask);
                    }

                    if (hasChildren)
                    {
                        for (int i = 0; i < activeChildren.Count; i++)
                        {
                            var childTrack = activeChildren[i];
                            Playable childPlayable = CompileSingleTrackPlayable(graph, childTrack, go, compiledList);
                            if (childPlayable.IsValid())
                            {
                                int layerIdx = i + 1;
                                graph.Connect(childPlayable, 0, layerMixer, layerIdx);
                                layerMixer.SetInputWeight(layerIdx, 1f);

                                if (isAnimLayerMixer && childTrack is AnimationTrack childAnim &&
                                    childAnim.applyAvatarMask && childAnim.avatarMask != null)
                                {
                                    animLayerMixer.SetLayerMaskFromAvatarMask((uint)layerIdx, childAnim.avatarMask);
                                }
                            }
                        }
                    }

                    mainPlayable = layerMixer;
                }
            }

            // Attach TimeNotificationBehaviour for non-Animation/Audio tracks that have markers
            // (AnimationTrack and AudioTrack markers are attached as a companion ScriptPlayableOutput in Compile)
            if (track.supportsNotifications && track.GetMarkerCount() > 0 && !(track is AnimationTrack) && !(track is AudioTrack))
            {
                var notifPlayable = CreateTrackNotificationPlayable(graph, timelinePlayable, track, timelineDuration, wrapMode, notifList);
                if (notifPlayable.IsValid())
                {
                    if (!mainPlayable.IsValid() || track is MarkerTrack)
                    {
                        mainPlayable = notifPlayable;
                    }
                    else
                    {
                        var combiner = Playable.Create(graph, 2);
                        graph.Connect(mainPlayable, 0, combiner, 0);
                        combiner.SetInputWeight(0, 1f);
                        graph.Connect(notifPlayable, 0, combiner, 1);
                        combiner.SetInputWeight(1, 1f);
                        mainPlayable = combiner;
                    }
                }
            }

            return mainPlayable;
        }

        private static Playable CompileSingleTrackPlayable(
            PlayableGraph graph,
            TrackAsset track,
            GameObject go,
            List<CompiledTrack> compiledList)
        {
            if (track is MarkerTrack)
            {
                return Playable.Null;
            }

            // AnimationTrack infinite clip mode
            if (track is AnimationTrack animTrack && !animTrack.inClipMode && animTrack.infiniteClip != null)
            {
                var mixer = track.CreateTrackMixer(graph, go, 1);
                var clipPlayable = AnimationClipPlayable.Create(graph, animTrack.infiniteClip);
                clipPlayable.SetApplyFootIK(animTrack.infiniteClipApplyFootIK);
                clipPlayable.SetRemoveStartOffset(animTrack.infiniteClipRemoveOffset);
                if (animTrack.infiniteClipLoop != AnimationPlayableAsset.LoopMode.UseSourceAsset)
                {
                    clipPlayable.SetOverrideLoopTime(true);
                    clipPlayable.SetLoopTime(animTrack.infiniteClipLoop == AnimationPlayableAsset.LoopMode.On);
                }

                Playable clipBranch = clipPlayable;
                if (animTrack.infiniteClipOffsetPosition != Vector3.zero || animTrack.infiniteClipOffsetEulerAngles != Vector3.zero)
                {
                    var infOffset = AnimationOffsetPlayable.Create(
                        graph,
                        animTrack.infiniteClipOffsetPosition,
                        animTrack.infiniteClipOffsetRotation,
                        1);
                    infOffset.SetPropagateSetTime(true);
                    graph.Connect(clipPlayable, 0, infOffset, 0);
                    infOffset.SetInputWeight(0, 1f);
                    clipBranch = infOffset;
                }

                graph.Connect(clipBranch, 0, mixer, 0);
                mixer.SetInputWeight(0, 0f);
                clipPlayable.Pause();

                Playable trackOutput = WrapTrackOffsetIfNeeded(graph, animTrack, mixer);

                compiledList.Add(new CompiledTrack
                {
                    Mixer = mixer,
                    Clips = Array.Empty<CompiledClip>(),
                    ActiveIndices = Array.Empty<int>(),
                    NextActiveIndices = Array.Empty<int>(),
                    NextWeights = Array.Empty<float>(),
                    InfinitePlayable = clipPlayable,
                    InfiniteTimeOffset = animTrack.infiniteClipTimeOffset,
                    InfiniteClipLength = animTrack.infiniteClip.length,
                    InfinitePreExtrap = animTrack.infiniteClipPreExtrapolation,
                    InfinitePostExtrap = animTrack.infiniteClipPostExtrapolation,
                    InfiniteActive = false
                });
                return trackOutput;
            }

            var rawClips = track.GetClipsListInternal();
            int clipCount = rawClips.Count;

            var sortedClips = new List<TimelineClip>(clipCount);
            for (int i = 0; i < clipCount; i++)
            {
                if (rawClips[i] != null)
                    sortedClips.Add(rawClips[i]);
            }
            sortedClips.Sort(s_CompareClipsByStart);

            // Recompute blend durations and extrapolation gap windows across sorted clips
            UpdateClipBlendsAndExtrapolation(sortedClips);

            int count = sortedClips.Count;
            var trackMixer = track.CreateTrackMixer(graph, go, count);
            if (!trackMixer.IsValid())
                return Playable.Null;

            Playable rootOut = track is AnimationTrack animTr
                ? WrapTrackOffsetIfNeeded(graph, animTr, trackMixer)
                : trackMixer;

            if (count == 0)
                return rootOut;

            var compiledClips = new CompiledClip[count];

            for (int i = 0; i < count; i++)
            {
                var clip = sortedClips[i];
                var clipPlayable = track.CreateClipPlayableInternal(graph, go, clip);
                if (clipPlayable.IsValid())
                {
                    graph.Connect(clipPlayable, 0, trackMixer, i);
                    trackMixer.SetInputWeight(i, 0f);
                    clipPlayable.Pause();
                }

                double effStart = clip.extrapolatedStart;
                double effDur = clip.extrapolatedDuration;
                double effEnd = double.IsPositiveInfinity(effDur) ? double.PositiveInfinity : effStart + effDur;

                compiledClips[i] = new CompiledClip
                {
                    Clip = clip,
                    Playable = clipPlayable,
                    EffectiveStart = effStart,
                    EffectiveEnd = effEnd,
                    MaxEndUpToHere = effEnd,
                    InputIndex = i,
                    LastSpeed = double.NaN,
                    LastWeight = 0f,
                    IsActive = false
                };
            }

            // Sort compiledClips by EffectiveStart so FindRightmostStartLE binary search and MaxEndUpToHere pruning are exact
            Array.Sort(compiledClips, s_CompareCompiledByEffectiveStart);

            double runningMaxEnd = double.NegativeInfinity;
            for (int i = 0; i < count; i++)
            {
                if (compiledClips[i].EffectiveEnd > runningMaxEnd)
                    runningMaxEnd = compiledClips[i].EffectiveEnd;
                compiledClips[i].MaxEndUpToHere = runningMaxEnd;
            }

            compiledList.Add(new CompiledTrack
            {
                Mixer = trackMixer,
                Clips = compiledClips,
                ActiveIndices = new int[count],
                ActiveCount = 0,
                NextActiveIndices = new int[count],
                NextWeights = new float[count],
                LastCursor = 0
            });

            return rootOut;
        }

        private static Playable WrapTrackOffsetIfNeeded(PlayableGraph graph, AnimationTrack animTrack, Playable mixer)
        {
            if (animTrack.trackOffset != TrackOffset.Auto &&
                (animTrack.position != Vector3.zero || animTrack.eulerAngles != Vector3.zero))
            {
                var offsetPlayable = AnimationOffsetPlayable.Create(graph, animTrack.position, animTrack.rotation, 1);
                graph.Connect(mixer, 0, offsetPlayable, 0);
                offsetPlayable.SetInputWeight(0, 1f);
                return offsetPlayable;
            }
            return mixer;
        }

        internal static void UpdateClipBlendsAndExtrapolation(List<TimelineClip> sortedClips)
        {
            int count = sortedClips.Count;
            for (int i = 0; i < count; i++)
            {
                sortedClips[i].blendInDuration = -1.0;
                sortedClips[i].blendOutDuration = -1.0;
            }

            for (int i = 0; i < count - 1; i++)
            {
                var prev = sortedClips[i];
                var next = sortedClips[i + 1];
                if (next.start < prev.end)
                {
                    double overlap = Math.Min(prev.end, next.end) - next.start;
                    if (overlap > 0.0)
                    {
                        prev.blendOutDuration = overlap;
                        next.blendInDuration = overlap;
                    }
                }
            }

            // Recompute pre/post extrapolation windows between adjacent clips
            for (int i = 0; i < count; i++)
            {
                var clip = sortedClips[i];

                if (clip.preExtrapolationMode == TimelineClip.ClipExtrapolation.None)
                {
                    clip.preExtrapolationTime = 0.0;
                }
                else
                {
                    if (i == 0)
                    {
                        clip.preExtrapolationTime = Math.Max(0.0, clip.start);
                    }
                    else
                    {
                        var prev = sortedClips[i - 1];
                        if (prev.postExtrapolationMode != TimelineClip.ClipExtrapolation.None)
                            clip.preExtrapolationTime = 0.0;
                        else
                            clip.preExtrapolationTime = Math.Max(0.0, clip.start - prev.end);
                    }
                }

                if (clip.postExtrapolationMode == TimelineClip.ClipExtrapolation.None)
                {
                    clip.postExtrapolationTime = 0.0;
                }
                else
                {
                    if (i == count - 1)
                    {
                        clip.postExtrapolationTime = double.PositiveInfinity;
                    }
                    else
                    {
                        var next = sortedClips[i + 1];
                        clip.postExtrapolationTime = Math.Max(0.0, next.start - clip.end);
                    }
                }
            }
        }

        private static ScriptPlayable<TimeNotificationBehaviour> CreateTrackNotificationPlayable(
            PlayableGraph graph,
            Playable timelinePlayable,
            TrackAsset track,
            double duration,
            DirectorWrapMode wrapMode,
            List<TimeNotificationBehaviour> notifList)
        {
            // Keep notifPlayable's own clock unbounded so it never loops/finishes out of phase with timelinePlayable;
            // timelinePlayable is its timeSource and forwards its authoritative seek/loop flags in PrepareFrame.
            var notifPlayable = TimeNotificationBehaviour.Create(graph, double.MaxValue, DirectorWrapMode.None);
            var behaviour = notifPlayable.GetBehaviour();
            behaviour.timeSource = timelinePlayable;
            notifList.Add(behaviour);

            var markers = track.GetMarkerListInternal();
            int count = markers.Count;
            for (int i = 0; i < count; i++)
            {
                var marker = markers[i];
                if (marker is INotification notification)
                {
                    NotificationFlags flags = NotificationFlags.Retroactive;
                    if (marker is INotificationOptionProvider provider)
                        flags = provider.flags;
                    behaviour.AddNotification(marker.time, notification, flags);
                }
            }

            return notifPlayable;
        }

        private static void CreateOutputForTrack(
            PlayableGraph graph,
            Playable timelinePlayable,
            int port,
            TrackAsset track,
            GameObject go)
        {
            if (track is AnimationTrack)
            {
                var output = AnimationPlayableOutput.Create(graph, track.name, null);
                output.SetReferenceObject(track);
                output.SetSourcePlayable(timelinePlayable, port);
            }
            else if (track is AudioTrack)
            {
                var output = AudioPlayableOutput.Create(graph, track.name, null);
                output.SetReferenceObject(track);
                output.SetSourcePlayable(timelinePlayable, port);
            }
            else
            {
                var output = ScriptPlayableOutput.Create(graph, track.name);
                output.SetReferenceObject(track);
                output.SetSourcePlayable(timelinePlayable, port);

                // Forward notifications to receivers on the director GameObject for top-level MarkerTrack
                // or any unbound track (no TrackBindingTypeAttribute) that hosts markers.
                bool isTopLevelMarkerTrack = track is MarkerTrack && !(track is SignalTrack);
                bool isUnboundTrackWithMarkers = track.GetMarkerCount() > 0 &&
                    Attribute.GetCustomAttribute(track.GetType(), typeof(TrackBindingTypeAttribute)) == null;
                if ((isTopLevelMarkerTrack || isUnboundTrackWithMarkers) && go != null)
                {
                    s_ReceiverScratch.Clear();
                    try
                    {
                        go.GetComponents(s_ReceiverScratch);
                        for (int i = 0; i < s_ReceiverScratch.Count; i++)
                            output.AddNotificationReceiver(s_ReceiverScratch[i]);
                    }
                    finally
                    {
                        s_ReceiverScratch.Clear();
                    }
                }
            }
        }

        public override void PrepareFrame(Playable playable, FrameData info)
        {
            var notifs = m_NotificationBehaviours;
            int notifCount = notifs.Length;
            if (notifCount > 0)
            {
                bool sought = info.seekOccurred;
                bool looped = info.timeLooped;
                for (int i = 0; i < notifCount; i++)
                    notifs[i].SetTimeSourceFlags(sought, looped);
            }

            double t = playable.GetTime();
            var tracks = m_Tracks;
            int trackCount = tracks.Length;

            for (int ti = 0; ti < trackCount; ti++)
            {
                EvaluateTrack(tracks[ti], t, in info);
            }
        }

        private static void EvaluateTrack(CompiledTrack tr, double t, in FrameData info)
        {
            if (tr.InfinitePlayable.IsValid())
            {
                EvaluateInfiniteClip(tr, t, in info);
            }

            var clips = tr.Clips;
            int count = clips.Length;
            if (count == 0)
                return;

            // Step 1: Locate rightmost clip with EffectiveStart <= t in O(1) amortized / O(log N) worst-case
            int hi = FindRightmostStartLE(clips, count, t, ref tr.LastCursor);

            // Step 2: Walk backwards while MaxEndUpToHere > t to collect all active clips overlapping t
            int nextCount = 0;
            float totalWeight = 0f;
            int[] nextIndices = tr.NextActiveIndices;
            float[] nextWeights = tr.NextWeights;

            for (int i = hi; i >= 0; i--)
            {
                if (clips[i].MaxEndUpToHere <= t)
                    break;

                if (t >= clips[i].EffectiveStart && t < clips[i].EffectiveEnd)
                {
                    var clip = clips[i].Clip;
                    float w;
                    if (t < clip.start || t >= clip.end)
                    {
                        // Inside pre- or post-extrapolation window: full clip weight
                        w = 1f;
                    }
                    else
                    {
                        double rel = t - clip.start;
                        w = clip.EvaluateMixIn(rel) * clip.EvaluateMixOut(rel);
                    }
                    nextIndices[nextCount] = i;
                    nextWeights[nextCount] = w;
                    totalWeight += w;
                    nextCount++;
                }
            }

            // Step 3: Deactivate previously active clips that are NOT in nextIndices
            int prevCount = tr.ActiveCount;
            int[] prevIndices = tr.ActiveIndices;
            for (int pi = 0; pi < prevCount; pi++)
            {
                int idx = prevIndices[pi];
                bool stillActive = false;
                for (int ni = 0; ni < nextCount; ni++)
                {
                    if (nextIndices[ni] == idx)
                    {
                        stillActive = true;
                        break;
                    }
                }
                if (!stillActive)
                {
                    ref var c = ref clips[idx];
                    c.IsActive = false;
                    if (c.LastWeight != 0f)
                    {
                        c.LastWeight = 0f;
                        tr.Mixer.SetInputWeight(c.InputIndex, 0f);
                    }
                    if (c.Playable.IsValid())
                        c.Playable.Pause();
                }
            }

            // Step 4: Activate and update active clips
            bool normalizeBlend = nextCount > 1 && totalWeight > 0f;
            float invTotal = normalizeBlend ? 1f / totalWeight : 1f;
            bool forceSetTime = info.evaluationType == FrameData.EvaluationType.Evaluate ||
                                info.seekOccurred ||
                                info.timeLooped;
            double frameAdvance = info.deltaTime * info.effectiveSpeed;

            for (int ni = 0; ni < nextCount; ni++)
            {
                int idx = nextIndices[ni];
                ref var c = ref clips[idx];
                float w = normalizeBlend ? nextWeights[ni] * invTotal : nextWeights[ni];

                if (c.Playable.IsValid())
                {
                    double scale = c.Clip.timeScale;
                    double localTime = c.Clip.ToLocalTime(t);
                    bool isExtrapolated = t < c.Clip.start || t >= c.Clip.end;

                    if (!c.IsActive)
                    {
                        c.IsActive = true;
                        c.LastSpeed = scale;
                        c.Playable.SetSpeed(scale);
                        c.Playable.SetTime(localTime);
                        c.Playable.Play();
                    }
                    else
                    {
                        bool speedChanged = c.LastSpeed != scale;
                        if (speedChanged)
                        {
                            c.LastSpeed = scale;
                            c.Playable.SetSpeed(scale);
                        }

                        if (forceSetTime || isExtrapolated || speedChanged)
                        {
                            c.Playable.SetTime(localTime);
                        }
                        else
                        {
                            double predictedTime = c.Playable.GetTime() + frameAdvance * scale;
                            if (Math.Abs(predictedTime - localTime) > 1e-4)
                                c.Playable.SetTime(localTime);
                        }
                    }
                }
                else
                {
                    c.IsActive = true;
                }

                if (c.LastWeight != w)
                {
                    c.LastWeight = w;
                    tr.Mixer.SetInputWeight(c.InputIndex, w);
                }
                prevIndices[ni] = idx;
            }

            tr.ActiveCount = nextCount;
        }

        private static void EvaluateInfiniteClip(CompiledTrack tr, double t, in FrameData info)
        {
            double rel = t - tr.InfiniteTimeOffset;
            double len = tr.InfiniteClipLength;
            bool active = true;
            bool isExtrapolated = false;
            double sampleTime = rel;

            if (rel < 0.0)
            {
                if (tr.InfinitePreExtrap == TimelineClip.ClipExtrapolation.None)
                    active = false;
                else
                {
                    isExtrapolated = true;
                    sampleTime = TimelineClip.EvaluateExtrapolation(rel, len, tr.InfinitePreExtrap);
                }
            }
            else if (len > 0.0 && rel > len)
            {
                if (tr.InfinitePostExtrap == TimelineClip.ClipExtrapolation.None)
                    active = false;
                else
                {
                    isExtrapolated = true;
                    sampleTime = TimelineClip.EvaluateExtrapolation(rel, len, tr.InfinitePostExtrap);
                }
            }

            if (active)
            {
                bool forceSetTime = info.evaluationType == FrameData.EvaluationType.Evaluate ||
                                    info.seekOccurred ||
                                    info.timeLooped ||
                                    isExtrapolated;

                if (!tr.InfiniteActive)
                {
                    tr.InfiniteActive = true;
                    tr.InfinitePlayable.SetTime(sampleTime);
                    tr.InfinitePlayable.Play();
                    tr.Mixer.SetInputWeight(0, 1f);
                }
                else if (forceSetTime)
                {
                    tr.InfinitePlayable.SetTime(sampleTime);
                }
                else
                {
                    double predictedTime = tr.InfinitePlayable.GetTime() + info.deltaTime * info.effectiveSpeed;
                    if (Math.Abs(predictedTime - sampleTime) > 1e-4)
                        tr.InfinitePlayable.SetTime(sampleTime);
                }
            }
            else if (tr.InfiniteActive)
            {
                tr.InfiniteActive = false;
                tr.Mixer.SetInputWeight(0, 0f);
                tr.InfinitePlayable.Pause();
            }
        }

        private static int FindRightmostStartLE(CompiledClip[] clips, int count, double t, ref int cursor)
        {
            if (t < clips[0].EffectiveStart)
                return -1;

            // Fast O(1) cursor check for sequential playback
            int c = cursor;
            if (c >= 0 && c < count)
            {
                if (clips[c].EffectiveStart <= t)
                {
                    if (c + 1 == count || clips[c + 1].EffectiveStart > t)
                        return c;
                    if (c + 1 < count && clips[c + 1].EffectiveStart <= t &&
                        (c + 2 == count || clips[c + 2].EffectiveStart > t))
                    {
                        cursor = c + 1;
                        return c + 1;
                    }
                }
            }

            // Binary search: largest index lo such that clips[lo].EffectiveStart <= t
            int lo = 0;
            int hi = count - 1;
            while (lo < hi)
            {
                int mid = lo + ((hi - lo + 1) >> 1);
                if (clips[mid].EffectiveStart <= t)
                    lo = mid;
                else
                    hi = mid - 1;
            }
            cursor = lo;
            return lo;
        }
    }
}
