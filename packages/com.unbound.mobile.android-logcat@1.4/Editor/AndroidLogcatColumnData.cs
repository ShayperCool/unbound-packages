// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using UnityEngine;

namespace Unity.Android.Logcat
{
    [Serializable]
    internal class ColumnData
    {
        public float width;
        public bool enabled = true;

        [NonSerialized]
        public GUIContent content;
        [NonSerialized]
        public Rect itemSize;
        [NonSerialized]
        public bool splitterDragging;
        [NonSerialized]
        public float splitterDragStartMouseValue;
        [NonSerialized]
        public float splitterDragStartWidthValue;
    }
}
