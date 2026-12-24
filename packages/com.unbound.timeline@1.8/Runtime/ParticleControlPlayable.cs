// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using UnityEngine.Playables;

namespace UnityEngine.Timeline
{
    public class ParticleControlPlayable : PlayableBehaviour
    {
        private const float kUnsetTime = float.MaxValue;
        private float m_LastPlayableTime = kUnsetTime;
        private float m_LastParticleTime = kUnsetTime;
        private uint m_RandomSeed = 1u;

        public ParticleSystem particleSystem { get; private set; }

        public static ScriptPlayable<ParticleControlPlayable> Create(
            PlayableGraph graph,
            ParticleSystem component,
            uint randomSeed)
        {
            if (component == null)
                return ScriptPlayable<ParticleControlPlayable>.Null;

            var playable = ScriptPlayable<ParticleControlPlayable>.Create(graph);
            playable.GetBehaviour().Initialize(component, randomSeed);
            return playable;
        }

        public void Initialize(ParticleSystem ps, uint randomSeed)
        {
            m_RandomSeed = Math.Max(1u, randomSeed);
            particleSystem = ps;
            SetRandomSeed(particleSystem, m_RandomSeed);
        }

        public override void PrepareFrame(Playable playable, FrameData data)
        {
            if (particleSystem == null || !particleSystem.gameObject.activeInHierarchy)
            {
                m_LastPlayableTime = kUnsetTime;
                return;
            }

            float time = (float)playable.GetTime();
            float particleTime = particleSystem.time;

            if (m_LastPlayableTime > time || !Mathf.Approximately(m_LastParticleTime, particleTime))
            {
                SetRandomSeed(particleSystem, m_RandomSeed);
                particleSystem.Simulate(0f, true, true, false);
                if (time > 0f)
                    particleSystem.Simulate(time, true, false, false);
            }
            else if (time > m_LastPlayableTime)
            {
                float dt = time - m_LastPlayableTime;
                particleSystem.Simulate(dt, true, false, false);
            }

            m_LastPlayableTime = time;
            m_LastParticleTime = particleSystem.time;
        }

        public override void OnBehaviourPlay(Playable playable, FrameData info)
        {
            m_LastPlayableTime = kUnsetTime;
        }

        public override void OnBehaviourPause(Playable playable, FrameData info)
        {
            m_LastPlayableTime = kUnsetTime;
        }

        public override void OnPlayableDestroy(Playable playable)
        {
            m_LastPlayableTime = kUnsetTime;
        }

        private static void SetRandomSeed(ParticleSystem ps, uint randomSeed)
        {
            if (ps == null)
                return;

            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (ps.useAutoRandomSeed)
            {
                ps.useAutoRandomSeed = false;
                ps.randomSeed = randomSeed;
            }
        }
    }
}
