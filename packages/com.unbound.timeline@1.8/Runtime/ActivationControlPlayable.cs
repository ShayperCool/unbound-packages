// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using UnityEngine.Playables;

namespace UnityEngine.Timeline
{
    public class ActivationControlPlayable : PlayableBehaviour
    {
        public enum PostPlaybackState
        {
            Active = 0,
            Inactive = 1,
            Revert = 2
        }

        private enum InitialState
        {
            Unset,
            Active,
            Inactive
        }

        public GameObject gameObject;
        public PostPlaybackState postPlayback = PostPlaybackState.Revert;

        private InitialState m_InitialState = InitialState.Unset;

        public static ScriptPlayable<ActivationControlPlayable> Create(
            PlayableGraph graph,
            GameObject gameObject,
            PostPlaybackState postPlaybackState)
        {
            if (gameObject == null)
                return ScriptPlayable<ActivationControlPlayable>.Null;

            var playable = ScriptPlayable<ActivationControlPlayable>.Create(graph);
            var behaviour = playable.GetBehaviour();
            behaviour.gameObject = gameObject;
            behaviour.postPlayback = postPlaybackState;
            return playable;
        }

        public override void OnBehaviourPlay(Playable playable, FrameData info)
        {
            if (gameObject == null)
                return;
            CaptureInitialState();
            if (!gameObject.activeSelf)
                gameObject.SetActive(true);
        }

        public override void OnBehaviourPause(Playable playable, FrameData info)
        {
            if (gameObject == null)
                return;
            if (info.effectivePlayState == PlayState.Paused && playable.GetGraph().IsPlaying())
            {
                if (gameObject.activeSelf)
                    gameObject.SetActive(false);
            }
        }

        public override void ProcessFrame(Playable playable, FrameData info, object userData)
        {
            if (gameObject != null && !gameObject.activeSelf)
                gameObject.SetActive(true);
        }

        public override void OnGraphStart(Playable playable)
        {
            CaptureInitialState();
        }

        public override void OnPlayableDestroy(Playable playable)
        {
            if (gameObject == null || m_InitialState == InitialState.Unset)
                return;

            switch (postPlayback)
            {
                case PostPlaybackState.Active:
                    gameObject.SetActive(true);
                    break;
                case PostPlaybackState.Inactive:
                    gameObject.SetActive(false);
                    break;
                case PostPlaybackState.Revert:
                    gameObject.SetActive(m_InitialState == InitialState.Active);
                    break;
            }
        }

        private void CaptureInitialState()
        {
            if (m_InitialState == InitialState.Unset && gameObject != null)
                m_InitialState = gameObject.activeSelf ? InitialState.Active : InitialState.Inactive;
        }
    }

    internal class ActivationMixerPlayable : PlayableBehaviour
    {
        private ActivationTrack.PostPlaybackState m_PostPlaybackState = ActivationTrack.PostPlaybackState.LeaveAsIs;
        private bool m_BoundGameObjectInitialStateIsActive;
        private GameObject m_BoundGameObject;

        public ActivationTrack.PostPlaybackState postPlaybackState
        {
            get => m_PostPlaybackState;
            set => m_PostPlaybackState = value;
        }

        public static ScriptPlayable<ActivationMixerPlayable> Create(PlayableGraph graph, int inputCount)
        {
            return ScriptPlayable<ActivationMixerPlayable>.Create(graph, inputCount);
        }

        public override void OnPlayableDestroy(Playable playable)
        {
            if (m_BoundGameObject == null)
                return;

            switch (m_PostPlaybackState)
            {
                case ActivationTrack.PostPlaybackState.Active:
                    m_BoundGameObject.SetActive(true);
                    break;
                case ActivationTrack.PostPlaybackState.Inactive:
                    m_BoundGameObject.SetActive(false);
                    break;
                case ActivationTrack.PostPlaybackState.Revert:
                    m_BoundGameObject.SetActive(m_BoundGameObjectInitialStateIsActive);
                    break;
                case ActivationTrack.PostPlaybackState.LeaveAsIs:
                    break;
            }

            m_BoundGameObject = null;
        }

        public override void ProcessFrame(Playable playable, FrameData info, object playerData)
        {
            var go = playerData as GameObject;
            if (go == null)
                return;

            if (m_BoundGameObject == null)
            {
                m_BoundGameObject = go;
                m_BoundGameObjectInitialStateIsActive = go.activeSelf;
            }

            int inputCount = playable.GetInputCount();
            bool hasActive = false;
            for (int i = 0; i < inputCount; i++)
            {
                if (playable.GetInputWeight(i) > 0f)
                {
                    hasActive = true;
                    break;
                }
            }

            if (go.activeSelf != hasActive)
                go.SetActive(hasActive);
        }
    }
}
