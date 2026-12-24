#if VFX_HAS_TIMELINE
using System;
using System.Collections.Generic;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEngine.VFX.Utility;

namespace UnityEngine.VFX
{
    internal enum PlayableTimeSpace
    {
        AfterClipStart = 0,
        BeforeClipEnd = 1,
        Absolute = 2
    }

    [Serializable]
    internal abstract class EventAttribute
    {
        public ExposedProperty id;

        public abstract bool ApplyToVFX(VFXEventAttribute eventAttribute);
    }

    [Serializable]
    internal abstract class EventAttributeValue<T> : EventAttribute
    {
        public T value;
    }

    [Serializable]
    internal class EventAttributeBool : EventAttributeValue<bool>
    {
        public override bool ApplyToVFX(VFXEventAttribute eventAttribute)
        {
            if (eventAttribute == null || id == null || !eventAttribute.HasBool((int)id)) return false;
            eventAttribute.SetBool((int)id, value);
            return true;
        }
    }

    [Serializable]
    internal class EventAttributeFloat : EventAttributeValue<float>
    {
        public override bool ApplyToVFX(VFXEventAttribute eventAttribute)
        {
            if (eventAttribute == null || id == null || !eventAttribute.HasFloat((int)id)) return false;
            eventAttribute.SetFloat((int)id, value);
            return true;
        }
    }

    [Serializable]
    internal class EventAttributeInt : EventAttributeValue<int>
    {
        public override bool ApplyToVFX(VFXEventAttribute eventAttribute)
        {
            if (eventAttribute == null || id == null || !eventAttribute.HasInt((int)id)) return false;
            eventAttribute.SetInt((int)id, value);
            return true;
        }
    }

    [Serializable]
    internal class EventAttributeUInt : EventAttributeValue<uint>
    {
        public override bool ApplyToVFX(VFXEventAttribute eventAttribute)
        {
            if (eventAttribute == null || id == null || !eventAttribute.HasUint((int)id)) return false;
            eventAttribute.SetUint((int)id, value);
            return true;
        }
    }

    [Serializable]
    internal class EventAttributeVector2 : EventAttributeValue<Vector2>
    {
        public override bool ApplyToVFX(VFXEventAttribute eventAttribute)
        {
            if (eventAttribute == null || id == null || !eventAttribute.HasVector2((int)id)) return false;
            eventAttribute.SetVector2((int)id, value);
            return true;
        }
    }

    [Serializable]
    internal class EventAttributeVector3 : EventAttributeValue<Vector3>
    {
        public override bool ApplyToVFX(VFXEventAttribute eventAttribute)
        {
            if (eventAttribute == null || id == null || !eventAttribute.HasVector3((int)id)) return false;
            eventAttribute.SetVector3((int)id, value);
            return true;
        }
    }

    [Serializable]
    internal class EventAttributeColor : EventAttributeVector3
    {
    }

    [Serializable]
    internal class EventAttributeVector4 : EventAttributeValue<Vector4>
    {
        public override bool ApplyToVFX(VFXEventAttribute eventAttribute)
        {
            if (eventAttribute == null || id == null || !eventAttribute.HasVector4((int)id)) return false;
            eventAttribute.SetVector4((int)id, value);
            return true;
        }
    }

    [Serializable]
    internal struct EventAttributes
    {
        [SerializeReference]
        public EventAttribute[] content;
    }

    [Serializable]
    internal struct VisualEffectPlayableSerializedEventNoColor
    {
        public double time;
        public PlayableTimeSpace timeSpace;
        public ExposedProperty name;
        public EventAttributes eventAttributes;
    }

    [Serializable]
    internal struct VisualEffectPlayableSerializedEvent
    {
        public Color editorColor;
        public double time;
        public PlayableTimeSpace timeSpace;
        public ExposedProperty name;
        public EventAttributes eventAttributes;
    }

    [Serializable]
    internal class VisualEffectControlClip : PlayableAsset, ITimelineClipAsset
    {
        public enum ReinitMode
        {
            None = 0,
            OnEnter = 1,
            OnExit = 2,
            OnEnterOrExit = 3
        }

        [Serializable]
        public struct PrewarmClipSettings
        {
            public bool enable;
            public uint stepCount;
            public float deltaTime;
            public ExposedProperty eventName;
        }

        [Serializable]
        public struct ClipEvent
        {
            public Color editorColor;
            public VisualEffectPlayableSerializedEventNoColor enter;
            public VisualEffectPlayableSerializedEventNoColor exit;
        }

        public bool scrubbing = true;
        public uint startSeed = 0;
        public ReinitMode reinit = ReinitMode.OnEnterOrExit;
        public PrewarmClipSettings prewarm = new PrewarmClipSettings
        {
            enable = false,
            stepCount = 20,
            deltaTime = 0.05f,
            eventName = "OnPlay"
        };
        public List<ClipEvent> clipEvents = new List<ClipEvent>();
        public List<VisualEffectPlayableSerializedEvent> singleEvents = new List<VisualEffectPlayableSerializedEvent>();

        public ClipCaps clipCaps => ClipCaps.None;

        public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
        {
            var playable = ScriptPlayable<VisualEffectControlPlayableBehaviour>.Create(graph);
            var behaviour = playable.GetBehaviour();
            behaviour.scrubbing = scrubbing;
            behaviour.startSeed = startSeed;
            behaviour.reinit = reinit;
            behaviour.prewarm = prewarm;
            behaviour.clipEvents = clipEvents;
            behaviour.singleEvents = singleEvents;
            return playable;
        }
    }
}
#endif
