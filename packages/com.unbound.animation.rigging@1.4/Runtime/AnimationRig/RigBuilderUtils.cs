using System.Collections.Generic;
using UnityEngine.Experimental.Animations;
using UnityEngine.Playables;

namespace UnityEngine.Animations.Rigging
{
    internal static class RigBuilderUtils
    {
        internal const ushort k_AnimationOutputPriority = 1000;

        internal struct PlayableChain
        {
            public string name;
            public Playable[] playables;

            public bool IsValid() => playables != null && playables.Length > 0;
        }

        internal static PlayableChain[] BuildPlayableChains(
            Animator animator,
            IRigLayer[] layers,
            SyncSceneToStreamLayer syncLayer,
            PlayableGraph graph)
        {
            if (animator == null || layers == null || layers.Length == 0 || !graph.IsValid())
                return System.Array.Empty<PlayableChain>();

            var validLayers = new List<IRigLayer>(layers.Length);
            for (int i = 0; i < layers.Length; i++)
            {
                IRigLayer layer = layers[i];
                if (layer != null && layer.Initialize(animator))
                    validLayers.Add(layer);
            }

            if (validLayers.Count == 0)
                return System.Array.Empty<PlayableChain>();

            var chains = new List<PlayableChain>(validLayers.Count + 1);

            if (syncLayer != null && syncLayer.Initialize(animator, layers))
            {
                var syncPlayable = AnimationScriptPlayable.Create(graph, syncLayer.job);
                chains.Add(new PlayableChain
                {
                    name = "syncSceneToStream",
                    playables = new Playable[] { syncPlayable }
                });
            }

            for (int i = 0; i < validLayers.Count; i++)
            {
                IRigLayer layer = validLayers[i];
                IRigConstraint[] constraints = layer.constraints;
                IAnimationJob[] jobs = layer.jobs;
                if (constraints == null || jobs == null || jobs.Length == 0)
                    continue;

                var playables = new Playable[jobs.Length];
                for (int j = 0; j < jobs.Length; j++)
                {
                    playables[j] = constraints[j].binder.CreatePlayable(graph, jobs[j]);
                    if (j > 0)
                        playables[j].AddInput(playables[j - 1], 0, 1f);
                }

                chains.Add(new PlayableChain
                {
                    name = layer.name,
                    playables = playables
                });
            }

            return chains.ToArray();
        }

        internal static bool BuildPlayableOutputs(
            Animator animator,
            PlayableGraph graph,
            PlayableChain[] chains)
        {
            if (chains == null || chains.Length == 0)
                return false;

            for (int i = 0; i < chains.Length; i++)
            {
                PlayableChain chain = chains[i];
                if (!chain.IsValid())
                    continue;

                var output = AnimationPlayableOutput.Create(graph, chain.name + "-Output", animator);
                output.SetAnimationStreamSource(AnimationStreamSource.PreviousInputs);
                output.SetSortingOrder(k_AnimationOutputPriority);
                output.SetSourcePlayable(chain.playables[chain.playables.Length - 1]);
            }

            return true;
        }
    }
}
