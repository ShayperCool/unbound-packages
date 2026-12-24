// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Serialization;

namespace UnityEngine.Timeline
{
    [Serializable]
    [ExcludeFromPreset]
    [TimelineHelpURL(typeof(AnimationTrack))]
    [TrackBindingType(typeof(Animator))]
    [TrackClipType(typeof(AnimationPlayableAsset), false)]
    public class AnimationTrack : TrackAsset, ILayerable
    {
        [SerializeField, FormerlySerializedAs("m_OpenClipPreExtrapolation")]
        private TimelineClip.ClipExtrapolation m_InfiniteClipPreExtrapolation = TimelineClip.ClipExtrapolation.None;

        [SerializeField, FormerlySerializedAs("m_OpenClipPostExtrapolation")]
        private TimelineClip.ClipExtrapolation m_InfiniteClipPostExtrapolation = TimelineClip.ClipExtrapolation.None;

        [SerializeField, FormerlySerializedAs("m_OpenClipOffsetPosition")]
        private Vector3 m_InfiniteClipOffsetPosition = Vector3.zero;

        [SerializeField, FormerlySerializedAs("m_OpenClipOffsetEulerAngles")]
        private Vector3 m_InfiniteClipOffsetEulerAngles = Vector3.zero;

        [SerializeField, FormerlySerializedAs("m_OpenClipTimeOffset")]
        private double m_InfiniteClipTimeOffset;

        [SerializeField, FormerlySerializedAs("m_OpenClipRemoveOffset")]
        private bool m_InfiniteClipRemoveOffset;

        [SerializeField]
        private bool m_InfiniteClipApplyFootIK = true;

        [SerializeField, HideInInspector]
        private AnimationPlayableAsset.LoopMode mInfiniteClipLoop = AnimationPlayableAsset.LoopMode.UseSourceAsset;

        [SerializeField]
        private MatchTargetFields m_MatchTargetFields = MatchTargetFields.PositionX | MatchTargetFields.PositionY | MatchTargetFields.PositionZ |
                                                        MatchTargetFields.RotationX | MatchTargetFields.RotationY | MatchTargetFields.RotationZ;

        [SerializeField]
        private Vector3 m_Position = Vector3.zero;

        [SerializeField]
        private Vector3 m_EulerAngles = Vector3.zero;

        [SerializeField]
        private AvatarMask m_AvatarMask;

        [SerializeField]
        private bool m_ApplyAvatarMask = true;

        [SerializeField]
        private TrackOffset m_TrackOffset = TrackOffset.ApplyTransformOffsets;

        [SerializeField, HideInInspector]
        private AnimationClip m_InfiniteClip;

        [SerializeField, HideInInspector, Obsolete("Use m_InfiniteClipOffsetEulerAngles Instead", false)]
        private Quaternion m_OpenClipOffsetRotation = Quaternion.identity;

        [SerializeField, HideInInspector, Obsolete("Use m_RotationEuler Instead", false)]
        private Quaternion m_Rotation = Quaternion.identity;

        [SerializeField, HideInInspector, Obsolete("Use m_RootTransformOffsetMode", false)]
        private bool m_ApplyOffsets;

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

        [Obsolete("applyOffset is deprecated. Use trackOffset instead", true)]
        public bool applyOffsets
        {
            get => m_ApplyOffsets;
            set => m_ApplyOffsets = value;
        }

        public TrackOffset trackOffset
        {
            get => m_TrackOffset;
            set => m_TrackOffset = value;
        }

        public MatchTargetFields matchTargetFields
        {
            get => m_MatchTargetFields;
            set => m_MatchTargetFields = value;
        }

        public AnimationClip infiniteClip => m_InfiniteClip;

        internal bool infiniteClipRemoveOffset
        {
            get => m_InfiniteClipRemoveOffset;
            set => m_InfiniteClipRemoveOffset = value;
        }

        public AvatarMask avatarMask
        {
            get => m_AvatarMask;
            set => m_AvatarMask = value;
        }

        public bool applyAvatarMask
        {
            get => m_ApplyAvatarMask;
            set => m_ApplyAvatarMask = value;
        }

        public bool inClipMode => hasClips;

        public Vector3 infiniteClipOffsetPosition
        {
            get => m_InfiniteClipOffsetPosition;
            set => m_InfiniteClipOffsetPosition = value;
        }

        public Quaternion infiniteClipOffsetRotation
        {
            get => Quaternion.Euler(m_InfiniteClipOffsetEulerAngles);
            set => m_InfiniteClipOffsetEulerAngles = value.eulerAngles;
        }

        public Vector3 infiniteClipOffsetEulerAngles
        {
            get => m_InfiniteClipOffsetEulerAngles;
            set => m_InfiniteClipOffsetEulerAngles = value;
        }

        internal bool infiniteClipApplyFootIK
        {
            get => m_InfiniteClipApplyFootIK;
            set => m_InfiniteClipApplyFootIK = value;
        }

        internal double infiniteClipTimeOffset
        {
            get => m_InfiniteClipTimeOffset;
            set => m_InfiniteClipTimeOffset = value;
        }

        public TimelineClip.ClipExtrapolation infiniteClipPreExtrapolation
        {
            get => m_InfiniteClipPreExtrapolation;
            set => m_InfiniteClipPreExtrapolation = value;
        }

        public TimelineClip.ClipExtrapolation infiniteClipPostExtrapolation
        {
            get => m_InfiniteClipPostExtrapolation;
            set => m_InfiniteClipPostExtrapolation = value;
        }

        internal AnimationPlayableAsset.LoopMode infiniteClipLoop
        {
            get => mInfiniteClipLoop;
            set => mInfiniteClipLoop = value;
        }

