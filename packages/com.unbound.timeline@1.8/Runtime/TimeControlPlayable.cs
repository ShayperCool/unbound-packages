// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using UnityEngine.Playables;

namespace UnityEngine.Timeline
{
    public class TimeControlPlayable : PlayableBehaviour
    {
        private ITimeControl m_timeControl;
        private bool m_started;

        public static ScriptPlayable<TimeControlPlayable> Create(PlayableGraph graph, ITimeControl timeControl)
        {
            if (timeControl == null || (timeControl is Object uo && uo == null))
                return ScriptPlayable<TimeControlPlayable>.Null;

            var playable = ScriptPlayable<TimeControlPlayable>.Create(graph);
            playable.GetBehaviour().Initialize(timeControl);
            return playable;
        }

        public void Initialize(ITimeControl timeControl)
        {
            m_timeControl = timeControl;
        }

        public override void PrepareFrame(Playable playable, FrameData info)
        {
            if (IsTargetAlive())
                m_timeControl.SetTime(playable.GetTime());
        }

        public override void OnBehaviourPlay(Playable playable, FrameData info)
        {
            if (IsTargetAlive() && !m_started)
            {
                m_started = true;
                m_timeControl.OnControlTimeStart();
            }
        }

        public override void OnBehaviourPause(Playable playable, FrameData info)
        {
            if (m_started)
            {
                m_started = false;
                if (IsTargetAlive())
                    m_timeControl.OnControlTimeStop();
            }
        }

        public override void OnPlayableDestroy(Playable playable)
        {
            if (m_started)
            {
                m_started = false;
                if (IsTargetAlive())
                    m_timeControl.OnControlTimeStop();
            }
            m_timeControl = null;
        }

        private bool IsTargetAlive()
        {
            return m_timeControl != null && !(m_timeControl is Object uo && uo == null);
        }
    }
}
