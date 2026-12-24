// Clean-room Unbound Shader Graph contract types.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace UnityEditor.ShaderGraph.Drawing.Controls
{
    [global::System.Serializable]
    public partial class ButtonConfig
    {
        public string text;
    }

    [global::System.Serializable]
    public partial class PopupList
    {
        public int selectedEntry;
        public string[] popupEntries;
    }

    [global::System.Serializable]
    public partial struct ToggleData
    {
        public bool isOn;
        public bool isEnabled;
    }

}
