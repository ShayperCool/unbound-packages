// Copyright (c) Unbound Contributors. Licensed under the MIT License.
// Clean-room Editor-only contract assembly for Burst CodeGen compatibility.
#pragma warning disable CS0108, CS0114, CS0067, CS0618, CS0660, CS0661, CS0649, CS0169, CS0809, CS8632, SYSLIB0050

namespace Mono.Cecil.Mdb
{
    public sealed class MdbReader : Mono.Cecil.Cil.ISymbolReader, System.IDisposable
    {
        public MdbReader(Mono.Cecil.ModuleDefinition module, Mono.CompilerServices.SymbolWriter.MonoSymbolFile symFile) { }
        public void Dispose() => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.ISymbolWriterProvider GetWriterProvider() => throw new global::System.NotSupportedException();
        public bool ProcessDebugHeader(Mono.Cecil.Cil.ImageDebugHeader header) => throw new global::System.NotSupportedException();
        public Mono.Collections.Generic.Collection<Mono.Cecil.Cil.CustomDebugInformation> Read(Mono.Cecil.Cil.ICustomDebugInformationProvider provider) => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.MethodDebugInformation Read(Mono.Cecil.MethodDefinition method) => throw new global::System.NotSupportedException();
    }

    public sealed class MdbReaderProvider : Mono.Cecil.Cil.ISymbolReaderProvider
    {
        public MdbReaderProvider() { }
        public Mono.Cecil.Cil.ISymbolReader GetSymbolReader(Mono.Cecil.ModuleDefinition module, System.IO.Stream symbolStream) => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.ISymbolReader GetSymbolReader(Mono.Cecil.ModuleDefinition module, string fileName) => throw new global::System.NotSupportedException();
    }

    public sealed class MdbWriter : Mono.Cecil.Cil.ISymbolWriter, System.IDisposable
    {
        public MdbWriter(Mono.Cecil.ModuleDefinition module, string assembly) { }
        public void Dispose() => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.ImageDebugHeader GetDebugHeader() => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.ISymbolReaderProvider GetReaderProvider() => throw new global::System.NotSupportedException();
        public void Write() => throw new global::System.NotSupportedException();
        public void Write(Mono.Cecil.Cil.ICustomDebugInformationProvider provider) => throw new global::System.NotSupportedException();
        public void Write(Mono.Cecil.Cil.MethodDebugInformation info) => throw new global::System.NotSupportedException();
    }

    public sealed class MdbWriterProvider : Mono.Cecil.Cil.ISymbolWriterProvider
    {
        public MdbWriterProvider() { }
        public Mono.Cecil.Cil.ISymbolWriter GetSymbolWriter(Mono.Cecil.ModuleDefinition module, System.IO.Stream symbolStream) => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.ISymbolWriter GetSymbolWriter(Mono.Cecil.ModuleDefinition module, string fileName) => throw new global::System.NotSupportedException();
    }

}

namespace Mono.CompilerServices.SymbolWriter
{
    public class AnonymousScopeEntry
    {
        public readonly int ID;
        public AnonymousScopeEntry(int id) { }
        public Mono.CompilerServices.SymbolWriter.CapturedScope[] CapturedScopes { get => throw new global::System.NotSupportedException(); }
        public Mono.CompilerServices.SymbolWriter.CapturedVariable[] CapturedVariables { get => throw new global::System.NotSupportedException(); }
        public override string ToString() => throw new global::System.NotSupportedException();
    }

    public struct CapturedScope
    {
        public readonly string CapturedName;
        public readonly int Scope;
        public CapturedScope(int scope, string captured_name) { this = default; }
        public override string ToString() => throw new global::System.NotSupportedException();
    }

