// Copyright (c) Unbound Contributors. Licensed under the MIT License.
// Clean-room Editor-only contract assembly for Burst CodeGen compatibility.
#pragma warning disable CS0108, CS0114, CS0067, CS0618, CS0660, CS0661, CS0649, CS0169, CS0809, CS8632, SYSLIB0050

namespace Mono.Cecil.Pdb
{
    public class NativePdbReader : Mono.Cecil.Cil.ISymbolReader, System.IDisposable
    {
        internal NativePdbReader() { }
        public void Dispose() => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.ISymbolWriterProvider GetWriterProvider() => throw new global::System.NotSupportedException();
        public bool ProcessDebugHeader(Mono.Cecil.Cil.ImageDebugHeader header) => throw new global::System.NotSupportedException();
        public Mono.Collections.Generic.Collection<Mono.Cecil.Cil.CustomDebugInformation> Read(Mono.Cecil.Cil.ICustomDebugInformationProvider provider) => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.MethodDebugInformation Read(Mono.Cecil.MethodDefinition method) => throw new global::System.NotSupportedException();
    }

    public sealed class NativePdbReaderProvider : Mono.Cecil.Cil.ISymbolReaderProvider
    {
        public NativePdbReaderProvider() { }
        public Mono.Cecil.Cil.ISymbolReader GetSymbolReader(Mono.Cecil.ModuleDefinition module, System.IO.Stream symbolStream) => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.ISymbolReader GetSymbolReader(Mono.Cecil.ModuleDefinition module, string fileName) => throw new global::System.NotSupportedException();
    }

    public class NativePdbWriter : Mono.Cecil.Cil.ISymbolWriter, System.IDisposable
    {
        internal NativePdbWriter() { }
        public void Dispose() => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.ImageDebugHeader GetDebugHeader() => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.ISymbolReaderProvider GetReaderProvider() => throw new global::System.NotSupportedException();
        public void Write() => throw new global::System.NotSupportedException();
        public void Write(Mono.Cecil.Cil.ICustomDebugInformationProvider provider) => throw new global::System.NotSupportedException();
        public void Write(Mono.Cecil.Cil.MethodDebugInformation info) => throw new global::System.NotSupportedException();
    }

    public sealed class NativePdbWriterProvider : Mono.Cecil.Cil.ISymbolWriterProvider
    {
        public NativePdbWriterProvider() { }
        public Mono.Cecil.Cil.ISymbolWriter GetSymbolWriter(Mono.Cecil.ModuleDefinition module, System.IO.Stream symbolStream) => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.ISymbolWriter GetSymbolWriter(Mono.Cecil.ModuleDefinition module, string fileName) => throw new global::System.NotSupportedException();
    }

    public sealed class PdbReaderProvider : Mono.Cecil.Cil.ISymbolReaderProvider
    {
        public PdbReaderProvider() { }
        public Mono.Cecil.Cil.ISymbolReader GetSymbolReader(Mono.Cecil.ModuleDefinition module, System.IO.Stream symbolStream) => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.ISymbolReader GetSymbolReader(Mono.Cecil.ModuleDefinition module, string fileName) => throw new global::System.NotSupportedException();
    }

    public sealed class PdbWriterProvider : Mono.Cecil.Cil.ISymbolWriterProvider
    {
        public PdbWriterProvider() { }
        public Mono.Cecil.Cil.ISymbolWriter GetSymbolWriter(Mono.Cecil.ModuleDefinition module, System.IO.Stream symbolStream) => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.ISymbolWriter GetSymbolWriter(Mono.Cecil.ModuleDefinition module, string fileName) => throw new global::System.NotSupportedException();
    }

}
