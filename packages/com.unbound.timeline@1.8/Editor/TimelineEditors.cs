// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace UnityEditor.Timeline
{
    [MeansImplicitUse]
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
    public sealed class CustomTimelineEditorAttribute : Attribute
    {
        public Type classToEdit { get; }

        public CustomTimelineEditorAttribute(Type type)
        {
            classToEdit = type;
        }
    }

    public interface IInspectorChangeHandler
    {
        void OnPlayableAssetChangedInInspector();
    }

    public class ClipEditor
    {
        public virtual ClipDrawOptions GetClipOptions(TimelineClip clip)
        {
            return new ClipDrawOptions
            {
                errorText = GetErrorText(clip),
                highlightColor = GetDefaultHighlightColor(clip),
                icons = Array.Empty<Texture2D>(),
                tooltip = string.Empty,
                displayClipName = true
            };
        }

        public Color GetDefaultHighlightColor(TimelineClip clip)
        {
            if (clip != null && clip.GetParentTrack() != null)
            {
                var colorAttr = (TrackColorAttribute)Attribute.GetCustomAttribute(
                    clip.GetParentTrack().GetType(), typeof(TrackColorAttribute));
                if (colorAttr != null)
                    return colorAttr.color;
            }
            return new Color(0.55f, 0.55f, 0.55f, 1f);
        }

        public string GetErrorText(TimelineClip clip)
        {
            if (clip == null)
                return "Clip is null.";
            if (clip.asset == null)
                return "This clip does not contain a valid playable asset.";
            return string.Empty;
        }

        public virtual void DrawBackground(TimelineClip clip, ClipBackgroundRegion region)
        {
        }

        public virtual void GetSubTimelines(TimelineClip clip, PlayableDirector director, List<PlayableDirector> subTimelines)
        {
            if (clip == null || director == null || subTimelines == null)
                return;

            if (clip.asset is ControlPlayableAsset cpa && cpa.updateDirector)
            {
                var source = cpa.sourceGameObject.Resolve(director);
                if (source != null)
                {
                    var dirs = cpa.searchHierarchy
                        ? source.GetComponentsInChildren<PlayableDirector>(true)
                        : source.GetComponents<PlayableDirector>();
                    for (int i = 0; i < dirs.Length; i++)
                    {
                        if (dirs[i] != null && dirs[i] != director)
                            subTimelines.Add(dirs[i]);
                    }
                }
            }
        }

        public virtual void OnCreate(TimelineClip clip, TrackAsset track, TimelineClip clonedFrom)
        {
        }

        public virtual void OnClipChanged(TimelineClip clip)
        {
        }
    }

    public class TrackEditor
    {
        public static readonly float DefaultTrackHeight = 30f;
        public static readonly float MinimumTrackHeight = 10f;
        public static readonly float MaximumTrackHeight = 256f;

        public virtual TrackDrawOptions GetTrackOptions(TrackAsset track, UnityEngine.Object binding)
        {
            return new TrackDrawOptions
            {
                errorText = GetErrorText(track, binding, TrackBindingErrors.All),
                trackColor = GetTrackColor(track),
                minimumHeight = DefaultTrackHeight,
                icon = null
            };
        }

        public string GetErrorText(TrackAsset track, UnityEngine.Object boundObject, TrackBindingErrors detectErrors)
        {
            if (track == null || boundObject == null || detectErrors == TrackBindingErrors.None)
                return string.Empty;

            Type expectedType = GetBindingType(track);
            if ((detectErrors & TrackBindingErrors.InvalidBinding) != 0 && expectedType != null)
            {
                if (!IsBindingAssignableFrom(boundObject, track))
                    return $"Bound object '{boundObject.name}' does not match expected binding type '{expectedType.Name}'.";
            }

            GameObject go = boundObject as GameObject ?? (boundObject as Component)?.gameObject;
            if ((detectErrors & TrackBindingErrors.BoundGameObjectDisabled) != 0 && go != null && !go.activeInHierarchy)
            {
                return $"The bound GameObject '{go.name}' is disabled.";
            }

            if ((detectErrors & TrackBindingErrors.BehaviourIsDisabled) != 0 && boundObject is Behaviour behaviour && !behaviour.enabled)
            {
                return $"The bound component '{behaviour.GetType().Name}' is disabled.";
            }

            if ((detectErrors & TrackBindingErrors.NoValidComponent) != 0 &&
                expectedType != null &&
                typeof(Component).IsAssignableFrom(expectedType) &&
                boundObject is GameObject boundGo &&
                boundGo.GetComponent(expectedType) == null)
            {
                return $"GameObject '{boundGo.name}' has no component of type '{expectedType.Name}'.";
            }

            return string.Empty;
        }

        public Color GetTrackColor(TrackAsset track)
        {
            if (track != null)
            {
                var attr = (TrackColorAttribute)Attribute.GetCustomAttribute(track.GetType(), typeof(TrackColorAttribute));
                if (attr != null)
                    return attr.color;
            }
            return new Color(0.55f, 0.55f, 0.55f, 1f);
        }

        public virtual UnityEngine.Object GetBindingFrom(UnityEngine.Object candidate, TrackAsset track)
        {
            if (candidate == null || track == null)
                return null;

            Type bindingType = GetBindingType(track);
            if (bindingType == null)
                return null;

            if (bindingType.IsInstanceOfType(candidate))
                return candidate;

            if (typeof(Component).IsAssignableFrom(bindingType))
            {
                GameObject go = candidate as GameObject ?? (candidate as Component)?.gameObject;
                if (go != null)
                    return go.GetComponent(bindingType);
            }
            else if (bindingType == typeof(GameObject) && candidate is Component comp)
            {
                return comp.gameObject;
            }

            return null;
        }

        public virtual bool IsBindingAssignableFrom(UnityEngine.Object candidate, TrackAsset track)
        {
            return GetBindingFrom(candidate, track) != null;
        }

        public Type GetBindingType(TrackAsset track)
        {
            if (track == null)
                return null;
            var attr = (TrackBindingTypeAttribute)Attribute.GetCustomAttribute(track.GetType(), typeof(TrackBindingTypeAttribute));
            return attr != null ? attr.type : null;
        }

        public virtual void OnCreate(TrackAsset track, TrackAsset copiedFrom)
        {
        }

        public virtual void OnTrackChanged(TrackAsset track)
        {
        }
    }

    public class MarkerEditor
    {
        public virtual MarkerDrawOptions GetMarkerOptions(IMarker marker)
        {
            return new MarkerDrawOptions
            {
                tooltip = string.Empty,
                errorText = string.Empty
            };
        }

        public virtual void DrawOverlay(IMarker marker, MarkerUIStates uiState, MarkerOverlayRegion region)
        {
        }

        public virtual void OnCreate(IMarker marker, IMarker clonedFrom)
        {
        }
    }
}
