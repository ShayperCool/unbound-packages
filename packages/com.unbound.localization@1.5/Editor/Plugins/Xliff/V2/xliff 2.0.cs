// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEditor.Localization.Plugins.XLIFF.V20
{
    [global::System.Serializable]
    public partial class @file : global::UnityEditor.Localization.Plugins.XLIFF.Common.IFile
    {
        public global::System.Xml.XmlElement[] Any { get; set; }
        public global::System.Xml.XmlAttribute[] AnyAttr { get; set; }
        public int GroupCount { get => default; }
        public string Id { get; set; }
        public global::System.Collections.Generic.List<object> Items { get; set; }
        public int NoteCount { get => default; }
        public string Original { get; set; }
        public int TranslationUnitCount { get => default; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.yesNo canResegment { get; set; }
        public string id { get; set; }
        public global::System.Collections.Generic.List<global::UnityEditor.Localization.Plugins.XLIFF.V20.note> notes { get; set; }
        public string original { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.skeleton skeleton { get; set; }
        public string space { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.dirValue srcDir { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.yesNo translate { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.dirValue trgDir { get; set; }
        public @file() {}
        public void AddGroup(global::UnityEditor.Localization.Plugins.XLIFF.Common.IGroup grp) {  }
        public global::UnityEditor.Localization.Plugins.XLIFF.Common.IGroup AddNewGroup() { return default; }
        public global::UnityEditor.Localization.Plugins.XLIFF.Common.INote AddNewNote() { return default; }
        public global::UnityEditor.Localization.Plugins.XLIFF.Common.ITranslationUnit AddNewTranslationUnit() { return default; }
        public void AddNote(global::UnityEditor.Localization.Plugins.XLIFF.Common.INote note) {  }
        public void AddTranslationUnit(global::UnityEditor.Localization.Plugins.XLIFF.Common.ITranslationUnit tu) {  }
        public global::UnityEditor.Localization.Plugins.XLIFF.Common.IGroup GetGroup(int index) { return default; }
        public global::UnityEditor.Localization.Plugins.XLIFF.Common.INote GetNote(int index) { return default; }
        public global::UnityEditor.Localization.Plugins.XLIFF.Common.ITranslationUnit GetTranslationUnit(int index) { return default; }
        public void RemoveGroup(global::UnityEditor.Localization.Plugins.XLIFF.Common.IGroup grp) {  }
        public void RemoveNote(global::UnityEditor.Localization.Plugins.XLIFF.Common.INote note) {  }
        public void RemoveTranslationUnit(global::UnityEditor.Localization.Plugins.XLIFF.Common.ITranslationUnit tu) {  }
    }

}
