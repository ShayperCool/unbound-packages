#if CINEMACHINE_TIMELINE
using System;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace Unity.Cinemachine
{
    public sealed partial class CinemachineShot : PlayableAsset, IPropertyPreview
    {
        public string DisplayName;
        public ExposedReference<CinemachineVirtualCameraBase> VirtualCamera;

        public CinemachineShot() { }

        public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
        {
            var playable = ScriptPlayable<CinemachineShotPlayable>.Create(graph);
            var resolver = graph.GetResolver();
            playable.GetBehaviour().VirtualCamera = VirtualCamera.Resolve(resolver);
            return playable;
        }

        public void GatherProperties(PlayableDirector director, IPropertyCollector driver) { }
    }
}
#endif
