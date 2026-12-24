// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using UnityEngine.Playables;

namespace UnityEngine.Timeline
{
    [Serializable]
    [NotKeyable]
    public class ControlPlayableAsset : PlayableAsset, IPropertyPreview, ITimelineClipAsset
    {
        private const int k_MaxRandInt = 10000;

        private static readonly HashSet<PlayableDirector> s_ProcessedDirectors = new HashSet<PlayableDirector>();

        [SerializeField]
        public ExposedReference<GameObject> sourceGameObject;

        [SerializeField]
        public GameObject prefabGameObject;

        [SerializeField]
        public bool updateParticle = true;

        [SerializeField]
        public uint particleRandomSeed;

        [SerializeField]
        public bool updateDirector = true;

        [SerializeField]
        public bool updateITimeControl = true;

        [SerializeField]
        public bool searchHierarchy;

        [SerializeField]
        public bool active = true;

        [SerializeField]
        public ActivationControlPlayable.PostPlaybackState postPlayback = ActivationControlPlayable.PostPlaybackState.Revert;

        [SerializeField]
        public DirectorControlPlayable.PauseAction directorOnClipEnd = DirectorControlPlayable.PauseAction.StopDirector;

        [NonSerialized]
        private double m_Duration = PlayableBinding.DefaultDuration;

        [NonSerialized]
        private bool m_SupportLoop;

        public override double duration => m_Duration;

        public ClipCaps clipCaps => ClipCaps.ClipIn | ClipCaps.SpeedMultiplier | (m_SupportLoop ? ClipCaps.Looping : ClipCaps.None);

        public void OnEnable()
        {
            if (particleRandomSeed == 0)
                particleRandomSeed = (uint)Random.Range(1, k_MaxRandInt);
        }

        public override Playable CreatePlayable(PlayableGraph graph, GameObject go)
        {
            PlayableDirector ownerDirector = go != null ? go.GetComponent<PlayableDirector>() : null;
            bool addedOwner = ownerDirector != null && s_ProcessedDirectors.Add(ownerDirector);

            try
            {
                var playables = new List<Playable>(4);
                GameObject source = sourceGameObject.Resolve(graph.GetResolver());
                GameObject target = source;

                bool spawnedPrefab = false;
                if (prefabGameObject != null)
                {
                    var prefabPlayable = PrefabControlPlayable.Create(
                        graph,
                        prefabGameObject,
                        source != null ? source.transform : null);
                    if (prefabPlayable.IsValid())
                    {
                        target = prefabPlayable.GetBehaviour().prefabInstance;
                        playables.Add(prefabPlayable);
                        spawnedPrefab = true;
                    }
                }

                double maxDuration = 0.0;
                bool supportLoop = false;

                if (target != null)
                {
                    if (active && !spawnedPrefab)
                    {
                        var actPlayable = ActivationControlPlayable.Create(graph, target, postPlayback);
                        if (actPlayable.IsValid())
                            playables.Add(actPlayable);
                    }

                    if (updateDirector)
                    {
                        var directors = GetComponentsOnTarget<PlayableDirector>(target, searchHierarchy);
                        for (int i = 0; i < directors.Count; i++)
                        {
                            var subDir = directors[i];
                            if (subDir == null || subDir.gameObject == go)
                                continue;
                            if (s_ProcessedDirectors.Contains(subDir))
                                continue;
                            if (subDir.playableGraph.IsValid() && subDir.playableGraph.Equals(graph))
                                continue;

                            if (subDir.playableAsset != null)
                            {
                                double d = subDir.playableAsset.duration;
                                if (!double.IsNaN(d) && !double.IsInfinity(d) && d > maxDuration)
                                    maxDuration = d;
                                if (subDir.extrapolationMode == DirectorWrapMode.Loop)
                                    supportLoop = true;
                            }

                            var dirPlayable = DirectorControlPlayable.Create(graph, subDir);
                            if (dirPlayable.IsValid())
                            {
                                dirPlayable.GetBehaviour().pauseAction = directorOnClipEnd;
                                playables.Add(dirPlayable);
                            }
                        }
                    }

                    if (updateParticle)
                    {
                        var particles = GetComponentsOnTarget<ParticleSystem>(target, searchHierarchy);
                        for (int i = 0; i < particles.Count; i++)
                        {
                            var ps = particles[i];
                            if (ps == null)
                                continue;

                            var main = ps.main;
                            if (main.loop)
                                supportLoop = true;
                            if (main.duration > maxDuration)
                                maxDuration = main.duration;

                            var psPlayable = ParticleControlPlayable.Create(graph, ps, particleRandomSeed);
                            if (psPlayable.IsValid())
                                playables.Add(psPlayable);
                        }
                    }

                    if (updateITimeControl)
                    {
                        var components = GetComponentsOnTarget<MonoBehaviour>(target, searchHierarchy);
                        for (int i = 0; i < components.Count; i++)
                        {
                            if (components[i] is ITimeControl tc)
                            {
                                var tcPlayable = TimeControlPlayable.Create(graph, tc);
                                if (tcPlayable.IsValid())
                                    playables.Add(tcPlayable);
                            }
                        }
                    }
                }

                m_Duration = maxDuration > 0.0 ? maxDuration : PlayableBinding.DefaultDuration;
                m_SupportLoop = supportLoop;

                var root = Playable.Create(graph, playables.Count);
                root.SetPropagateSetTime(true);
                for (int i = 0; i < playables.Count; i++)
                {
                    graph.Connect(playables[i], 0, root, i);
                    root.SetInputWeight(i, 1f);
                }
                return root;
            }
            finally
            {
                if (addedOwner)
                    s_ProcessedDirectors.Remove(ownerDirector);
            }
        }

        public void GatherProperties(PlayableDirector director, IPropertyCollector driver)
        {
            if (director == null || driver == null)
                return;
            GameObject source = sourceGameObject.Resolve(director);
            if (source != null && active)
                driver.AddFromName(source, "m_IsActive");
        }

        private static List<T> GetComponentsOnTarget<T>(GameObject target, bool includeChildren) where T : Component
        {
            var results = new List<T>();
            if (includeChildren)
                target.GetComponentsInChildren(true, results);
            else
                target.GetComponents(results);
            return results;
        }
    }
}