    public struct CapturedVariable
    {
        public readonly string CapturedName;
        public readonly Mono.CompilerServices.SymbolWriter.CapturedVariable.CapturedKind Kind;
        public readonly string Name;
        public CapturedVariable(string name, string captured_name, Mono.CompilerServices.SymbolWriter.CapturedVariable.CapturedKind kind) { this = default; }
        public override string ToString() => throw new global::System.NotSupportedException();
        public enum CapturedKind : byte
        {
            Local = 0,
            Parameter = 1,
            This = 2,
        }
    }

    public class CodeBlockEntry
    {
        public Mono.CompilerServices.SymbolWriter.CodeBlockEntry.Type BlockType;
        public int EndOffset;
        public int Index;
        public int Parent;
        public int StartOffset;
        public CodeBlockEntry(int index, int parent, Mono.CompilerServices.SymbolWriter.CodeBlockEntry.Type type, int start_offset) { }
        public void Close(int end_offset) => throw new global::System.NotSupportedException();
        public override string ToString() => throw new global::System.NotSupportedException();
        public enum Type : int
        {
            Lexical = 1,
            CompilerGenerated = 2,
            IteratorBody = 3,
            IteratorDispatcher = 4,
        }
    }

    public class CompileUnitEntry : Mono.CompilerServices.SymbolWriter.ICompileUnit
    {
        public readonly int Index;
        public CompileUnitEntry(Mono.CompilerServices.SymbolWriter.MonoSymbolFile file, Mono.CompilerServices.SymbolWriter.SourceFileEntry source) { }
        public Mono.CompilerServices.SymbolWriter.SourceFileEntry[] IncludeFiles { get => throw new global::System.NotSupportedException(); }
        Mono.CompilerServices.SymbolWriter.CompileUnitEntry Mono.CompilerServices.SymbolWriter.ICompileUnit.Entry { get => throw new global::System.NotSupportedException(); }
        public Mono.CompilerServices.SymbolWriter.NamespaceEntry[] Namespaces { get => throw new global::System.NotSupportedException(); }
        public static int Size { get => throw new global::System.NotSupportedException(); }
        public Mono.CompilerServices.SymbolWriter.SourceFileEntry SourceFile { get => throw new global::System.NotSupportedException(); }
        public void AddFile(Mono.CompilerServices.SymbolWriter.SourceFileEntry file) => throw new global::System.NotSupportedException();
        public int DefineNamespace(string name, System.String[] using_clauses, int parent) => throw new global::System.NotSupportedException();
        public void ReadAll() => throw new global::System.NotSupportedException();
    }

    public interface ICompileUnit
    {
        Mono.CompilerServices.SymbolWriter.CompileUnitEntry Entry { get; }
    }

    public interface IMethodDef
    {
        string Name { get; }
        int Token { get; }
    }

    public interface ISourceFile
    {
        Mono.CompilerServices.SymbolWriter.SourceFileEntry Entry { get; }
    }

    public class LineNumberEntry
    {
        public int Column;
        public int EndColumn;
        public int EndRow;
        public readonly int File;
        public readonly bool IsHidden;
        public static readonly Mono.CompilerServices.SymbolWriter.LineNumberEntry Null;
        public readonly int Offset;
        public readonly int Row;
        public LineNumberEntry(int file, int row, int offset) { }
        public LineNumberEntry(int file, int row, int column, int offset) { }
        public LineNumberEntry(int file, int row, int column, int offset, bool is_hidden) { }
        public LineNumberEntry(int file, int row, int column, int end_row, int end_column, int offset, bool is_hidden) { }
        public override string ToString() => throw new global::System.NotSupportedException();
        public sealed class LocationComparer : System.Collections.Generic.IComparer<Mono.CompilerServices.SymbolWriter.LineNumberEntry>
        {
            public static readonly Mono.CompilerServices.SymbolWriter.LineNumberEntry.LocationComparer Default;
            public LocationComparer() { }
            public int Compare(Mono.CompilerServices.SymbolWriter.LineNumberEntry l1, Mono.CompilerServices.SymbolWriter.LineNumberEntry l2) => throw new global::System.NotSupportedException();
        }
    }

