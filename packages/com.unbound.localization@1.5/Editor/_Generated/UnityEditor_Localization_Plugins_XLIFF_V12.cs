// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEditor.Localization.Plugins.XLIFF.V12
{
    public enum AttrType_Version
    {
        Item12 = 0,
        Item11 = 1,
        Item10 = 2,
    }

    public enum AttrType_YesNo
    {
        yes = 0,
        no = 1,
    }

    public enum AttrType_annotates
    {
        source = 0,
        target = 1,
        general = 2,
    }

    public enum AttrType_assoc
    {
        preceding = 0,
        following = 1,
        both = 2,
    }

    [global::System.Serializable]
    public partial class ElemType_ExternalReference
    {
        public object Item { get; set; }
        public ElemType_ExternalReference() {}
    }

    public enum ItemsChoiceType
    {
        countgroup = 0,
        glossary = 1,
        note = 2,
        reference = 3,
        tool = 4,
    }

    [global::System.Serializable]
    public partial class alttrans
    {
        public global::System.Xml.XmlElement[] Any { get; set; }
        public global::System.Xml.XmlAttribute[] AnyAttr { get; set; }
        public string alttranstype { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V12.contextgroup[] contextgroup { get; set; }
        public string coord { get; set; }
        public string crc { get; set; }
        public string cssstyle { get; set; }
        public string datatype { get; set; }
        public string exstyle { get; set; }
        public string extradata { get; set; }
        public string extype { get; set; }
        public string font { get; set; }
        public string helpid { get; set; }
        public string lang { get; set; }
        public string matchquality { get; set; }
        public string menu { get; set; }
        public string menuname { get; set; }
        public string menuoption { get; set; }
        public string mid { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V12.note[] note { get; set; }
        public string origin { get; set; }
        public string phasename { get; set; }
        public string resname { get; set; }
        public string restype { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V12.segsource segsource { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V12.source source { get; set; }
        public string space { get; set; }
        public string style { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V12.target target { get; set; }
        public string toolid { get; set; }
        public alttrans() {}
    }

    [global::System.Serializable]
    public partial class binsource
    {
        public global::System.Xml.XmlAttribute[] AnyAttr { get; set; }
        public object Item { get; set; }
        public binsource() {}
    }

    [global::System.Serializable]
    public partial class bintarget
    {
        public global::System.Xml.XmlAttribute[] AnyAttr { get; set; }
        public object Item { get; set; }
        public string mimetype { get; set; }
        public string phasename { get; set; }
        public string resname { get; set; }
        public string restype { get; set; }
        public string state { get; set; }
        public string statequalifier { get; set; }
        public bintarget() {}
    }

    [global::System.Serializable]
    public partial class binunit
    {
        public global::System.Xml.XmlElement[] Any { get; set; }
        public global::System.Xml.XmlAttribute[] AnyAttr { get; set; }
        public object[] Items { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V12.AttrType_YesNo approved { get; set; }
        public bool approvedSpecified { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V12.binsource binsource { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V12.bintarget bintarget { get; set; }
        public string id { get; set; }
        public string mimetype { get; set; }
        public string phasename { get; set; }
        public string reformat { get; set; }
        public string resname { get; set; }
        public string restype { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V12.AttrType_YesNo translate { get; set; }
        public binunit() {}
    }

    [global::System.Serializable]
    public partial class body
    {
        public object[] Items { get; set; }
        public body() {}
    }

    [global::System.Serializable]
    public partial class bpt
    {
        public global::System.Xml.XmlAttribute[] AnyAttr { get; set; }
        public string[] Text { get; set; }
        public string crc { get; set; }
        public string ctype { get; set; }
        public string equivtext { get; set; }
        public string id { get; set; }
        public string rid { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V12.sub[] sub { get; set; }
        public string xid { get; set; }
        public bpt() {}
    }

    [global::System.Serializable]
    public partial class bx
    {
        public global::System.Xml.XmlAttribute[] AnyAttr { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V12.AttrType_YesNo clone { get; set; }
        public string ctype { get; set; }
        public string equivtext { get; set; }
        public string id { get; set; }
        public string rid { get; set; }
        public string xid { get; set; }
        public bx() {}
    }

    [global::System.Serializable]
    public partial class context
    {
        public string Value { get; set; }
        public string contexttype { get; set; }
        public string crc { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V12.AttrType_YesNo matchmandatory { get; set; }
        public context() {}
    }

    [global::System.Serializable]
    public partial class contextgroup
    {
        public global::UnityEditor.Localization.Plugins.XLIFF.V12.context[] context { get; set; }
        public string crc { get; set; }
        public string name { get; set; }
        public string purpose { get; set; }
        public contextgroup() {}
    }

    [global::System.Serializable]
    public partial class count
    {
        public string Value { get; set; }
        public string counttype { get; set; }
        public string phasename { get; set; }
        public string unit { get; set; }
        public count() {}
    }

    [global::System.Serializable]
    public partial class countgroup
    {
        public global::UnityEditor.Localization.Plugins.XLIFF.V12.count[] count { get; set; }
        public string name { get; set; }
        public countgroup() {}
    }

    [global::System.Serializable]
    public partial class ept
    {
        public global::System.Xml.XmlAttribute[] AnyAttr { get; set; }
        public string[] Text { get; set; }
        public string crc { get; set; }
        public string equivtext { get; set; }
        public string id { get; set; }
        public string rid { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V12.sub[] sub { get; set; }
        public string xid { get; set; }
        public ept() {}
    }

    [global::System.Serializable]
    public partial class ex
    {
        public global::System.Xml.XmlAttribute[] AnyAttr { get; set; }
        public string equivtext { get; set; }
        public string id { get; set; }
        public string rid { get; set; }
        public string xid { get; set; }
        public ex() {}
    }

    [global::System.Serializable]
    public partial class externalfile
    {
        public string crc { get; set; }
        public string href { get; set; }
        public string uid { get; set; }
        public externalfile() {}
    }

    [global::System.Serializable]
    public partial class g
    {
        public global::System.Xml.XmlAttribute[] AnyAttr { get; set; }
        public object[] Items { get; set; }
        public string[] Text { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V12.AttrType_YesNo clone { get; set; }
        public string ctype { get; set; }
        public string equivtext { get; set; }
        public string id { get; set; }
        public string xid { get; set; }
        public g() {}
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
        public string charclass { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V12.contextgroup[] contextgroup { get; set; }
        public string coord { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V12.countgroup[] countgroup { get; set; }
        public string cssstyle { get; set; }
        public string datatype { get; set; }
        public string exstyle { get; set; }
        public string extradata { get; set; }
        public string extype { get; set; }
        public string font { get; set; }
        public string helpid { get; set; }
        public string id { get; set; }
        public string maxbytes { get; set; }
        public string maxheight { get; set; }
        public string maxwidth { get; set; }
        public string menu { get; set; }
        public string menuname { get; set; }
        public string menuoption { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V12.AttrType_YesNo mergedtrans { get; set; }
        public string minbytes { get; set; }
        public string minheight { get; set; }
        public string minwidth { get; set; }
        public global::System.Collections.Generic.List<global::UnityEditor.Localization.Plugins.XLIFF.V12.note> note { get; set; }
        public string reformat { get; set; }
        public string resname { get; set; }
        public string restype { get; set; }
        public string sizeunit { get; set; }
        public string space { get; set; }
        public string style { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V12.AttrType_YesNo translate { get; set; }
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
    public partial class header
    {
        public global::System.Xml.XmlElement[] Any { get; set; }
        public object[] Items { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V12.ItemsChoiceType[] ItemsElementName { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V12.phasegroup phasegroup { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V12.ElemType_ExternalReference skl { get; set; }
        public header() {}
    }

    [global::System.Serializable]
    public partial class internalfile
    {
        public string Value { get; set; }
        public string crc { get; set; }
        public string form { get; set; }
        public internalfile() {}
    }

    [global::System.Serializable]
    public partial class it
    {
        public global::System.Xml.XmlAttribute[] AnyAttr { get; set; }
        public string[] Text { get; set; }
        public string crc { get; set; }
        public string ctype { get; set; }
        public string equivtext { get; set; }
        public string id { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V12.AttrType_Position pos { get; set; }
        public string rid { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V12.sub[] sub { get; set; }
        public string xid { get; set; }
        public it() {}
    }

    [global::System.Serializable]
    public partial class mrk
    {
        public global::System.Xml.XmlAttribute[] AnyAttr { get; set; }
        public object[] Items { get; set; }
        public string[] Text { get; set; }
        public string comment { get; set; }
        public string mid { get; set; }
        public string mtype { get; set; }
        public mrk() {}
    }

    [global::System.Serializable]
    public partial class note : global::UnityEditor.Localization.Plugins.XLIFF.Common.INote
    {
        public global::UnityEditor.Localization.Plugins.XLIFF.Common.NoteType AppliesTo { get; set; }
        public string NoteText { get; set; }
        public string Value { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V12.AttrType_annotates annotates { get; set; }
        public string from { get; set; }
        public string lang { get; set; }
        public string priority { get; set; }
        public note() {}
    }

    [global::System.Serializable]
    public partial class ph
    {
        public global::System.Xml.XmlAttribute[] AnyAttr { get; set; }
        public string[] Text { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V12.AttrType_assoc assoc { get; set; }
        public bool assocSpecified { get; set; }
        public string crc { get; set; }
        public string ctype { get; set; }
        public string equivtext { get; set; }
        public string id { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V12.sub[] sub { get; set; }
        public string xid { get; set; }
        public ph() {}
    }

    [global::System.Serializable]
    public partial class phase
    {
        public string companyname { get; set; }
        public string contactemail { get; set; }
        public string contactname { get; set; }
        public string contactphone { get; set; }
        public global::System.DateTime date { get; set; }
        public bool dateSpecified { get; set; }
        public string jobid { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V12.note[] note { get; set; }
        public string phasename { get; set; }
        public string processname { get; set; }
        public string toolid { get; set; }
        public phase() {}
    }

    [global::System.Serializable]
    public partial class phasegroup
    {
        public global::UnityEditor.Localization.Plugins.XLIFF.V12.phase[] phase { get; set; }
        public phasegroup() {}
    }

    [global::System.Serializable]
    public partial class segsource
    {
        public global::System.Xml.XmlAttribute[] AnyAttr { get; set; }
        public object[] Items { get; set; }
        public string[] Text { get; set; }
        public string lang { get; set; }
        public segsource() {}
    }

    [global::System.Serializable]
    public partial class source
    {
        public global::System.Xml.XmlAttribute[] AnyAttr { get; set; }
        public object[] Items { get; set; }
        public string[] Text { get; set; }
        public string lang { get; set; }
        public source() {}
    }

    [global::System.Serializable]
    public partial class sub
    {
        public object[] Items { get; set; }
        public string[] Text { get; set; }
        public string ctype { get; set; }
        public string datatype { get; set; }
        public string xid { get; set; }
        public sub() {}
    }

    [global::System.Serializable]
    public partial class target
    {
        public global::System.Xml.XmlAttribute[] AnyAttr { get; set; }
        public object[] Items { get; set; }
        public string[] Text { get; set; }
        public string coord { get; set; }
        public string cssstyle { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V12.AttrType_YesNo equivtrans { get; set; }
        public string exstyle { get; set; }
        public string font { get; set; }
        public string lang { get; set; }
        public string phasename { get; set; }
        public string resname { get; set; }
        public string state { get; set; }
        public string statequalifier { get; set; }
        public string style { get; set; }
        public target() {}
    }

    [global::System.Serializable]
    public partial class tool
    {
        public global::System.Xml.XmlNode[] Any { get; set; }
        public global::System.Xml.XmlAttribute[] AnyAttr { get; set; }
        public string toolcompany { get; set; }
        public string toolid { get; set; }
        public string toolname { get; set; }
        public string toolversion { get; set; }
        public tool() {}
    }

    [global::System.Serializable]
    public partial class transunit : global::UnityEditor.Localization.Plugins.XLIFF.Common.ITranslationUnit
    {
        public global::System.Xml.XmlElement[] Any { get; set; }
        public global::System.Xml.XmlAttribute[] AnyAttr { get; set; }
        public string Id { get; set; }
        public global::System.Collections.Generic.List<object> Items { get; set; }
        public string Name { get; set; }
        public int NoteCount { get => default; }
        public string Source { get; set; }
        public string Target { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V12.AttrType_YesNo approved { get; set; }
        public bool approvedSpecified { get; set; }
        public string charclass { get; set; }
        public string coord { get; set; }
        public string cssstyle { get; set; }
        public string datatype { get; set; }
        public string exstyle { get; set; }
        public string extradata { get; set; }
        public string extype { get; set; }
        public string font { get; set; }
        public string helpid { get; set; }
        public string id { get; set; }
        public string maxbytes { get; set; }
        public string maxheight { get; set; }
        public string maxwidth { get; set; }
        public string menu { get; set; }
        public string menuname { get; set; }
        public string menuoption { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V12.AttrType_YesNo mergedtrans { get; set; }
        public string minbytes { get; set; }
        public string minheight { get; set; }
        public string minwidth { get; set; }
        public string phasename { get; set; }
        public string reformat { get; set; }
        public string resname { get; set; }
        public string restype { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V12.segsource segsource { get; set; }
        public string sizeunit { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V12.source source { get; set; }
        public string space { get; set; }
        public string style { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V12.target target { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V12.AttrType_YesNo translate { get; set; }
        public transunit() {}
        public global::UnityEditor.Localization.Plugins.XLIFF.Common.INote AddNewNote() { return default; }
        public void AddNote(global::UnityEditor.Localization.Plugins.XLIFF.Common.INote note) {  }
        public global::UnityEditor.Localization.Plugins.XLIFF.Common.INote GetNote(int index) { return default; }
        public void RemoveNote(global::UnityEditor.Localization.Plugins.XLIFF.Common.INote note) {  }
    }

    [global::System.Serializable]
    public partial class x
    {
        public global::System.Xml.XmlAttribute[] AnyAttr { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V12.AttrType_YesNo clone { get; set; }
        public string ctype { get; set; }
        public string equivtext { get; set; }
        public string id { get; set; }
        public string xid { get; set; }
        public x() {}
    }

    [global::System.Serializable]
    public partial class xliff : global::UnityEditor.Localization.Plugins.XLIFF.Common.IXliffDocument
    {
        public global::System.Xml.XmlElement[] Any { get; set; }
        public global::System.Xml.XmlAttribute[] AnyAttr { get; set; }
        public int FileCount { get => default; }
        public string SourceLanguage { get; set; }
        public string TargetLanguage { get; set; }
        public string Version { get => default; }
        public global::System.Collections.Generic.List<global::UnityEditor.Localization.Plugins.XLIFF.V12.@file> @file { get; set; }
        public string lang { get; set; }
        public global::UnityEditor.Localization.Plugins.XLIFF.V12.AttrType_Version version { get; set; }
        public xliff() {}
        public void AddFile(global::UnityEditor.Localization.Plugins.XLIFF.Common.IFile f) {  }
        public global::UnityEditor.Localization.Plugins.XLIFF.Common.IFile AddNewFile() { return default; }
        public global::UnityEditor.Localization.Plugins.XLIFF.Common.IFile GetFile(int index) { return default; }
        public void RemoveFile(global::UnityEditor.Localization.Plugins.XLIFF.Common.IFile f) {  }
        public void Serialize(global::System.IO.Stream stream) {  }
    }

}
