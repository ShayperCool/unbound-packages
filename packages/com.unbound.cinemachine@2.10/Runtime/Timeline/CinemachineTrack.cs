// MIT License - Copyright (c) 2026 Unbound Contributors
#if CINEMACHINE_TIMELINE
using System;
using Cinemachine;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

[Serializable]
[TrackClipType(typeof(CinemachineShot))]
[TrackBindingType(typeof(CinemachineBrain))]
[TrackColor(0.53f, 0.0f, 0.08f)]
public class CinemachineTrack : TrackAsset
{
    public override Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int inputCount)
    {
        foreach (var c in GetClips())
        {
            CinemachineShot shot = (CinemachineShot)c.asset;
            CinemachineVirtualCameraBase vcam = shot.VirtualCamera.Resolve(graph.GetResolver());
            if (vcam != null)
                c.displayName = vcam.Name;
        }
        var mixer = ScriptPlayable<CinemachineMixer>.Create(graph);
        mixer.SetInputCount(inputCount);
        return mixer;
    }
}
#endif