    public class LineNumberTable
    {
        public const byte DW_LNE_MONO_negate_is_hidden = (byte)64;
        public const byte DW_LNE_end_sequence = (byte)1;
        public const byte DW_LNS_advance_line = (byte)3;
        public const byte DW_LNS_advance_pc = (byte)2;
        public const byte DW_LNS_const_add_pc = (byte)8;
        public const byte DW_LNS_copy = (byte)1;
        public const byte DW_LNS_set_file = (byte)4;
        public const int Default_LineBase = (int)-1;
        public const int Default_LineRange = (int)8;
        public const byte Default_OpcodeBase = (byte)9;
        public readonly int LineBase;
        public readonly int LineRange;
        public readonly int MaxAddressIncrement;
        public readonly byte OpcodeBase;
        protected Mono.CompilerServices.SymbolWriter.LineNumberEntry[] _line_numbers;
        protected LineNumberTable(Mono.CompilerServices.SymbolWriter.MonoSymbolFile file) { }
        public Mono.CompilerServices.SymbolWriter.LineNumberEntry[] LineNumbers { get => throw new global::System.NotSupportedException(); }
        public bool GetMethodBounds(out Mono.CompilerServices.SymbolWriter.LineNumberEntry start, out Mono.CompilerServices.SymbolWriter.LineNumberEntry end) => throw new global::System.NotSupportedException();
    }

    public struct LocalVariableEntry
    {
        public readonly int BlockIndex;
        public readonly int Index;
        public readonly string Name;
        public LocalVariableEntry(int index, string name, int block) { this = default; }
        public override string ToString() => throw new global::System.NotSupportedException();
    }

    public class MethodEntry : System.IComparable
    {
        public const int Size = (int)12;
        public readonly Mono.CompilerServices.SymbolWriter.CompileUnitEntry CompileUnit;
        public readonly int CompileUnitIndex;
        public readonly int NamespaceID;
        public readonly Mono.CompilerServices.SymbolWriter.MonoSymbolFile SymbolFile;
        public readonly int Token;
        internal MethodEntry() { }
        public int Index { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.CompilerServices.SymbolWriter.MethodEntry.Flags MethodFlags { get => throw new global::System.NotSupportedException(); }
        public int CompareTo(object obj) => throw new global::System.NotSupportedException();
        public Mono.CompilerServices.SymbolWriter.CodeBlockEntry[] GetCodeBlocks() => throw new global::System.NotSupportedException();
        public Mono.CompilerServices.SymbolWriter.LineNumberTable GetLineNumberTable() => throw new global::System.NotSupportedException();
        public Mono.CompilerServices.SymbolWriter.LocalVariableEntry[] GetLocals() => throw new global::System.NotSupportedException();
        public string GetRealName() => throw new global::System.NotSupportedException();
        public Mono.CompilerServices.SymbolWriter.ScopeVariable[] GetScopeVariables() => throw new global::System.NotSupportedException();
        public void ReadAll() => throw new global::System.NotSupportedException();
        public override string ToString() => throw new global::System.NotSupportedException();
        [global::System.Flags]
        public enum Flags : int
        {
            LocalNamesAmbiguous = 1,
            ColumnsInfoIncluded = 2,
            EndInfoIncluded = 4,
        }
    }

