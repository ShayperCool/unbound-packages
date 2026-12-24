#if VFX_HAS_TIMELINE
using System.Collections.Generic;
using UnityEngine.Playables;
using UnityEngine.VFX.Utility;

namespace UnityEngine.VFX
{
    internal class VisualEffectControlTrackMixerBehaviour : PlayableBehaviour
    {
        public VisualEffectControlTrack.ReinitMode reinit = VisualEffectControlTrack.ReinitMode.OnEnableOrDisable;

        private VisualEffect m_BoundVfx;
        private VFXEventAttribute m_EventAttr;
        private bool m_TrackStarted;

        public override void OnGraphStop(Playable playable)
        {
            if (m_BoundVfx != null)
            {
                int inputCount = playable.GetInputCount();
                for (int i = 0; i < inputCount; i++)
                {
                    var inputPlayable = (ScriptPlayable<VisualEffectControlPlayableBehaviour>)playable.GetInput(i);
                    var behaviour = inputPlayable.GetBehaviour();
                    if (behaviour != null && behaviour.isActive)
                    {
                        HandleClipExit(m_BoundVfx, behaviour);
                    }
                }

                if (m_TrackStarted && (reinit == VisualEffectControlTrack.ReinitMode.OnDisable || reinit == VisualEffectControlTrack.ReinitMode.OnEnableOrDisable))
                {
                    m_BoundVfx.Reinit();
                }
            }

            m_TrackStarted = false;
            DisposeEventAttr();
            m_BoundVfx = null;
        }

        public override void OnPlayableDestroy(Playable playable)
        {
            DisposeEventAttr();
            m_BoundVfx = null;
        }

        private void DisposeEventAttr()
        {
            if (m_EventAttr != null)
            {
                m_EventAttr.Dispose();
                m_EventAttr = null;
            }
        }

        private VFXEventAttribute GetOrCreateEventAttr(VisualEffect vfx)
        {
            if (m_EventAttr == null && vfx != null)
                m_EventAttr = vfx.CreateVFXEventAttribute();
            return m_EventAttr;
        }

        public override void ProcessFrame(Playable playable, FrameData info, object playerData)
        {
            var vfx = playerData as VisualEffect;
            if (vfx == null)
                return;

            if (!ReferenceEquals(m_BoundVfx, vfx))
            {
                DisposeEventAttr();
                m_BoundVfx = vfx;
                m_TrackStarted = false;
            }

            if (!m_TrackStarted)
            {
                m_TrackStarted = true;
                if (reinit == VisualEffectControlTrack.ReinitMode.OnEnable || reinit == VisualEffectControlTrack.ReinitMode.OnEnableOrDisable)
                    vfx.Reinit();
            }

            int inputCount = playable.GetInputCount();
            for (int i = 0; i < inputCount; i++)
            {
                float weight = playable.GetInputWeight(i);
                var inputPlayable = (ScriptPlayable<VisualEffectControlPlayableBehaviour>)playable.GetInput(i);
                var behaviour = inputPlayable.GetBehaviour();
                if (behaviour == null)
                    continue;

                bool nowActive = weight > 0f;
                if (nowActive && !behaviour.isActive)
                {
                    HandleClipEnter(vfx, behaviour);
                }
                else if (!nowActive && behaviour.isActive)
                {
                    HandleClipExit(vfx, behaviour);
                }

                if (!nowActive)
                    continue;

                double localTime = inputPlayable.GetTime();
                double duration = inputPlayable.GetDuration();
                double prevTime = behaviour.lastLocalTime;
                if (double.IsNegativeInfinity(prevTime) || localTime < prevTime)
                    prevTime = -1e-6;

                ProcessClipEvents(vfx, behaviour, prevTime, localTime, duration);
                ProcessSingleEvents(vfx, behaviour, prevTime, localTime, duration);
                behaviour.lastLocalTime = localTime;

                if (behaviour.scrubbing && info.deltaTime > 0f)
                    vfx.Simulate(info.deltaTime, 1);
            }
        }

