// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using UnityEngine;

namespace Unity.Notifications
{
    [Serializable]
    internal class DrawableResourceData
    {
        public string Id;
        public NotificationIconType Type;
        public Texture2D Asset;
    }
}