    public class MonoSymbolFile : System.IDisposable
    {
        public readonly int MajorVersion;
        public readonly int MinorVersion;
        public int NumLineNumbers;
        public MonoSymbolFile() { }
        public int AnonymousScopeCount { get => throw new global::System.NotSupportedException(); }
        public int CompileUnitCount { get => throw new global::System.NotSupportedException(); }
        public Mono.CompilerServices.SymbolWriter.CompileUnitEntry[] CompileUnits { get => throw new global::System.NotSupportedException(); }
        public System.Guid Guid { get => throw new global::System.NotSupportedException(); }
        public int MethodCount { get => throw new global::System.NotSupportedException(); }
        public Mono.CompilerServices.SymbolWriter.MethodEntry[] Methods { get => throw new global::System.NotSupportedException(); }
        public int NamespaceCount { get => throw new global::System.NotSupportedException(); }
        public Mono.CompilerServices.SymbolWriter.OffsetTable OffsetTable { get => throw new global::System.NotSupportedException(); }
        public int SourceCount { get => throw new global::System.NotSupportedException(); }
        public Mono.CompilerServices.SymbolWriter.SourceFileEntry[] Sources { get => throw new global::System.NotSupportedException(); }
        public int TypeCount { get => throw new global::System.NotSupportedException(); }
        public int AddCompileUnit(Mono.CompilerServices.SymbolWriter.CompileUnitEntry entry) => throw new global::System.NotSupportedException();
        public void AddMethod(Mono.CompilerServices.SymbolWriter.MethodEntry entry) => throw new global::System.NotSupportedException();
        public int AddSource(Mono.CompilerServices.SymbolWriter.SourceFileEntry source) => throw new global::System.NotSupportedException();
        public void CreateSymbolFile(System.Guid guid, System.IO.FileStream fs) => throw new global::System.NotSupportedException();
        public Mono.CompilerServices.SymbolWriter.MethodEntry DefineMethod(Mono.CompilerServices.SymbolWriter.CompileUnitEntry comp_unit, int token, Mono.CompilerServices.SymbolWriter.ScopeVariable[] scope_vars, Mono.CompilerServices.SymbolWriter.LocalVariableEntry[] locals, Mono.CompilerServices.SymbolWriter.LineNumberEntry[] lines, Mono.CompilerServices.SymbolWriter.CodeBlockEntry[] code_blocks, string real_name, Mono.CompilerServices.SymbolWriter.MethodEntry.Flags flags, int namespace_id) => throw new global::System.NotSupportedException();
        public void Dispose() => throw new global::System.NotSupportedException();
        protected virtual void Dispose(bool disposing) => throw new global::System.NotSupportedException();
        public int FindSource(string file_name) => throw new global::System.NotSupportedException();
        public Mono.CompilerServices.SymbolWriter.AnonymousScopeEntry GetAnonymousScope(int id) => throw new global::System.NotSupportedException();
        public Mono.CompilerServices.SymbolWriter.CompileUnitEntry GetCompileUnit(int index) => throw new global::System.NotSupportedException();
        public Mono.CompilerServices.SymbolWriter.MethodEntry GetMethodByToken(int token) => throw new global::System.NotSupportedException();
        public Mono.CompilerServices.SymbolWriter.MethodEntry GetMethod(int index) => throw new global::System.NotSupportedException();
        public Mono.CompilerServices.SymbolWriter.SourceFileEntry GetSourceFile(int index) => throw new global::System.NotSupportedException();
        public static Mono.CompilerServices.SymbolWriter.MonoSymbolFile ReadSymbolFile(System.IO.Stream stream) => throw new global::System.NotSupportedException();
        public static Mono.CompilerServices.SymbolWriter.MonoSymbolFile ReadSymbolFile(System.Reflection.Assembly assembly) => throw new global::System.NotSupportedException();
        public static Mono.CompilerServices.SymbolWriter.MonoSymbolFile ReadSymbolFile(string mdbFilename) => throw new global::System.NotSupportedException();
        public static Mono.CompilerServices.SymbolWriter.MonoSymbolFile ReadSymbolFile(string mdbFilename, System.Guid assemblyGuid) => throw new global::System.NotSupportedException();
    }

    public class MonoSymbolFileException : System.Exception
    {
        public MonoSymbolFileException() { }
        public MonoSymbolFileException(string message, System.Exception innerException) { }
        public MonoSymbolFileException(string message, params System.Object[] args) { }
    }

