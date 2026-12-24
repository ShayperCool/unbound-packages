// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEditor.Localization.Plugins.XLIFF.V20
{
    public enum attrType_type
    {
        fmt = 0,
        ui = 1,
        quote = 2,
        link = 3,
        image = 4,
        other = 5,
    }

    [global::System.Serializable]
    public partial class cp
    {
        public byte[] hex { get; set; }
        public cp() {}
    }

    [global::System.Serializable]
    public partial class data
    {
        public string[] Text { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.cp[] cp { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.dirValue dir { get; set; }
        public string id { get; set; }
        public string space { get; set; }
        public data() {}
    }

    public enum dirValue
    {
        ltr = 0,
        rtl = 1,
        auto = 2,
    }

    [global::System.Serializable]
    public partial class ec
    {
        public global::System.Xml.XmlAttribute[] AnyAttr { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.yesNo canCopy { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.yesNo canDelete { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.yesNo canOverlap { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.yesNoFirstNo canReorder { get; set; }
        public string copyOf { get; set; }
        public string dataRef { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.dirValue dir { get; set; }
        public bool dirSpecified { get; set; }
        public string disp { get; set; }
        public string equiv { get; set; }
        public string id { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.yesNo isolated { get; set; }
        public string startRef { get; set; }
        public string subFlows { get; set; }
        public string subType { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.attrType_type type { get; set; }
        public bool typeSpecified { get; set; }
        public ec() {}
    }

    [global::System.Serializable]
    public partial class em
    {
        public string startRef { get; set; }
        public em() {}
    }

    [global::System.Serializable]
    public partial class group : global::UnityEditor.Localization.Plugins.XLIFF.Common.IGroup
    {
        public global::System.Xml.XmlElement[] Any { get; set; }
        public global::System.Xml.XmlAttribute[] AnyAttr { get; set; }
        public int GroupCount { get => default; }
        public string Id { get; set; }
        public global::System.Collections.Generic.List<object> Items { get; set; }
        public string Name { get; set; }
        public int NoteCount { get => default; }
        public int TranslationUnitCount { get => default; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.yesNo canResegment { get; set; }
        public bool canResegmentSpecified { get; set; }
        public string id { get; set; }
        public string name { get; set; }
        public global::System.Collections.Generic.List<global::UnityEditor.Localization.Plugins.XLIFF.V20.note> notes { get; set; }
        public string space { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.dirValue srcDir { get; set; }
        public bool srcDirSpecified { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.yesNo translate { get; set; }
        public bool translateSpecified { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.dirValue trgDir { get; set; }
        public bool trgDirSpecified { get; set; }
        public string type { get; set; }
        public group() {}
        public void AddGroup(global::UnityEditor.Localization.Plugins.XLIFF.Common.IGroup grp) {  }
        public global::UnityEditor.Localization.Plugins.XLIFF.Common.IGroup AddNewGroup() { return default; }
        public global::UnityEditor.Localization.Plugins.XLIFF.Common.INote AddNewNote() { return default; }
        public global::UnityEditor.Localization.Plugins.XLIFF.Common.ITranslationUnit AddNewTranslationUnit() { return default; }
        public void AddNote(global::UnityEditor.Localization.Plugins.XLIFF.Common.INote n) {  }
        public void AddTranslationUnit(global::UnityEditor.Localization.Plugins.XLIFF.Common.ITranslationUnit tu) {  }
        public global::UnityEditor.Localization.Plugins.XLIFF.Common.IGroup GetGroup(int index) { return default; }
        public global::UnityEditor.Localization.Plugins.XLIFF.Common.INote GetNote(int index) { return default; }
        public global::UnityEditor.Localization.Plugins.XLIFF.Common.ITranslationUnit GetTranslationUnit(int index) { return default; }
        public void RemoveGroup(global::UnityEditor.Localization.Plugins.XLIFF.Common.IGroup grp) {  }
        public void RemoveNote(global::UnityEditor.Localization.Plugins.XLIFF.Common.INote n) {  }
        public void RemoveTranslationUnit(global::UnityEditor.Localization.Plugins.XLIFF.Common.ITranslationUnit tu) {  }
    }

    [global::System.Serializable]
    public partial class ignorable
    {
        public string id { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.source source { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.target target { get; set; }
        public ignorable() {}
    }

    [global::System.Serializable]
    public partial class mrk
    {
        public global::System.Xml.XmlAttribute[] AnyAttr { get; set; }
        public object[] Items { get; set; }
        public string[] Text { get; set; }
        public string id { get; set; }
        public string @ref { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.yesNo translate { get; set; }
        public bool translateSpecified { get; set; }
        public string type { get; set; }
        public string value { get; set; }
        public mrk() {}
    }

    [global::System.Serializable]
    public partial class note : global::UnityEditor.Localization.Plugins.XLIFF.Common.INote
    {
        public global::System.Xml.XmlAttribute[] AnyAttr { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.Common.NoteType AppliesTo { get; set; }
        public string NoteText { get; set; }
        public string[] Text { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.appliesTo appliesTo { get; set; }
        public bool appliesToSpecified { get; set; }
        public string category { get; set; }
        public string id { get; set; }
        public string priority { get; set; }
        public note() {}
    }

    [global::System.Serializable]
    public partial class notes
    {
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.note[] note { get; set; }
        public notes() {}
    }

    [global::System.Serializable]
    public partial class originalData
    {
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.data[] data { get; set; }
        public originalData() {}
    }

    [global::System.Serializable]
    public partial class pc
    {
        public global::System.Xml.XmlAttribute[] AnyAttr { get; set; }
        public object[] Items { get; set; }
        public string[] Text { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.yesNo canCopy { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.yesNo canDelete { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.yesNo canOverlap { get; set; }
        public bool canOverlapSpecified { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.yesNoFirstNo canReorder { get; set; }
        public string copyOf { get; set; }
        public string dataRefEnd { get; set; }
        public string dataRefStart { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.dirValue dir { get; set; }
        public bool dirSpecified { get; set; }
        public string dispEnd { get; set; }
        public string dispStart { get; set; }
        public string equivEnd { get; set; }
        public string equivStart { get; set; }
        public string id { get; set; }
        public string subFlowsEnd { get; set; }
        public string subFlowsStart { get; set; }
        public string subType { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.attrType_type type { get; set; }
        public bool typeSpecified { get; set; }
        public pc() {}
    }

    [global::System.Serializable]
    public partial class ph
    {
        public global::System.Xml.XmlAttribute[] AnyAttr { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.yesNo canCopy { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.yesNo canDelete { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.yesNoFirstNo canReorder { get; set; }
        public string copyOf { get; set; }
        public string dataRef { get; set; }
        public string disp { get; set; }
        public string equiv { get; set; }
        public string id { get; set; }
        public string subFlows { get; set; }
        public string subType { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.attrType_type type { get; set; }
        public bool typeSpecified { get; set; }
        public ph() {}
    }

    [global::System.Serializable]
    public partial class sc
    {
        public global::System.Xml.XmlAttribute[] AnyAttr { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.yesNo canCopy { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.yesNo canDelete { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.yesNo canOverlap { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.yesNoFirstNo canReorder { get; set; }
        public string copyOf { get; set; }
        public string dataRef { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.dirValue dir { get; set; }
        public bool dirSpecified { get; set; }
        public string disp { get; set; }
        public string equiv { get; set; }
        public string id { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.yesNo isolated { get; set; }
        public string subFlows { get; set; }
        public string subType { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.attrType_type type { get; set; }
        public bool typeSpecified { get; set; }
        public sc() {}
    }

    [global::System.Serializable]
    public partial class segment
    {
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.yesNo canResegment { get; set; }
        public bool canResegmentSpecified { get; set; }
        public string id { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.source source { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.stateType state { get; set; }
        public string subState { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.target target { get; set; }
        public segment() {}
    }

    [global::System.Serializable]
    public partial class skeleton
    {
        public global::System.Xml.XmlNode[] Any { get; set; }
        public string href { get; set; }
        public skeleton() {}
    }

    [global::System.Serializable]
    public partial class sm
    {
        public global::System.Xml.XmlAttribute[] AnyAttr { get; set; }
        public string id { get; set; }
        public string @ref { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.yesNo translate { get; set; }
        public bool translateSpecified { get; set; }
        public string type { get; set; }
        public string value { get; set; }
        public sm() {}
    }

    [global::System.Serializable]
    public partial class source
    {
        public object[] Items { get; set; }
        public string[] Text { get; set; }
        public string lang { get; set; }
        public string space { get; set; }
        public source() {}
    }

    public enum stateType
    {
        initial = 0,
        translated = 1,
        reviewed = 2,
        final = 3,
    }

    [global::System.Serializable]
    public partial class target
    {
        public object[] Items { get; set; }
        public string[] Text { get; set; }
        public string lang { get; set; }
        public string order { get; set; }
        public string space { get; set; }
        public target() {}
    }

    [global::System.Serializable]
    public partial class unit : global::UnityEditor.Localization.Plugins.XLIFF.Common.ITranslationUnit
    {
        public global::System.Xml.XmlElement[] Any { get; set; }
        public global::System.Xml.XmlAttribute[] AnyAttr { get; set; }
        public string Id { get; set; }
        public object[] Items { get; set; }
        public string Name { get; set; }
        public int NoteCount { get => default; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.segment Segment { get => default; }
        public string Source { get; set; }
        public string Target { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.yesNo canResegment { get; set; }
        public bool canResegmentSpecified { get; set; }
        public string id { get; set; }
        public string name { get; set; }
        public global::System.Collections.Generic.List<global::UnityEditor.Localization.Plugins.XLIFF.V20.note> notes { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.data[] originalData { get; set; }
        public string space { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.dirValue srcDir { get; set; }
        public bool srcDirSpecified { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.yesNo translate { get; set; }
        public bool translateSpecified { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V20.dirValue trgDir { get; set; }
        public bool trgDirSpecified { get; set; }
        public string type { get; set; }
        public unit() {}
        public global::UnityEditor.Localization.Plugins.XLIFF.Common.INote AddNewNote() { return default; }
        public void AddNote(global::UnityEditor.Localization.Plugins.XLIFF.Common.INote note) {  }
        public global::UnityEditor.Localization.Plugins.XLIFF.Common.INote GetNote(int index) { return default; }
        public void RemoveNote(global::UnityEditor.Localization.Plugins.XLIFF.Common.INote note) {  }
    }

    [global::System.Serializable]
    public partial class xliff : global::UnityEditor.Localization.Plugins.XLIFF.Common.IXliffDocument
    {
        public global::System.Xml.XmlAttribute[] AnyAttr { get; set; }
        public int FileCount { get => default; }
        public string SourceLanguage { get; set; }
        public string TargetLanguage { get; set; }
        public string Version { get => default; }
        public global::System.Collections.Generic.List<global::UnityEditor.Localization.Plugins.XLIFF.V20.@file> @file { get; set; }
        public string space { get; set; }
        public string srcLang { get; set; }
        public string trgLang { get; set; }
        public string version { get; set; }
        public xliff() {}
        public void AddFile(global::UnityEditor.Localization.Plugins.XLIFF.Common.IFile f) {  }
        public global::UnityEditor.Localization.Plugins.XLIFF.Common.IFile AddNewFile() { return default; }
        public global::UnityEditor.Localization.Plugins.XLIFF.Common.IFile GetFile(int index) { return default; }
        public void RemoveFile(global::UnityEditor.Localization.Plugins.XLIFF.Common.IFile f) {  }
        public void Serialize(global::System.IO.Stream stream) {  }
    }

    public enum yesNo
    {
        yes = 0,
        no = 1,
    }

    public enum yesNoFirstNo
    {
        yes = 0,
        firstNo = 1,
        no = 2,
    }

}
