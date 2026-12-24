using System;
using System.Runtime.CompilerServices;

namespace UnityEngine.U2D
{
    internal interface IPixelPerfectCamera
    {
        int assetsPPU { get; set; }
        int refResolutionX { get; set; }
        int refResolutionY { get; set; }
        bool upscaleRT { get; set; }
        bool pixelSnapping { get; set; }
        bool cropFrameX { get; set; }
        bool cropFrameY { get; set; }
        bool stretchFill { get; set; }
    }

    [Serializable]
    internal class PixelPerfectCameraInternal : ISerializationCallbackReceiver
    {
        [NonSerialized]
        private IPixelPerfectCamera m_Component;

        private PixelPerfectCamera m_SerializableComponent;

        internal float originalOrthoSize;
        internal bool hasPostProcessLayer;
        internal bool cropFrameXAndY = false;
        internal bool cropFrameXOrY = false;
        internal bool useStretchFill = false;
        internal int zoom = 1;
        internal bool useOffscreenRT = false;
        internal int offscreenRTWidth = 0;
        internal int offscreenRTHeight = 0;
        internal Rect pixelRect = Rect.zero;
        internal float orthoSize = 1.0f;
        internal float unitsPerPixel = 0.0f;
        internal int cinemachineVCamZoom = 1;

        internal PixelPerfectCameraInternal(IPixelPerfectCamera component)
        {
            m_Component = component;
        }

        public void OnBeforeSerialize()
        {
            m_SerializableComponent = m_Component as PixelPerfectCamera;
        }

        public void OnAfterDeserialize()
        {
            if (m_SerializableComponent != null)
                m_Component = m_SerializableComponent;
        }

        internal void CalculateCameraProperties(int screenWidth, int screenHeight)
        {
            if (m_Component == null || screenWidth <= 0 || screenHeight <= 0)
                return;

            int assetsPPU = Math.Max(1, m_Component.assetsPPU);
            int refResolutionX = Math.Max(1, m_Component.refResolutionX);
            int refResolutionY = Math.Max(1, m_Component.refResolutionY);
            bool upscaleRT = m_Component.upscaleRT;
            bool pixelSnapping = m_Component.pixelSnapping;
            bool cropFrameX = m_Component.cropFrameX;
            bool cropFrameY = m_Component.cropFrameY;
            bool stretchFill = m_Component.stretchFill;

            cropFrameXAndY = cropFrameY && cropFrameX;
            cropFrameXOrY = cropFrameY || cropFrameX;
            useStretchFill = cropFrameXAndY && stretchFill;

            int verticalZoom = screenHeight / refResolutionY;
            int horizontalZoom = screenWidth / refResolutionX;
            zoom = Math.Max(1, Math.Min(verticalZoom, horizontalZoom));

            useOffscreenRT = false;
            offscreenRTWidth = 0;
            offscreenRTHeight = 0;

            if (cropFrameXOrY)
            {
                if (!upscaleRT)
                {
                    if (useStretchFill)
                    {
                        useOffscreenRT = true;
                        offscreenRTWidth = zoom * refResolutionX;
                        offscreenRTHeight = zoom * refResolutionY;
                    }
                }
                else
                {
                    useOffscreenRT = true;
                    if (cropFrameXAndY)
                    {
                        offscreenRTWidth = refResolutionX;
                        offscreenRTHeight = refResolutionY;
                    }
                    else if (cropFrameY)
                    {
                        offscreenRTWidth = (screenWidth / zoom / 2) * 2;
                        offscreenRTHeight = refResolutionY;
                    }
                    else
                    {
                        offscreenRTWidth = refResolutionX;
                        offscreenRTHeight = (screenHeight / zoom / 2) * 2;
                    }
                }
            }
            else if (upscaleRT && zoom > 1)
            {
                useOffscreenRT = true;
                offscreenRTWidth = (screenWidth / zoom / 2) * 2;
                offscreenRTHeight = (screenHeight / zoom / 2) * 2;
            }

            pixelRect = Rect.zero;

            if (cropFrameXOrY && !upscaleRT && !useStretchFill)
            {
                if (cropFrameXAndY)
                {
                    pixelRect.width = zoom * refResolutionX;
                    pixelRect.height = zoom * refResolutionY;
                }
                else if (cropFrameY)
                {
                    pixelRect.width = screenWidth;
                    pixelRect.height = zoom * refResolutionY;
                }
                else
                {
                    pixelRect.width = zoom * refResolutionX;
                    pixelRect.height = screenHeight;
                }

                pixelRect.x = (screenWidth - (int)pixelRect.width) / 2;
                pixelRect.y = (screenHeight - (int)pixelRect.height) / 2;
            }
            else if (useOffscreenRT)
            {
                pixelRect = new Rect(0.0f, 0.0f, offscreenRTWidth, offscreenRTHeight);
            }

            if (cropFrameY)
            {
                orthoSize = (refResolutionY * 0.5f) / assetsPPU;
            }
            else if (cropFrameX)
            {
                float aspect = (pixelRect == Rect.zero || pixelRect.height <= 0.0f)
                    ? ((float)screenWidth / screenHeight)
                    : (pixelRect.width / pixelRect.height);
                orthoSize = ((refResolutionX / aspect) * 0.5f) / assetsPPU;
            }
            else if (upscaleRT && zoom > 1)
            {
                orthoSize = (offscreenRTHeight * 0.5f) / assetsPPU;
            }
            else
            {
                float pixelHeight = (pixelRect == Rect.zero) ? (float)screenHeight : pixelRect.height;
                orthoSize = (pixelHeight * 0.5f) / (zoom * assetsPPU);
            }

            if (upscaleRT || pixelSnapping)
                unitsPerPixel = 1.0f / assetsPPU;
            else
                unitsPerPixel = 1.0f / (zoom * assetsPPU);
        }