        private void HandleClipEnter(VisualEffect vfx, VisualEffectControlPlayableBehaviour behaviour)
        {
            behaviour.isActive = true;
            behaviour.lastLocalTime = double.NegativeInfinity;

            int clipEventCount = behaviour.clipEvents != null ? behaviour.clipEvents.Count : 0;
            if (clipEventCount > 0)
            {
                if (behaviour.activeClipEventMask == null || behaviour.activeClipEventMask.Length != clipEventCount)
                    behaviour.activeClipEventMask = new bool[clipEventCount];
                else
                {
                    for (int i = 0; i < clipEventCount; i++)
                        behaviour.activeClipEventMask[i] = false;
                }
            }

            if (behaviour.startSeed != 0u)
                vfx.startSeed = behaviour.startSeed;

            if (behaviour.reinit == VisualEffectControlClip.ReinitMode.OnEnter || behaviour.reinit == VisualEffectControlClip.ReinitMode.OnEnterOrExit)
                vfx.Reinit();

            if (behaviour.prewarm.enable && behaviour.prewarm.stepCount > 0u && behaviour.prewarm.deltaTime > 0f)
            {
                if (behaviour.prewarm.eventName != null)
                {
                    int evtId = (int)behaviour.prewarm.eventName;
                    if (evtId != 0)
                        vfx.SendEvent(evtId);
                }
                vfx.Simulate(behaviour.prewarm.deltaTime, behaviour.prewarm.stepCount);
            }
        }

        private void HandleClipExit(VisualEffect vfx, VisualEffectControlPlayableBehaviour behaviour)
        {
            if (behaviour.clipEvents != null && behaviour.activeClipEventMask != null)
            {
                int count = behaviour.clipEvents.Count;
                for (int i = 0; i < count && i < behaviour.activeClipEventMask.Length; i++)
                {
                    if (behaviour.activeClipEventMask[i])
                    {
                        behaviour.activeClipEventMask[i] = false;
                        SendSerializedEvent(vfx, behaviour.clipEvents[i].exit.name, behaviour.clipEvents[i].exit.eventAttributes);
                    }
                }
            }

            if (behaviour.reinit == VisualEffectControlClip.ReinitMode.OnExit || behaviour.reinit == VisualEffectControlClip.ReinitMode.OnEnterOrExit)
                vfx.Reinit();

            behaviour.isActive = false;
            behaviour.lastLocalTime = double.NegativeInfinity;
        }

        private void ProcessClipEvents(VisualEffect vfx, VisualEffectControlPlayableBehaviour behaviour, double prevTime, double localTime, double duration)
        {
            var clipEvents = behaviour.clipEvents;
            if (clipEvents == null || clipEvents.Count == 0)
                return;

            var mask = behaviour.activeClipEventMask;
            for (int i = 0; i < clipEvents.Count; i++)
            {
                var ce = clipEvents[i];
                double enterT = ResolveEventTime(ce.enter.time, ce.enter.timeSpace, duration);
                double exitT = ResolveEventTime(ce.exit.time, ce.exit.timeSpace, duration);

                bool wasEntered = mask != null && i < mask.Length && mask[i];
                if (!wasEntered && localTime >= enterT && localTime < exitT)
                {
                    if (mask != null && i < mask.Length)
                        mask[i] = true;
                    SendSerializedEvent(vfx, ce.enter.name, ce.enter.eventAttributes);
                }
                else if (wasEntered && localTime >= exitT)
                {
                    if (mask != null && i < mask.Length)
                        mask[i] = false;
                    SendSerializedEvent(vfx, ce.exit.name, ce.exit.eventAttributes);
                }
            }
        }

        private void ProcessSingleEvents(VisualEffect vfx, VisualEffectControlPlayableBehaviour behaviour, double prevTime, double localTime, double duration)
        {
            var singles = behaviour.singleEvents;
            if (singles == null || singles.Count == 0)
                return;

            for (int i = 0; i < singles.Count; i++)
            {
                var se = singles[i];
                double t = ResolveEventTime(se.time, se.timeSpace, duration);
                if (t > prevTime && t <= localTime)
                {
                    SendSerializedEvent(vfx, se.name, se.eventAttributes);
                }
            }
        }

        private static double ResolveEventTime(double time, PlayableTimeSpace space, double duration)
        {
            switch (space)
            {
                case PlayableTimeSpace.BeforeClipEnd:
                    return duration - time;
                case PlayableTimeSpace.AfterClipStart:
                case PlayableTimeSpace.Absolute:
                default:
                    return time;
            }
        }

        private void SendSerializedEvent(VisualEffect vfx, ExposedProperty name, EventAttributes attrs)
        {
            if (name == null)
                return;
            int id = (int)name;
            if (id == 0)
                return;

            var content = attrs.content;
            if (content != null && content.Length > 0)
            {
                var attr = GetOrCreateEventAttr(vfx);
                if (attr != null)
                {
                    for (int i = 0; i < content.Length; i++)
                        content[i]?.ApplyToVFX(attr);
                    vfx.SendEvent(id, attr);
                    return;
                }
            }
            vfx.SendEvent(id);
        }
    }
}
#endif
