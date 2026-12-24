// Clean-room Unbound UGUI AnimationTriggers (MIT License)
using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace UnityEngine.UI
{
    [Serializable]
    public partial class AnimationTriggers
    {
        private const string kDefaultNormalAnimName = "Normal";
        private const string kDefaultHighlightedAnimName = "Highlighted";
        private const string kDefaultPressedAnimName = "Pressed";
        private const string kDefaultSelectedAnimName = "Selected";
        private const string kDefaultDisabledAnimName = "Disabled";

        [FormerlySerializedAs("normalTrigger")]
        [SerializeField] private string m_NormalTrigger = kDefaultNormalAnimName;
        [FormerlySerializedAs("highlightedTrigger")]
        [SerializeField] private string m_HighlightedTrigger = kDefaultHighlightedAnimName;
        [FormerlySerializedAs("pressedTrigger")]
        [SerializeField] private string m_PressedTrigger = kDefaultPressedAnimName;
        [FormerlySerializedAs("m_HighlightedTrigger")]
        [SerializeField] private string m_SelectedTrigger = kDefaultSelectedAnimName;
        [FormerlySerializedAs("disabledTrigger")]
        [SerializeField] private string m_DisabledTrigger = kDefaultDisabledAnimName;

        public string normalTrigger { get => m_NormalTrigger; set => m_NormalTrigger = value; }
        public string highlightedTrigger { get => m_HighlightedTrigger; set => m_HighlightedTrigger = value; }
        public string pressedTrigger { get => m_PressedTrigger; set => m_PressedTrigger = value; }
        public string selectedTrigger { get => m_SelectedTrigger; set => m_SelectedTrigger = value; }
        public string disabledTrigger { get => m_DisabledTrigger; set => m_DisabledTrigger = value; }
    }
}