        internal Rect CalculatePostRenderPixelRect(float cameraAspect, int screenWidth, int screenHeight)
        {
            if (screenWidth <= 0 || screenHeight <= 0)
                return Rect.zero;

            Rect result = default;

            if (useStretchFill)
            {
                if (cameraAspect <= 0.0f)
                    cameraAspect = 1.0f;

                float screenAspect = (float)screenWidth / screenHeight;
                if (screenAspect > cameraAspect)
                {
                    result.height = screenHeight;
                    result.width = screenHeight * cameraAspect;
                    result.x = (screenWidth - (int)result.width) / 2;
                    result.y = 0.0f;
                }
                else
                {
                    result.width = screenWidth;
                    result.height = screenWidth / cameraAspect;
                    result.x = 0.0f;
                    result.y = (screenHeight - (int)result.height) / 2;
                }
            }
            else
            {
                result.width = zoom * offscreenRTWidth;
                result.height = zoom * offscreenRTHeight;
                result.x = (screenWidth - (int)result.width) / 2;
                result.y = (screenHeight - (int)result.height) / 2;
            }

            return result;
        }

        internal float CorrectCinemachineOrthoSize(float targetOrthoSize)
        {
            if (m_Component == null)
                return targetOrthoSize;

            return CorrectCinemachineOrthoSize(
                targetOrthoSize,
                m_Component.upscaleRT,
                m_Component.pixelSnapping,
                m_Component.assetsPPU);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal float CorrectCinemachineOrthoSize(float targetOrthoSize, bool upscaleRT, bool pixelSnapping, int assetsPPU)
        {
            float correctedOrthoSize;

            if (upscaleRT)
            {
                int vcamZoom = Mathf.RoundToInt(orthoSize / targetOrthoSize);
                if (vcamZoom < 1)
                    vcamZoom = 1;
                cinemachineVCamZoom = vcamZoom;
                correctedOrthoSize = orthoSize / vcamZoom;
            }
            else
            {
                float unzoomedOrtho = zoom * orthoSize;
                int vcamZoom = Mathf.RoundToInt(unzoomedOrtho / targetOrthoSize);
                if (vcamZoom < 1)
                    vcamZoom = 1;
                cinemachineVCamZoom = vcamZoom;
                correctedOrthoSize = unzoomedOrtho / vcamZoom;

                if (!pixelSnapping)
                {
                    int safePPU = assetsPPU > 0 ? assetsPPU : 1;
                    unitsPerPixel = 1.0f / (vcamZoom * safePPU);
                }
            }

            return correctedOrthoSize;
        }
    }
}
