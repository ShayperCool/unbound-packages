// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace UnityEngine.Timeline
{
    [Serializable]
    [NotKeyable]
    public class AnimationPlayableAsset : PlayableAsset, ITimelineClipAsset, IPropertyPreview, ISerializationCallbackReceiver
    {
        public enum LoopMode
        {
            UseSourceAsset = 0,
            On = 1,
            Off = 2
        }

        [SerializeField]
        private AnimationClip m_Clip;

        [SerializeField]
        private Vector3 m_Position = Vector3.zero;

        [SerializeField]
        private Vector3 m_EulerAngles = Vector3.zero;

        [SerializeField]
        private bool m_UseTrackMatchFields = true;

        [SerializeField]
        private MatchTargetFields m_MatchTargetFields = MatchTargetFields.PositionX | MatchTargetFields.PositionY | MatchTargetFields.PositionZ |
                                                        MatchTargetFields.RotationX | MatchTargetFields.RotationY | MatchTargetFields.RotationZ;

        [SerializeField]
        private bool m_RemoveStartOffset = true;

        [SerializeField]
        private bool m_ApplyFootIK = true;

        [SerializeField]
        private LoopMode m_Loop = LoopMode.UseSourceAsset;

        [SerializeField, HideInInspector]
        private int m_Version = 1;

        [SerializeField, HideInInspector, Obsolete("Use m_RotationEuler Instead", false)]
        private Quaternion m_Rotation = Quaternion.identity;

        public Vector3 position
        {
            get => m_Position;
            set => m_Position = value;
        }

        public Quaternion rotation
        {
            get => Quaternion.Euler(m_EulerAngles);
            set => m_EulerAngles = value.eulerAngles;
        }

        public Vector3 eulerAngles
        {
            get => m_EulerAngles;
            set => m_EulerAngles = value;
        }

        public bool useTrackMatchFields
        {
            get => m_UseTrackMatchFields;
            set => m_UseTrackMatchFields = value;
        }

        public MatchTargetFields matchTargetFields
        {
            get => m_MatchTargetFields;
            set => m_MatchTargetFields = value;
        }

        public bool removeStartOffset
        {
            get => m_RemoveStartOffset;
            set => m_RemoveStartOffset = value;
        }

        public bool applyFootIK
        {
            get => m_ApplyFootIK;
            set => m_ApplyFootIK = value;
        }

        public LoopMode loop
        {
            get => m_Loop;
            set => m_Loop = value;
        }

        public AnimationClip clip
        {
            get => m_Clip;
            set
            {
                if (value != null)
                    name = "AnimationPlayableAsset of " + value.name;
                m_Clip = value;
            }
        }

        public override double duration
        {
            get
            {
                if (m_Clip == null || m_Clip.empty || m_Clip.length <= 0f)
                    return PlayableBinding.DefaultDuration;
                return m_Clip.length;
            }
        }

        public override IEnumerable<PlayableBinding> outputs
        {
            get { yield return AnimationPlayableBinding.Create(name, this); }
        }

        public ClipCaps clipCaps
        {
            get
            {
                ClipCaps caps = ClipCaps.Extrapolation | ClipCaps.SpeedMultiplier | ClipCaps.Blending;
                if (m_Clip != null && !m_Clip.empty)
                    caps |= ClipCaps.ClipIn;

                bool loops = m_Loop == LoopMode.On || (m_Loop == LoopMode.UseSourceAsset && m_Clip != null && m_Clip.isLooping);
                if (loops)
                    caps |= ClipCaps.Looping;

                return caps;
            }
        }

        public override Playable CreatePlayable(PlayableGraph graph, GameObject go)
        {
            var clipPlayable = AnimationClipPlayable.Create(graph, m_Clip);
            clipPlayable.SetApplyFootIK(m_ApplyFootIK);
            clipPlayable.SetRemoveStartOffset(m_RemoveStartOffset);

            if (m_Loop != LoopMode.UseSourceAsset)
            {
                clipPlayable.SetOverrideLoopTime(true);
                clipPlayable.SetLoopTime(m_Loop == LoopMode.On);
            }

            if (m_Position != Vector3.zero || m_EulerAngles != Vector3.zero)
            {
                var offsetPlayable = AnimationOffsetPlayable.Create(graph, m_Position, rotation, 1);
                offsetPlayable.SetPropagateSetTime(true);
                graph.Connect(clipPlayable, 0, offsetPlayable, 0);
                offsetPlayable.SetInputWeight(0, 1f);
                return offsetPlayable;
            }

            return clipPlayable;
        }

        public void ResetOffsets()
        {
            m_Position = Vector3.zero;
            m_EulerAngles = Vector3.zero;
        }

        public void GatherProperties(PlayableDirector director, IPropertyCollector driver)
        {
            if (driver != null && m_Clip != null)
                driver.AddFromClip(m_Clip);
        }

        public void LiveLink()
        {
        }

        void ISerializationCallbackReceiver.OnBeforeSerialize()
        {
            m_Version = 1;
        }

        void ISerializationCallbackReceiver.OnAfterDeserialize()
        {
            if (m_Version < 1)
            {
                #pragma warning disable CS0618
                if (m_EulerAngles == Vector3.zero && m_Rotation != Quaternion.identity && m_Rotation != default)
                    m_EulerAngles = m_Rotation.eulerAngles;
                #pragma warning restore CS0618
                m_Version = 1;
            }
        }
    }
}
