// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace UnityEditor.Recorder.Timeline
{
    [DisplayName("Recorder Clip")]
    public class RecorderClip : PlayableAsset, ITimelineClipAsset, ISerializationCallbackReceiver
    {
        [SerializeField]
        public RecorderSettings settings;

        public RecorderClip()
        {
        }

        public ClipCaps clipCaps => ClipCaps.None;

        public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
        {
            var playable = ScriptPlayable<RecorderPlayableBehaviour>.Create(graph);
            var behaviour = playable.GetBehaviour();

            float frameRate = 30.0f;
            if (owner != null)
            {
                var director = owner.GetComponent<PlayableDirector>();
                if (director != null && director.playableAsset is TimelineAsset timelineAsset &&
                    timelineAsset.editorSettings.frameRate > 0.0)
                {
                    frameRate = (float)timelineAsset.editorSettings.frameRate;
                }
            }

            behaviour.Initialize(settings, frameRate);
            return playable;
        }

        public void OnBeforeSerialize()
        {
        }

        public void OnAfterDeserialize()
        {
        }

        public void OnDestroy()
        {
            if (settings == null)
                return;

            string assetPath = AssetDatabase.GetAssetPath(this);
            if (string.IsNullOrEmpty(assetPath))
                return;

            // Only destroy sub-asset settings if no other RecorderClip in the same Timeline asset references it.
            var allAssets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            for (int i = 0; i < allAssets.Length; i++)
            {
                if (allAssets[i] is RecorderClip other && other != this && ReferenceEquals(other.settings, settings))
                    return;
            }

            string settingsPath = AssetDatabase.GetAssetPath(settings);
            if (string.Equals(assetPath, settingsPath, StringComparison.Ordinal))
            {
                UnityHelpers.Destroy(settings, allowDestroyingAssets: true);
                settings = null;
            }
        }
    }
}