    public class MonoSymbolWriter
    {
        protected readonly Mono.CompilerServices.SymbolWriter.MonoSymbolFile file;
        public MonoSymbolWriter(string filename) { }
        public Mono.CompilerServices.SymbolWriter.MonoSymbolFile SymbolFile { get => throw new global::System.NotSupportedException(); }
        public void CloseCompilerGeneratedBlock(int end_offset) => throw new global::System.NotSupportedException();
        public void CloseMethod() => throw new global::System.NotSupportedException();
        public void CloseNamespace() => throw new global::System.NotSupportedException();
        public void CloseScope(int end_offset) => throw new global::System.NotSupportedException();
        public void DefineAnonymousScope(int id) => throw new global::System.NotSupportedException();
        public void DefineCapturedLocal(int scope_id, string name, string captured_name) => throw new global::System.NotSupportedException();
        public void DefineCapturedParameter(int scope_id, string name, string captured_name) => throw new global::System.NotSupportedException();
        public void DefineCapturedScope(int scope_id, int id, string captured_name) => throw new global::System.NotSupportedException();
        public void DefineCapturedThis(int scope_id, string captured_name) => throw new global::System.NotSupportedException();
        public Mono.CompilerServices.SymbolWriter.CompileUnitEntry DefineCompilationUnit(Mono.CompilerServices.SymbolWriter.SourceFileEntry source) => throw new global::System.NotSupportedException();
        public Mono.CompilerServices.SymbolWriter.SourceFileEntry DefineDocument(string url) => throw new global::System.NotSupportedException();
        public Mono.CompilerServices.SymbolWriter.SourceFileEntry DefineDocument(string url, System.Byte[] guid, System.Byte[] checksum) => throw new global::System.NotSupportedException();
        public void DefineLocalVariable(int index, string name) => throw new global::System.NotSupportedException();
        public int DefineNamespace(string name, Mono.CompilerServices.SymbolWriter.CompileUnitEntry unit, System.String[] using_clauses, int parent) => throw new global::System.NotSupportedException();
        public void DefineScopeVariable(int scope, int index) => throw new global::System.NotSupportedException();
        public void EndIteratorBody(int end_offset) => throw new global::System.NotSupportedException();
        public void EndIteratorDispatcher(int end_offset) => throw new global::System.NotSupportedException();
        public void MarkSequencePoint(int offset, Mono.CompilerServices.SymbolWriter.SourceFileEntry file, int line, int column, bool is_hidden) => throw new global::System.NotSupportedException();
        public void OpenCompilerGeneratedBlock(int start_offset) => throw new global::System.NotSupportedException();
        public Mono.CompilerServices.SymbolWriter.SourceMethodBuilder OpenMethod(Mono.CompilerServices.SymbolWriter.ICompileUnit file, int ns_id, Mono.CompilerServices.SymbolWriter.IMethodDef method) => throw new global::System.NotSupportedException();
        public int OpenScope(int start_offset) => throw new global::System.NotSupportedException();
        public void StartIteratorBody(int start_offset) => throw new global::System.NotSupportedException();
        public void StartIteratorDispatcher(int start_offset) => throw new global::System.NotSupportedException();
        public void WriteSymbolFile(System.Guid guid) => throw new global::System.NotSupportedException();
    }

    public struct NamespaceEntry
    {
        public readonly int Index;
        public readonly string Name;
        public readonly int Parent;
        public readonly System.String[] UsingClauses;
        public NamespaceEntry(string name, int index, System.String[] using_clauses, int parent) { this = default; }
        public override string ToString() => throw new global::System.NotSupportedException();
    }

