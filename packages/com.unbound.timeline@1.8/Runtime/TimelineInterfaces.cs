// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System.Collections.Generic;
using UnityEngine.Playables;

namespace UnityEngine.Timeline
{
    public interface ILayerable
    {
        Playable CreateLayerMixer(PlayableGraph graph, GameObject go, int inputCount);
    }

    public interface IMarker
    {
        double time { get; set; }
        TrackAsset parent { get; }
        void Initialize(TrackAsset parent);
    }

    public interface INotificationOptionProvider
    {
        NotificationFlags flags { get; }
    }

    public interface IPropertyCollector
    {
        void PushActiveGameObject(GameObject gameObject);
        void PopActiveGameObject();
        void AddFromClip(AnimationClip clip);
        void AddFromClips(IEnumerable<AnimationClip> clips);
        void AddFromName<T>(string name) where T : Component;
        void AddFromName(string name);
        void AddFromClip(GameObject obj, AnimationClip clip);
        void AddFromClips(GameObject obj, IEnumerable<AnimationClip> clips);
        void AddFromName<T>(GameObject obj, string name) where T : Component;
        void AddFromName(GameObject obj, string name);
        void AddFromName(Component component, string name);
        void AddFromComponent(GameObject obj, Component component);
        void AddObjectProperties(Object obj, AnimationClip clip);
    }

    public interface IPropertyPreview
    {
        void GatherProperties(PlayableDirector director, IPropertyCollector driver);
    }

    public interface ITimeControl
    {
        void SetTime(double time);
        void OnControlTimeStart();
        void OnControlTimeStop();
    }

    public interface ITimelineClipAsset
    {
        ClipCaps clipCaps { get; }
    }

    internal interface ICurvesOwner
    {
        AnimationClip curves { get; }
        bool hasCurves { get; }
        double duration { get; }
        void CreateCurves(string curvesClipName);
        string defaultCurvesName { get; }
        Object asset { get; }
        Object assetOwner { get; }
        TrackAsset targetTrack { get; }
    }
}
