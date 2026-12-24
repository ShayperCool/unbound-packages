using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.U2D.Animation
{
    internal enum AnimationEventType
    {
        None = 0,
        SelectedSpriteChanged = 1,
        SkeletonPreviewPoseChanged = 2,
        SkeletonBindPoseChanged = 3,
        SkeletonTopologyChanged = 4,
        MeshChanged = 5,
        MeshPreviewChanged = 6,
        SkinningModuleModeChanged = 7,
        BoneSelectionChanged = 8,
        BoneNameChanged = 9,
        CharacterPartChanged = 10,
        ToolChanged = 11,
        RestoreBindPose = 12,
        Copy = 13,
        Paste = 14,
        BoneDepthChanged = 15,
        BoneColorChanged = 16
    }

    internal enum AnimationToolType
    {
        Unknown = 0,
        Visibililty = 1,
        PreviewPose = 2,
        EditBone = 3,
        CreateBone = 4,
        SplitBone = 5,
        ReparentBone = 6,
        EditGeometry = 7,
        CreateVertex = 8,
        CreateEdge = 9,
        SplitEdge = 10,
        GenerateGeometry = 11,
        WeightSlider = 12,
        WeightBrush = 13,
        BoneInfluence = 14,
        GenerateWeights = 15,
        Copy = 16,
        Paste = 17,
        Pivot = 18
    }

    [Serializable]
    internal struct AnimationEvent
    {
        public AnimationEventType sub_type;
        public int repeated_event;
        public string data;
    }

    [Serializable]
    internal struct AnimationToolUsageEvent
    {
        public int instance_id;
        public AnimationToolType animation_tool;
        public bool character_mode;
        public int time_start_s;
        public int time_end_s;
        public List<AnimationEvent> animation_events;
    }

    [Serializable]
    internal struct AnimationToolApplyEvent
    {
        public bool character_mode;
        public int instance_id;
        public int sprite_count;
        public int[] bone_sprite_count;
        public int[] bone_count;
        public int[] bone_depth;
        public int[] bone_chain_count;
        public int bone_root_count;
    }

    internal class AnalyticsJsonStorage
    {
        [Serializable]
        internal struct AnimationToolEvents
        {
            public List<AnimationToolUsageEvent> events;
            public AnimationToolApplyEvent applyEvent;
        }
    }

    [Serializable]
    internal class AnimationAnalytics
    {
    }
}
