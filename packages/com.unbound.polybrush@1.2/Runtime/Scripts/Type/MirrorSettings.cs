// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;

namespace UnityEngine.Polybrush
{
    [Serializable]
    internal struct MirrorSettings
    {
        public BrushMirror Axes;
        public MirrorCoordinateSpace Space;

        internal MirrorSettings(BrushMirror axes, MirrorCoordinateSpace space)
        {
            Axes = axes;
            Space = space;
        }
    }
}
