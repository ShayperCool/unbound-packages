// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using UnityEngine.Playables;

namespace UnityEngine.Timeline
{
    public class DirectorControlPlayable : PlayableBehaviour
    {
        public enum PauseAction
        {
            StopDirector = 0,
            PauseDirector = 1
        }

        private static readonly HashSet<PlayableDirector> s_ActiveDirectors = new HashSet<PlayableDirector>();

        public PlayableDirector director;
        public PauseAction pauseAction = PauseAction.StopDirector;

        private bool m_SyncTime;
        private double m_AssetDuration = double.MaxValue;

        public static ScriptPlayable<DirectorControlPlayable> Create(PlayableGraph graph, PlayableDirector director)
        {
            if (director == null)
                return ScriptPlayable<DirectorControlPlayable>.Null;

            var playable = ScriptPlayable<DirectorControlPlayable>.Create(graph);
            playable.GetBehaviour().director = director;
            return playable;
        }

        public override void OnPlayableDestroy(Playable playable)
        {
            if (director == null || director.playableAsset == null)
                return;
            if (!s_ActiveDirectors.Add(director))
                return;
            try
            {
                director.Stop();
            }
            finally
            {
                s_ActiveDirectors.Remove(director);
            }
        }

        public override void PrepareFrame(Playable playable, FrameData info)
        {
            if (director == null || !director.isActiveAndEnabled || director.playableAsset == null)
                return;

            m_AssetDuration = director.playableAsset.duration;
            UpdateTime(playable, info);
            m_SyncTime = false;
        }

        public override void OnBehaviourPlay(Playable playable, FrameData info)
        {
            m_SyncTime = true;
            if (director != null && director.playableAsset != null)
                m_AssetDuration = director.playableAsset.duration;
        }

        public override void OnBehaviourPause(Playable playable, FrameData info)
        {
            if (director == null || director.playableAsset == null)
                return;
            if (!s_ActiveDirectors.Add(director))
                return;
            try
            {
                if (pauseAction == PauseAction.StopDirector)
                    director.Stop();
                else
                    director.Pause();
            }
            finally
            {
                s_ActiveDirectors.Remove(director);
            }
        }

        public override void ProcessFrame(Playable playable, FrameData info, object playerData)
        {
            if (director == null || !director.isActiveAndEnabled || director.playableAsset == null)
                return;

            if (m_SyncTime)
            {
                UpdateTime(playable, info);
                m_SyncTime = false;
            }
        }

        private void UpdateTime(Playable playable, FrameData info)
        {
            if (!s_ActiveDirectors.Add(director))
                return;

            try
            {
                double rawTime = Math.Max(0.0, playable.GetTime());
                double t = rawTime;

                if (m_AssetDuration > 0.0 && !double.IsInfinity(m_AssetDuration))
                {
                    switch (director.extrapolationMode)
                    {
                        case DirectorWrapMode.Loop:
                            t %= m_AssetDuration;
                            break;
                        case DirectorWrapMode.Hold:
                            if (t > m_AssetDuration)
                                t = m_AssetDuration;
                            break;
                        default:
                            if (rawTime > m_AssetDuration)
                            {
                                if (pauseAction == PauseAction.StopDirector)
                                {
                                    if (director.state == PlayState.Playing || director.playableGraph.IsValid())
                                        director.Stop();
                                }
                                else if (director.state == PlayState.Playing)
                                {
                                    director.Pause();
                                }
                                return;
                            }
                            break;
                    }
                }

                if (info.evaluationType == FrameData.EvaluationType.Playback &&
                    director.timeUpdateMode != DirectorUpdateMode.Manual)
                {
                    if (director.state != PlayState.Playing)
                    {
                        director.time = t;
                        director.Play();
                    }
                    else if (Math.Abs(director.time - t) > Math.Max(0.1, info.deltaTime * 2.0))
                    {
                        director.time = t;
                    }
                }
                else
                {
                    director.time = t;
                    director.Evaluate();
                }
            }
            finally
            {
                s_ActiveDirectors.Remove(director);
            }
        }
    }
}
