// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using UnityEditor.Timeline;
using UnityEngine.Timeline;

namespace UnityEditor.Recorder.Timeline
{
    [CustomTimelineEditor(typeof(RecorderClip))]
    internal class RecorderClipTimelineEditor : ClipEditor
    {
        public override void OnCreate(TimelineClip clip, TrackAsset track, TimelineClip clonedFrom)
        {
            base.OnCreate(clip, track, clonedFrom);
            if (clip == null || !(clip.asset is RecorderClip recClip))
                return;

            if (clonedFrom != null && clonedFrom.asset is RecorderClip srcClip && srcClip.settings != null)
            {
                var dup = UnityEngine.Object.Instantiate(srcClip.settings);
                dup.name = srcClip.settings.name;
                dup.OnAfterDuplicate();
                string path = AssetDatabase.GetAssetPath(recClip);
                if (!string.IsNullOrEmpty(path))
                    AssetDatabase.AddObjectToAsset(dup, recClip);
                recClip.settings = dup;
            }
            else if (recClip.settings == null)
            {
                var movie = RecordersInventory.CreateDefaultRecorderSettings(typeof(MovieRecorderSettings));
                if (movie != null)
                {
                    string path = AssetDatabase.GetAssetPath(recClip);
                    if (!string.IsNullOrEmpty(path))
                        AssetDatabase.AddObjectToAsset(movie, recClip);
                    recClip.settings = movie;
                }
            }
        }

        public override ClipDrawOptions GetClipOptions(TimelineClip clip)
        {
            var opts = base.GetClipOptions(clip);
            if (clip != null && clip.asset is RecorderClip recClip && recClip.settings != null)
            {
                if (recClip.settings.HasErrors())
                    opts.errorText = "Recorder Clip has configuration errors.";
            }
            return opts;
        }
    }
}
