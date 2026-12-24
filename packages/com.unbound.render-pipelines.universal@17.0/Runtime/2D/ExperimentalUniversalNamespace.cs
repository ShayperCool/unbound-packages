// Clean-room legacy namespace bridge so packages referencing UnityEngine.Experimental.Rendering.Universal.PixelPerfectCamera compile cleanly.
using System;

namespace UnityEngine.Experimental.Rendering.Universal
{
    internal static class ExperimentalUniversal2DNamespaceAnchor { }

    [Obsolete("Moved to UnityEngine.Rendering.Universal.PixelPerfectCamera", false)]
    internal class PixelPerfectCamera : UnityEngine.Rendering.Universal.PixelPerfectCamera
    {
    }
}
