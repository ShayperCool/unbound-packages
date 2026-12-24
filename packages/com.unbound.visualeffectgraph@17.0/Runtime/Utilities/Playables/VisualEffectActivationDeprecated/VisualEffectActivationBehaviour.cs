#if VFX_HAS_TIMELINE
using System;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.VFX;
using UnityEngine.VFX.Utility;

[Serializable]
internal class VisualEffectActivationBehaviour : PlayableBehaviour
{
    public enum AttributeType
    {
        Float = 1,
        Float2 = 2,
        Float3 = 3,
        Float4 = 4,
        Int32 = 5,
        Uint32 = 6,
        Boolean = 17
    }

    [Serializable]
    public struct EventState
    {
        public ExposedProperty attribute;
        public AttributeType type;
        public float[] values;
    }

    [SerializeField]
    public ExposedProperty onClipEnter = "OnPlay";

    [SerializeField]
    public ExposedProperty onClipExit = "OnStop";

    [SerializeField]
    public EventState[] clipEnterEventAttributes;

    [SerializeField]
    public EventState[] clipExitEventAttributes;

    public override void OnBehaviourPlay(Playable playable, FrameData info)
    {
        if (info.output.GetUserData() is VisualEffect vfx && onClipEnter != null)
            SendWithAttributes(vfx, onClipEnter, clipEnterEventAttributes);
    }

    public override void OnBehaviourPause(Playable playable, FrameData info)
    {
        if (info.output.GetUserData() is VisualEffect vfx && onClipExit != null)
            SendWithAttributes(vfx, onClipExit, clipExitEventAttributes);
    }

    private static void SendWithAttributes(VisualEffect vfx, ExposedProperty eventName, EventState[] states)
    {
        if (vfx == null) return;
        if (states == null || states.Length == 0)
        {
            vfx.SendEvent((int)eventName);
            return;
        }
        using (var attr = vfx.CreateVFXEventAttribute())
        {
            if (attr == null) return;
            for (int i = 0; i < states.Length; i++)
            {
                var s = states[i];
                if (s.attribute == null || s.values == null) continue;
                int id = (int)s.attribute;
                switch (s.type)
                {
                    case AttributeType.Float:
                        if (s.values.Length >= 1) attr.SetFloat(id, s.values[0]);
                        break;
                    case AttributeType.Float2:
                        if (s.values.Length >= 2) attr.SetVector2(id, new Vector2(s.values[0], s.values[1]));
                        break;
                    case AttributeType.Float3:
                        if (s.values.Length >= 3) attr.SetVector3(id, new Vector3(s.values[0], s.values[1], s.values[2]));
                        break;
                    case AttributeType.Float4:
                        if (s.values.Length >= 4) attr.SetVector4(id, new Vector4(s.values[0], s.values[1], s.values[2], s.values[3]));
                        break;
                    case AttributeType.Int32:
                        if (s.values.Length >= 1) attr.SetInt(id, (int)s.values[0]);
                        break;
                    case AttributeType.Uint32:
                        if (s.values.Length >= 1) attr.SetUint(id, (uint)s.values[0]);
                        break;
                    case AttributeType.Boolean:
                        if (s.values.Length >= 1) attr.SetBool(id, s.values[0] != 0f);
                        break;
                }
            }
            vfx.SendEvent((int)eventName, attr);
        }
    }
}
#endif
