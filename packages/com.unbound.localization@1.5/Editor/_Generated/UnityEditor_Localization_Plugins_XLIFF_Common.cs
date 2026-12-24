// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEditor.Localization.Plugins.XLIFF.Common
{
    public partial interface IFile : global::UnityEditor.Localization.Plugins.XLIFF.Common.IGroupCollection, global::UnityEditor.Localization.Plugins.XLIFF.Common.INoteCollection, global::UnityEditor.Localization.Plugins.XLIFF.Common.ITranslationUnitCollection
    {
        string Id { get; set; }
        string Original { get; set; }
    }

    public partial interface IGroup : global::UnityEditor.Localization.Plugins.XLIFF.Common.IGroupCollection, global::UnityEditor.Localization.Plugins.XLIFF.Common.INoteCollection, global::UnityEditor.Localization.Plugins.XLIFF.Common.ITranslationUnitCollection
    {
        string Id { get; set; }
        string Name { get; set; }
    }

    public partial interface IGroupCollection
    {
        int GroupCount { get; }
        void AddGroup(global::UnityEditor.Localization.Plugins.XLIFF.Common.IGroup grp);
        global::UnityEditor.Localization.Plugins.XLIFF.Common.IGroup AddNewGroup();
        global::UnityEditor.Localization.Plugins.XLIFF.Common.IGroup GetGroup(int index);
        void RemoveGroup(global::UnityEditor.Localization.Plugins.XLIFF.Common.IGroup grp);
    }

    public partial interface INote
    {
        global::UnityEditor.Localization.Plugins.XLIFF.Common.NoteType AppliesTo { get; set; }
        string NoteText { get; set; }
    }

    public partial interface INoteCollection
    {
        int NoteCount { get; }
        global::UnityEditor.Localization.Plugins.XLIFF.Common.INote AddNewNote();
        void AddNote(global::UnityEditor.Localization.Plugins.XLIFF.Common.INote note);
        global::UnityEditor.Localization.Plugins.XLIFF.Common.INote GetNote(int index);
        void RemoveNote(global::UnityEditor.Localization.Plugins.XLIFF.Common.INote note);
    }

    public partial interface ITranslationUnit : global::UnityEditor.Localization.Plugins.XLIFF.Common.INoteCollection
    {
        string Id { get; set; }
        string Name { get; set; }
        string Source { get; set; }
        string Target { get; set; }
    }

    public partial interface ITranslationUnitCollection
    {
        int TranslationUnitCount { get; }
        global::UnityEditor.Localization.Plugins.XLIFF.Common.ITranslationUnit AddNewTranslationUnit();
        void AddTranslationUnit(global::UnityEditor.Localization.Plugins.XLIFF.Common.ITranslationUnit tu);
        global::UnityEditor.Localization.Plugins.XLIFF.Common.ITranslationUnit GetTranslationUnit(int index);
        void RemoveTranslationUnit(global::UnityEditor.Localization.Plugins.XLIFF.Common.ITranslationUnit tu);
    }

    public partial interface IXliffDocument
    {
        int FileCount { get; }
        string SourceLanguage { get; set; }
        string TargetLanguage { get; set; }
        string Version { get; }
        void AddFile(global::UnityEditor.Localization.Plugins.XLIFF.Common.IFile f);
        global::UnityEditor.Localization.Plugins.XLIFF.Common.IFile AddNewFile();
        global::UnityEditor.Localization.Plugins.XLIFF.Common.IFile GetFile(int index);
        void RemoveFile(global::UnityEditor.Localization.Plugins.XLIFF.Common.IFile f);
        void Serialize(global::System.IO.Stream stream);
    }

}