        [EditorBrowsable(EditorBrowsableState.Never)]
        [Obsolete("openClipOffsetPosition has been deprecated. Use infiniteClipOffsetPosition instead. (UnityUpgradable) -> infiniteClipOffsetPosition", true)]
        public Vector3 openClipOffsetPosition
        {
            get => infiniteClipOffsetPosition;
            set => infiniteClipOffsetPosition = value;
        }

        [EditorBrowsable(EditorBrowsableState.Never)]
        [Obsolete("openClipOffsetRotation has been deprecated. Use infiniteClipOffsetRotation instead. (UnityUpgradable) -> infiniteClipOffsetRotation", true)]
        public Quaternion openClipOffsetRotation
        {
            get => infiniteClipOffsetRotation;
            set => infiniteClipOffsetRotation = value;
        }

        [EditorBrowsable(EditorBrowsableState.Never)]
        [Obsolete("openClipOffsetEulerAngles has been deprecated. Use infiniteClipOffsetEulerAngles instead. (UnityUpgradable) -> infiniteClipOffsetEulerAngles", true)]
        public Vector3 openClipOffsetEulerAngles
        {
            get => infiniteClipOffsetEulerAngles;
            set => infiniteClipOffsetEulerAngles = value;
        }

        [EditorBrowsable(EditorBrowsableState.Never)]
        [Obsolete("openClipPreExtrapolation has been deprecated. Use infiniteClipPreExtrapolation instead. (UnityUpgradable) -> infiniteClipPreExtrapolation", true)]
        public TimelineClip.ClipExtrapolation openClipPreExtrapolation
        {
            get => infiniteClipPreExtrapolation;
            set => infiniteClipPreExtrapolation = value;
        }

        [EditorBrowsable(EditorBrowsableState.Never)]
        [Obsolete("openClipPostExtrapolation has been deprecated. Use infiniteClipPostExtrapolation instead. (UnityUpgradable) -> infiniteClipPostExtrapolation", true)]
        public TimelineClip.ClipExtrapolation openClipPostExtrapolation
        {
            get => infiniteClipPostExtrapolation;
            set => infiniteClipPostExtrapolation = value;
        }

        public override IEnumerable<PlayableBinding> outputs
        {
            get { yield return AnimationPlayableBinding.Create(name, this); }
        }

        public TimelineClip CreateClip(AnimationClip clip)
        {
            if (clip == null)
                return null;

            var asset = ScriptableObject.CreateInstance<AnimationPlayableAsset>();
            asset.clip = clip;
            asset.name = clip.name;

            var tlClip = CreateClipFromAsset(asset);
            tlClip.displayName = string.IsNullOrEmpty(clip.name) ? "AnimationClip" : clip.name;
            if (clip.length > 0f)
                tlClip.duration = clip.length;
            return tlClip;
        }

        public void CreateInfiniteClip(string infiniteClipName)
        {
            if (inClipMode)
                return;
            if (m_InfiniteClip != null)
                return;
            m_InfiniteClip = new AnimationClip
            {
                name = string.IsNullOrEmpty(infiniteClipName) ? "Recorded" : infiniteClipName
            };
        }

        public TimelineClip CreateRecordableClip(string animClipName)
        {
            var animClip = new AnimationClip
            {
                name = string.IsNullOrEmpty(animClipName) ? "Recorded" : animClipName
            };
            var tlClip = CreateClip(animClip);
            tlClip.recordable = true;
            tlClip.displayName = animClip.name;
            return tlClip;
        }

        public override Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int inputCount)
        {
            return AnimationMixerPlayable.Create(graph, inputCount);
        }

        Playable ILayerable.CreateLayerMixer(PlayableGraph graph, GameObject go, int inputCount)
        {
            return AnimationLayerMixerPlayable.Create(graph, inputCount);
        }

        protected override void OnCreateClip(TimelineClip clip)
        {
            if (clip != null && clip.asset is AnimationPlayableAsset apa && apa.clip != null)
                clip.displayName = apa.clip.name;
        }

        protected internal override int CalculateItemsHash()
        {
            return HashCode.Combine(base.CalculateItemsHash(), GetAnimationClipHash(m_InfiniteClip));
        }

        public override void GatherProperties(PlayableDirector director, IPropertyCollector driver)
        {
            if (director == null || driver == null)
                return;
            base.GatherProperties(director, driver);
            if (!inClipMode && m_InfiniteClip != null)
            {
                var binding = director.GetGenericBinding(this);
                GameObject boundGo = binding as GameObject ?? (binding as Component)?.gameObject;
                if (boundGo != null)
                    driver.AddFromClip(boundGo, m_InfiniteClip);
            }
        }

        protected override void OnAfterTrackDeserialize()
        {
            base.OnAfterTrackDeserialize();
            #pragma warning disable CS0618
            if (m_EulerAngles == Vector3.zero && m_Rotation != Quaternion.identity && m_Rotation != default)
                m_EulerAngles = m_Rotation.eulerAngles;
            if (m_InfiniteClipOffsetEulerAngles == Vector3.zero &&
                m_OpenClipOffsetRotation != Quaternion.identity &&
                m_OpenClipOffsetRotation != default)
                m_InfiniteClipOffsetEulerAngles = m_OpenClipOffsetRotation.eulerAngles;
            #pragma warning restore CS0618
        }

        internal override void ComputeTimeSpan(out double minStart, out double maxEnd)
        {
            base.ComputeTimeSpan(out minStart, out maxEnd);
            if (!inClipMode && m_InfiniteClip != null && m_InfiniteClip.length > 0f)
            {
                double infEnd = m_InfiniteClipTimeOffset + m_InfiniteClip.length;
                if (infEnd > maxEnd)
                    maxEnd = infEnd;
            }
        }
    }
}