    public class OffsetTable
    {
        public const long Magic = 5037318119232611860L;
        public const int MajorVersion = (int)50;
        public const int MinorVersion = (int)0;
        public int AnonymousScopeCount;
        public int AnonymousScopeTableOffset;
        public int AnonymousScopeTableSize;
        public int CompileUnitCount;
        public int CompileUnitTableOffset;
        public int CompileUnitTableSize;
        public int DataSectionOffset;
        public int DataSectionSize;
        public Mono.CompilerServices.SymbolWriter.OffsetTable.Flags FileFlags;
        public int LineNumberTable_LineBase;
        public int LineNumberTable_LineRange;
        public int LineNumberTable_OpcodeBase;
        public int MethodCount;
        public int MethodTableOffset;
        public int MethodTableSize;
        public int SourceCount;
        public int SourceTableOffset;
        public int SourceTableSize;
        public int TotalFileSize;
        public int TypeCount;
        internal OffsetTable() { }
        public override string ToString() => throw new global::System.NotSupportedException();
        [global::System.Flags]
        public enum Flags : int
        {
            IsAspxSource = 1,
            WindowsFileNames = 2,
        }
    }

    public struct ScopeVariable
    {
        public readonly int Index;
        public readonly int Scope;
        public ScopeVariable(int scope, int index) { this = default; }
        public override string ToString() => throw new global::System.NotSupportedException();
    }

    public class SourceFileEntry
    {
        public readonly int Index;
        public SourceFileEntry(Mono.CompilerServices.SymbolWriter.MonoSymbolFile file, string file_name) { }
        public SourceFileEntry(Mono.CompilerServices.SymbolWriter.MonoSymbolFile file, string sourceFile, System.Byte[] guid, System.Byte[] checksum) { }
        public SourceFileEntry(Mono.CompilerServices.SymbolWriter.MonoSymbolFile file, string fileName, string sourceFile, System.Byte[] guid, System.Byte[] checksum) { }
        public bool AutoGenerated { get => throw new global::System.NotSupportedException(); }
        public System.Byte[] Checksum { get => throw new global::System.NotSupportedException(); }
        public string FileName { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public static int Size { get => throw new global::System.NotSupportedException(); }
        public bool CheckChecksum() => throw new global::System.NotSupportedException();
        public void SetAutoGenerated() => throw new global::System.NotSupportedException();
        public override string ToString() => throw new global::System.NotSupportedException();
    }

    public class SourceMethodBuilder
    {
        public SourceMethodBuilder(Mono.CompilerServices.SymbolWriter.ICompileUnit comp_unit) { }
        public SourceMethodBuilder(Mono.CompilerServices.SymbolWriter.ICompileUnit comp_unit, int ns_id, Mono.CompilerServices.SymbolWriter.IMethodDef method) { }
        public Mono.CompilerServices.SymbolWriter.CodeBlockEntry[] Blocks { get => throw new global::System.NotSupportedException(); }
        public Mono.CompilerServices.SymbolWriter.CodeBlockEntry CurrentBlock { get => throw new global::System.NotSupportedException(); }
        public Mono.CompilerServices.SymbolWriter.LocalVariableEntry[] Locals { get => throw new global::System.NotSupportedException(); }
        public Mono.CompilerServices.SymbolWriter.ScopeVariable[] ScopeVariables { get => throw new global::System.NotSupportedException(); }
        public Mono.CompilerServices.SymbolWriter.ICompileUnit SourceFile { get => throw new global::System.NotSupportedException(); }
        public void AddLocal(int index, string name) => throw new global::System.NotSupportedException();
        public void AddScopeVariable(int scope, int index) => throw new global::System.NotSupportedException();
        public void DefineMethod(Mono.CompilerServices.SymbolWriter.MonoSymbolFile file) => throw new global::System.NotSupportedException();
        public void DefineMethod(Mono.CompilerServices.SymbolWriter.MonoSymbolFile file, int token) => throw new global::System.NotSupportedException();
        public void EndBlock(int end_offset) => throw new global::System.NotSupportedException();
        public void MarkSequencePoint(int offset, Mono.CompilerServices.SymbolWriter.SourceFileEntry file, int line, int column, bool is_hidden) => throw new global::System.NotSupportedException();
        public void MarkSequencePoint(int offset, Mono.CompilerServices.SymbolWriter.SourceFileEntry file, int line, int column, int end_line, int end_column, bool is_hidden) => throw new global::System.NotSupportedException();
        public void StartBlock(Mono.CompilerServices.SymbolWriter.CodeBlockEntry.Type type, int start_offset) => throw new global::System.NotSupportedException();
        public void StartBlock(Mono.CompilerServices.SymbolWriter.CodeBlockEntry.Type type, int start_offset, int scopeIndex) => throw new global::System.NotSupportedException();
    }

