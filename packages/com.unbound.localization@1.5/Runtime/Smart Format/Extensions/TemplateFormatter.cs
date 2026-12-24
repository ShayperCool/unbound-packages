// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEngine.Localization.SmartFormat.Extensions
{
    [global::System.Serializable]
    public partial class TemplateFormatter : global::UnityEngine.Localization.SmartFormat.Core.Extensions.FormatterBase
    {
        private static readonly string[] k_DefaultNames = { "t" };

        [global::UnityEngine.SerializeField]
        private global::System.Collections.Generic.List<global::UnityEngine.Localization.SmartFormat.Extensions.TemplateFormatter.Template> m_Templates;

        public override string[] DefaultNames => k_DefaultNames;
        public global::UnityEngine.Localization.SmartFormat.SmartFormatter Formatter { get; set; }

        public TemplateFormatter() {}
        public void Clear() { m_Templates?.Clear(); }
        public override void OnAfterDeserialize()
        {
            base.OnAfterDeserialize();
        }
        public void Register(string templateName, string template) { }
        public bool Remove(string templateName) { return false; }
        public override bool TryEvaluateFormat(global::UnityEngine.Localization.SmartFormat.Core.Extensions.IFormattingInfo formattingInfo) { return false; }

        [global::System.Serializable]
        internal partial class Template
        {
            [global::UnityEngine.SerializeField]
            public string name;
            [global::UnityEngine.SerializeField]
            public string text;
        }
    }
}
