#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace UnityEditor.U2D.Aseprite
{
    internal static class AnimationClipGeneration
    {
        private const float ClipFrameRate = 100f;

        public static List<AnimationClip> Generate(
            AssetImportContext ctx,
            string assetName,
            List<Layer> layers,
            Dictionary<Layer, string> layerTransformPaths,
            Dictionary<string, Sprite> spritesById,
            FrameInfo[] frames,
            List<TagInfo> tags)
        {
            var clips = new List<AnimationClip>();
            if (frames == null || frames.Length <= 1 || layers == null || layers.Count == 0 || spritesById == null || spritesById.Count == 0)
                return clips;

            int frameCount = frames.Length;

            // Cumulative frame start timestamps in seconds
            var frameStartSec = new float[frameCount + 1];
            frameStartSec[0] = 0f;
            for (int f = 0; f < frameCount; f++)
            {
                int durMs = frames[f].durationMs > 0 ? frames[f].durationMs : 100;
                frameStartSec[f + 1] = frameStartSec[f] + durMs / 1000f;
            }

            // Build effective tag list (default clip covering all frames if no tags exist)
            List<TagInfo> clipTags;
            if (tags != null && tags.Count > 0)
            {
                clipTags = tags;
            }
            else
            {
                clipTags = new List<TagInfo>(1)
                {
                    new TagInfo
                    {
                        name = $"{assetName}_Clip",
                        fromFrame = 0,
                        toFrameExclusive = frameCount,
                        noOfRepeats = 0
                    }
                };
            }

            // Precompute per-layer frame cell lookup tables (resolving LinkedCells) + global flags
            var animLayers = new List<LayerAnimData>(layers.Count);
            for (int l = 0; l < layers.Count; l++)
            {
                Layer layer = layers[l];
                if (layer == null || layer.layerType != LayerTypes.Normal || layer.cells.Count == 0)
                    continue;

                if (layerTransformPaths == null || !layerTransformPaths.TryGetValue(layer, out string path))
                    continue;

                var cellByFrame = new Dictionary<int, Cell>(layer.cells.Count);
                bool hasSortOrderOffset = false;
                for (int c = 0; c < layer.cells.Count; c++)
                {
                    Cell cell = layer.cells[c];
                    cellByFrame[cell.frameIndex] = cell;
                    if (cell.additiveSortOrder != 0)
                        hasSortOrderOffset = true;
                }

                var linkByFrame = new Dictionary<int, int>(layer.linkedCells.Count);
                for (int k = 0; k < layer.linkedCells.Count; k++)
                    linkByFrame[layer.linkedCells[k].frameIndex] = layer.linkedCells[k].linkedToFrame;

                var resolvedPerFrame = new Cell[frameCount];
                bool hasAnyEmptyFrame = false;
                for (int f = 0; f < frameCount; f++)
                {
                    if (!cellByFrame.TryGetValue(f, out Cell resolved))
                    {
                        if (linkByFrame.TryGetValue(f, out int targetFrame))
                            cellByFrame.TryGetValue(targetFrame, out resolved);
                    }
                    resolvedPerFrame[f] = resolved;
                    if (resolved == null)
                        hasAnyEmptyFrame = true;
                }

                animLayers.Add(new LayerAnimData
                {
                    layer = layer,
                    path = path ?? string.Empty,
                    cellsByFrame = resolvedPerFrame,
                    hasAnyEmptyFrame = hasAnyEmptyFrame,
                    hasSortOrderOffset = hasSortOrderOffset
                });
            }

            if (animLayers.Count == 0)
                return clips;

            float tickSec = 1f / ClipFrameRate;

            for (int t = 0; t < clipTags.Count; t++)
            {
                TagInfo tag = clipTags[t];
                int from = Math.Max(0, Math.Min(tag.fromFrame, frameCount - 1));
                int toExcl = Math.Max(from + 1, Math.Min(tag.toFrameExclusive, frameCount));

                float startSec = frameStartSec[from];
                float totalDurSec = frameStartSec[toExcl] - startSec;
                float endKeyTime = Mathf.Max(0f, totalDurSec - tickSec);

                var clip = new AnimationClip
                {
                    name = tag.name,
                    frameRate = ClipFrameRate
                };

                var clipSettings = AnimationUtility.GetAnimationClipSettings(clip);
                clipSettings.loopTime = tag.isRepeating;
                AnimationUtility.SetAnimationClipSettings(clip, clipSettings);

                for (int l = 0; l < animLayers.Count; l++)
                {
                    LayerAnimData data = animLayers[l];
                    BuildSpriteCurve(clip, data, spritesById, frameStartSec, from, toExcl, startSec, endKeyTime);

                    if (data.hasAnyEmptyFrame)
                        BuildEnabledCurve(clip, data, frameStartSec, from, toExcl, startSec, endKeyTime);

                    if (data.hasSortOrderOffset)
                        BuildSortingOrderCurve(clip, data, frameStartSec, from, toExcl, startSec, endKeyTime);
                }

                // Animation Events from cel UserDataChunk ("event:<name>")
                List<AnimationEvent> events = null;
                for (int f = from; f < toExcl; f++)
                {
                    var names = frames[f].eventNames;
                    if (names == null || names.Count == 0)
                        continue;

                    float evTime = frameStartSec[f] - startSec;
                    if (events == null)
                        events = new List<AnimationEvent>(names.Count);

                    for (int e = 0; e < names.Count; e++)
                    {
                        events.Add(new AnimationEvent
                        {
                            time = evTime,
                            functionName = names[e]
                        });
                    }
                }
                if (events != null && events.Count > 0)
                    AnimationUtility.SetAnimationEvents(clip, events.ToArray());

                ctx.AddObjectToAsset(clip.name, clip);
                clips.Add(clip);
            }

            return clips;
        }

        private static void BuildSpriteCurve(
            AnimationClip clip,
            LayerAnimData data,
            Dictionary<string, Sprite> spritesById,
            float[] frameStartSec,
            int from,
            int toExcl,
            float startSec,
            float endKeyTime)
        {
            var keys = new List<ObjectReferenceKeyframe>(toExcl - from + 1);
            Sprite lastSprite = null;

            for (int f = from; f < toExcl; f++)
            {
                Cell cell = data.cellsByFrame[f];
                if (cell == null || string.IsNullOrEmpty(cell.spriteId))
                    continue;
                if (!spritesById.TryGetValue(cell.spriteId, out Sprite sprite) || sprite == null)
                    continue;

                float time = frameStartSec[f] - startSec;
                keys.Add(new ObjectReferenceKeyframe
                {
                    time = time,
                    value = sprite
                });
                lastSprite = sprite;
            }

            if (keys.Count == 0)
                return;

            // Duplicate final keyframe at clip end minus one tick so clip duration matches sum of frame durations
            if (endKeyTime > keys[keys.Count - 1].time + 1e-5f)
            {
                keys.Add(new ObjectReferenceKeyframe
                {
                    time = endKeyTime,
                    value = lastSprite
                });
            }

            var binding = EditorCurveBinding.PPtrCurve(data.path, typeof(SpriteRenderer), "m_Sprite");
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys.ToArray());
        }

        private static void BuildEnabledCurve(
            AnimationClip clip,
            LayerAnimData data,
            float[] frameStartSec,
            int from,
            int toExcl,
            float startSec,
            float endKeyTime)
        {
            var keys = new List<Keyframe>(toExcl - from + 1);
            float prevVal = -1f;

            for (int f = from; f < toExcl; f++)
            {
                float val = data.cellsByFrame[f] != null ? 1f : 0f;
                if (f == from || val != prevVal)
                {
                    float time = frameStartSec[f] - startSec;
                    keys.Add(new Keyframe(time, val, float.PositiveInfinity, float.PositiveInfinity));
                    prevVal = val;
                }
            }

            if (keys.Count == 0)
                return;

            if (endKeyTime > keys[keys.Count - 1].time + 1e-5f)
                keys.Add(new Keyframe(endKeyTime, prevVal, float.PositiveInfinity, float.PositiveInfinity));

            var curve = new AnimationCurve(keys.ToArray());
            var binding = EditorCurveBinding.FloatCurve(data.path, typeof(SpriteRenderer), "m_Enabled");
            AnimationUtility.SetEditorCurve(clip, binding, curve);
        }

        private static void BuildSortingOrderCurve(
            AnimationClip clip,
            LayerAnimData data,
            float[] frameStartSec,
            int from,
            int toExcl,
            float startSec,
            float endKeyTime)
        {
            var keys = new List<Keyframe>(toExcl - from + 1);
            int baseOrder = data.layer.index;
            int prevOrder = int.MinValue;

            for (int f = from; f < toExcl; f++)
            {
                Cell cell = data.cellsByFrame[f];
                int order = cell != null ? (baseOrder + cell.additiveSortOrder) : baseOrder;
                if (f == from || order != prevOrder)
                {
                    float time = frameStartSec[f] - startSec;
                    keys.Add(new Keyframe(time, order, float.PositiveInfinity, float.PositiveInfinity));
                    prevOrder = order;
                }
            }

            if (keys.Count == 0)
                return;

            if (endKeyTime > keys[keys.Count - 1].time + 1e-5f)
                keys.Add(new Keyframe(endKeyTime, prevOrder, float.PositiveInfinity, float.PositiveInfinity));

            var curve = new AnimationCurve(keys.ToArray());
            var binding = EditorCurveBinding.FloatCurve(data.path, typeof(SpriteRenderer), "m_SortingOrder");
            AnimationUtility.SetEditorCurve(clip, binding, curve);
        }

        private struct LayerAnimData
        {
            public Layer layer;
            public string path;
            public Cell[] cellsByFrame;
            public bool hasAnyEmptyFrame;
            public bool hasSortOrderOffset;
        }
    }
}
#endif