    public class SymbolWriterImpl : System.Diagnostics.SymbolStore.ISymbolWriter
    {
        public SymbolWriterImpl(System.Guid guid) { }
        public void CloseMethod() => throw new global::System.NotSupportedException();
        public void CloseNamespace() => throw new global::System.NotSupportedException();
        public void CloseScope(int endOffset) => throw new global::System.NotSupportedException();
        public void Close() => throw new global::System.NotSupportedException();
        public System.Diagnostics.SymbolStore.ISymbolDocumentWriter DefineDocument(string url, System.Guid language, System.Guid languageVendor, System.Guid documentType) => throw new global::System.NotSupportedException();
        public void DefineField(System.Diagnostics.SymbolStore.SymbolToken parent, string name, System.Reflection.FieldAttributes attributes, System.Byte[] signature, System.Diagnostics.SymbolStore.SymAddressKind addrKind, int addr1, int addr2, int addr3) => throw new global::System.NotSupportedException();
        public void DefineGlobalVariable(string name, System.Reflection.FieldAttributes attributes, System.Byte[] signature, System.Diagnostics.SymbolStore.SymAddressKind addrKind, int addr1, int addr2, int addr3) => throw new global::System.NotSupportedException();
        public void DefineLocalVariable(string name, System.Reflection.FieldAttributes attributes, System.Byte[] signature, System.Diagnostics.SymbolStore.SymAddressKind addrKind, int addr1, int addr2, int addr3, int startOffset, int endOffset) => throw new global::System.NotSupportedException();
        public void DefineParameter(string name, System.Reflection.ParameterAttributes attributes, int sequence, System.Diagnostics.SymbolStore.SymAddressKind addrKind, int addr1, int addr2, int addr3) => throw new global::System.NotSupportedException();
        public void DefineSequencePoints(System.Diagnostics.SymbolStore.ISymbolDocumentWriter document, System.Int32[] offsets, System.Int32[] lines, System.Int32[] columns, System.Int32[] endLines, System.Int32[] endColumns) => throw new global::System.NotSupportedException();
        public void Initialize(System.IntPtr emitter, string filename, bool fFullBuild) => throw new global::System.NotSupportedException();
        public void OpenMethod(System.Diagnostics.SymbolStore.SymbolToken method) => throw new global::System.NotSupportedException();
        public void OpenNamespace(string name) => throw new global::System.NotSupportedException();
        public int OpenScope(int startOffset) => throw new global::System.NotSupportedException();
        public void SetMethodSourceRange(System.Diagnostics.SymbolStore.ISymbolDocumentWriter startDoc, int startLine, int startColumn, System.Diagnostics.SymbolStore.ISymbolDocumentWriter endDoc, int endLine, int endColumn) => throw new global::System.NotSupportedException();
        public void SetScopeRange(int scopeID, int startOffset, int endOffset) => throw new global::System.NotSupportedException();
        public void SetSymAttribute(System.Diagnostics.SymbolStore.SymbolToken parent, string name, System.Byte[] data) => throw new global::System.NotSupportedException();
        public void SetUnderlyingWriter(System.IntPtr underlyingWriter) => throw new global::System.NotSupportedException();
        public void SetUserEntryPoint(System.Diagnostics.SymbolStore.SymbolToken entryMethod) => throw new global::System.NotSupportedException();
        public void UsingNamespace(string fullName) => throw new global::System.NotSupportedException();
    }

}
