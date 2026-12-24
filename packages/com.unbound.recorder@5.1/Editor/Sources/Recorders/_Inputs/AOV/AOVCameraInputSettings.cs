// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;

namespace UnityEditor.Recorder.Input
{
    [Serializable]
    public class AOVCameraInputSettings : CameraInputSettings
    {
        public AOVCameraInputSettings()
        {
            Source = ImageSource.MainCamera;
        }

        protected internal override Type InputType => typeof(AOVCameraDebugFrameworkInput);
    }
}
