#if VFX_HAS_TIMELINE
using System.Collections.Generic;
using UnityEngine.Playables;

namespace UnityEngine.VFX
{
    internal class VisualEffectControlPlayableBehaviour : PlayableBehaviour
    {
        public bool scrubbing;
        public uint startSeed;
        public VisualEffectControlClip.ReinitMode reinit;
        public VisualEffectControlClip.PrewarmClipSettings prewarm;
        public List<VisualEffectControlClip.ClipEvent> clipEvents;
        public List<VisualEffectPlayableSerializedEvent> singleEvents;

        internal bool isActive;
        internal double lastLocalTime = double.NegativeInfinity;
        internal bool[] activeClipEventMask;
    }
}
#endif
