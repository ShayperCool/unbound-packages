// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;

namespace UnityEngine.Timeline
{
    public static class TimelineClipExtensions
    {
        public static void MoveToTrack(this TimelineClip clip, TrackAsset destinationTrack)
        {
            if (clip == null)
                throw new ArgumentNullException(nameof(clip));
            if (destinationTrack == null)
                throw new ArgumentNullException(nameof(destinationTrack));

            var sourceTrack = clip.GetParentTrack();
            if (sourceTrack == destinationTrack)
                return;

            if (clip.asset != null && !destinationTrack.CanAcceptClipType(clip.asset.GetType()))
                throw new InvalidOperationException(
                    $"Track '{destinationTrack.name}' ({destinationTrack.GetType().Name}) cannot accept clip asset of type '{clip.asset.GetType().Name}'.");

            clip.SetParentTrack_Internal(destinationTrack);
        }

        public static bool TryMoveToTrack(this TimelineClip clip, TrackAsset destinationTrack)
        {
            if (clip == null || destinationTrack == null)
                return false;

            var sourceTrack = clip.GetParentTrack();
            if (sourceTrack == destinationTrack)
                return true;

            if (clip.asset != null && !destinationTrack.CanAcceptClipType(clip.asset.GetType()))
                return false;

            clip.SetParentTrack_Internal(destinationTrack);
            return true;
        }
    }

    public static class TrackAssetExtensions
    {
        public static GroupTrack GetGroup(this TrackAsset asset)
        {
            if (asset == null)
                return null;
            return asset.parent as GroupTrack;
        }

        public static void SetGroup(this TrackAsset asset, GroupTrack group)
        {
            if (asset == null || asset == group)
                return;
            if (asset.parent == group)
                return;

            var timeline = asset.timelineAsset;
            if (group != null && timeline != null && group.timelineAsset != timeline)
                throw new InvalidOperationException("Target GroupTrack belongs to a different TimelineAsset.");

            if (asset.parent is TrackAsset oldParentTrack)
                oldParentTrack.RemoveChildInternal(asset);
            else if (timeline != null)
                timeline.RemoveRootTrackInternal(asset);

            if (group != null)
            {
                group.AddChildInternal(asset);
            }
            else if (timeline != null)
            {
                timeline.AddRootTrackInternal(asset);
            }
            else
            {
                asset.parent = null;
            }

            if (timeline != null)
                timeline.InvalidateCaches();
        }
    }
}
