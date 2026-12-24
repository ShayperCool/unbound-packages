using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace UnityEngine.Rendering.Universal
{
    internal class CopyCameraSortingLayerPass
    {
        internal static void ConfigureDescriptor(
            Downsampling downsamplingMethod,
            ref RenderTextureDescriptor descriptor,
            out FilterMode filterMode)
        {
            descriptor.msaaSamples = 1;
            descriptor.depthStencilFormat = GraphicsFormat.None;

            switch (downsamplingMethod)
            {
                case Downsampling._2xBilinear:
                    descriptor.width = Mathf.Max(1, descriptor.width / 2);
                    descriptor.height = Mathf.Max(1, descriptor.height / 2);
                    filterMode = FilterMode.Bilinear;
                    break;
                case Downsampling._4xBox:
                    descriptor.width = Mathf.Max(1, descriptor.width / 4);
                    descriptor.height = Mathf.Max(1, descriptor.height / 4);
                    filterMode = FilterMode.Point;
                    break;
                case Downsampling._4xBilinear:
                    descriptor.width = Mathf.Max(1, descriptor.width / 4);
                    descriptor.height = Mathf.Max(1, descriptor.height / 4);
                    filterMode = FilterMode.Bilinear;
                    break;
                case Downsampling.None:
                default:
                    filterMode = FilterMode.Point;
                    break;
            }
        }
    }
}
