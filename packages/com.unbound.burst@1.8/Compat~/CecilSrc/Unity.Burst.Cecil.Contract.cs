// Copyright (c) Unbound Contributors. Licensed under the MIT License.
// Clean-room Editor-only contract assembly for Burst CodeGen compatibility.
#pragma warning disable CS0108, CS0114, CS0067, CS0618, CS0660, CS0661, CS0649, CS0169, CS0809, CS8632, SYSLIB0050

namespace Mono.Cecil
{
    internal interface IGenericContext
    {
        IGenericParameterProvider Type { get; }
        IGenericParameterProvider Method { get; }
    }

    public struct ArrayDimension
    {
        public ArrayDimension(System.Nullable<System.Int32> lowerBound, System.Nullable<System.Int32> upperBound) { this = default; }
        public bool IsSized { get => throw new global::System.NotSupportedException(); }
        public System.Nullable<System.Int32> LowerBound { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public System.Nullable<System.Int32> UpperBound { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override string ToString() => throw new global::System.NotSupportedException();
    }

    public sealed class ArrayMarshalInfo : Mono.Cecil.MarshalInfo
    {
        public ArrayMarshalInfo() : base(default(Mono.Cecil.NativeType)) { }
        public Mono.Cecil.NativeType ElementType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public int Size { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public int SizeParameterIndex { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public int SizeParameterMultiplier { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
    }

    public sealed class ArrayType : Mono.Cecil.TypeSpecification
    {
        public ArrayType(Mono.Cecil.TypeReference type) { }
        public ArrayType(Mono.Cecil.TypeReference type, int rank) { }
        public Mono.Collections.Generic.Collection<Mono.Cecil.ArrayDimension> Dimensions { get => throw new global::System.NotSupportedException(); }
        public override string FullName { get => throw new global::System.NotSupportedException(); }
        public override bool IsArray { get => throw new global::System.NotSupportedException(); }
        public override bool IsValueType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsVector { get => throw new global::System.NotSupportedException(); }
        public override string Name { get => throw new global::System.NotSupportedException(); }
        public int Rank { get => throw new global::System.NotSupportedException(); }
    }

    [global::System.Flags]
    public enum AssemblyAttributes : uint
    {
        PublicKey = 1,
        SideBySideCompatible = 0,
        Retargetable = 256,
        WindowsRuntime = 512,
        DisableJITCompileOptimizer = 16384,
        EnableJITCompileTracking = 32768,
    }

    public sealed class AssemblyDefinition : Mono.Cecil.ICustomAttributeProvider, Mono.Cecil.IMetadataTokenProvider, Mono.Cecil.ISecurityDeclarationProvider, System.IDisposable
    {
        internal AssemblyDefinition() { }
        public Mono.Collections.Generic.Collection<Mono.Cecil.CustomAttribute> CustomAttributes { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.MethodDefinition EntryPoint { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public string FullName { get => throw new global::System.NotSupportedException(); }
        public bool HasCustomAttributes { get => throw new global::System.NotSupportedException(); }
        public bool HasSecurityDeclarations { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.ModuleDefinition MainModule { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.MetadataToken MetadataToken { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.ModuleDefinition> Modules { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.AssemblyNameDefinition Name { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.SecurityDeclaration> SecurityDeclarations { get => throw new global::System.NotSupportedException(); }
        public static Mono.Cecil.AssemblyDefinition CreateAssembly(Mono.Cecil.AssemblyNameDefinition assemblyName, string moduleName, Mono.Cecil.ModuleKind kind) => throw new global::System.NotSupportedException();
        public static Mono.Cecil.AssemblyDefinition CreateAssembly(Mono.Cecil.AssemblyNameDefinition assemblyName, string moduleName, Mono.Cecil.ModuleParameters parameters) => throw new global::System.NotSupportedException();
        public void Dispose() => throw new global::System.NotSupportedException();
        public static Mono.Cecil.AssemblyDefinition ReadAssembly(System.IO.Stream stream) => throw new global::System.NotSupportedException();
        public static Mono.Cecil.AssemblyDefinition ReadAssembly(System.IO.Stream stream, Mono.Cecil.ReaderParameters parameters) => throw new global::System.NotSupportedException();
        public static Mono.Cecil.AssemblyDefinition ReadAssembly(string fileName) => throw new global::System.NotSupportedException();
        public static Mono.Cecil.AssemblyDefinition ReadAssembly(string fileName, Mono.Cecil.ReaderParameters parameters) => throw new global::System.NotSupportedException();
        public override string ToString() => throw new global::System.NotSupportedException();
        public void Write() => throw new global::System.NotSupportedException();
        public void Write(Mono.Cecil.WriterParameters parameters) => throw new global::System.NotSupportedException();
        public void Write(System.IO.Stream stream) => throw new global::System.NotSupportedException();
        public void Write(System.IO.Stream stream, Mono.Cecil.WriterParameters parameters) => throw new global::System.NotSupportedException();
        public void Write(string fileName) => throw new global::System.NotSupportedException();
        public void Write(string fileName, Mono.Cecil.WriterParameters parameters) => throw new global::System.NotSupportedException();
    }

    public enum AssemblyHashAlgorithm : uint
    {
        None = 0,
        MD5 = 32771,
        SHA1 = 32772,
        SHA256 = 32780,
        SHA384 = 32781,
        SHA512 = 32782,
        Reserved = 32771,
    }

    public sealed class AssemblyLinkedResource : Mono.Cecil.Resource
    {
        public AssemblyLinkedResource(string name, Mono.Cecil.ManifestResourceAttributes flags) { }
        public AssemblyLinkedResource(string name, Mono.Cecil.ManifestResourceAttributes flags, Mono.Cecil.AssemblyNameReference reference) { }
        public Mono.Cecil.AssemblyNameReference Assembly { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override Mono.Cecil.ResourceType ResourceType { get => throw new global::System.NotSupportedException(); }
    }

    public sealed class AssemblyNameDefinition : Mono.Cecil.AssemblyNameReference
    {
        public AssemblyNameDefinition(string name, System.Version version) : base(default(string), default(System.Version)) { }
        public override System.Byte[] Hash { get => throw new global::System.NotSupportedException(); }
    }

    public class AssemblyNameReference : Mono.Cecil.IMetadataScope, Mono.Cecil.IMetadataTokenProvider
    {
        public AssemblyNameReference(string name, System.Version version) { }
        public Mono.Cecil.AssemblyAttributes Attributes { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public string Culture { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public string FullName { get => throw new global::System.NotSupportedException(); }
        public bool HasPublicKey { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public virtual System.Byte[] Hash { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.AssemblyHashAlgorithm HashAlgorithm { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsRetargetable { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsSideBySideCompatible { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsWindowsRuntime { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public virtual Mono.Cecil.MetadataScopeType MetadataScopeType { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.MetadataToken MetadataToken { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public string Name { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public System.Byte[] PublicKey { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public System.Byte[] PublicKeyToken { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public System.Version Version { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public static Mono.Cecil.AssemblyNameReference Parse(string fullName) => throw new global::System.NotSupportedException();
        public override string ToString() => throw new global::System.NotSupportedException();
    }

    [global::System.Serializable]
    public sealed class AssemblyResolutionException : System.IO.FileNotFoundException
    {
        public AssemblyResolutionException(Mono.Cecil.AssemblyNameReference reference) { }
        public AssemblyResolutionException(Mono.Cecil.AssemblyNameReference reference, System.Exception innerException) { }
        public Mono.Cecil.AssemblyNameReference AssemblyReference { get => throw new global::System.NotSupportedException(); }
    }

    public sealed class AssemblyResolveEventArgs : System.EventArgs
    {
        public AssemblyResolveEventArgs(Mono.Cecil.AssemblyNameReference reference) { }
        public Mono.Cecil.AssemblyNameReference AssemblyReference { get => throw new global::System.NotSupportedException(); }
    }

    public delegate Mono.Cecil.AssemblyDefinition AssemblyResolveEventHandler(object sender, Mono.Cecil.AssemblyNameReference reference);

    public abstract class BaseAssemblyResolver : Mono.Cecil.IAssemblyResolver, System.IDisposable
    {
        protected BaseAssemblyResolver() { }
        public event Mono.Cecil.AssemblyResolveEventHandler ResolveFailure;
        public void AddSearchDirectory(string directory) => throw new global::System.NotSupportedException();
        public void Dispose() => throw new global::System.NotSupportedException();
        protected virtual void Dispose(bool disposing) => throw new global::System.NotSupportedException();
        public System.String[] GetSearchDirectories() => throw new global::System.NotSupportedException();
        public void RemoveSearchDirectory(string directory) => throw new global::System.NotSupportedException();
        public virtual Mono.Cecil.AssemblyDefinition Resolve(Mono.Cecil.AssemblyNameReference name) => throw new global::System.NotSupportedException();
        public virtual Mono.Cecil.AssemblyDefinition Resolve(Mono.Cecil.AssemblyNameReference name, Mono.Cecil.ReaderParameters parameters) => throw new global::System.NotSupportedException();
        protected virtual Mono.Cecil.AssemblyDefinition SearchDirectory(Mono.Cecil.AssemblyNameReference name, System.Collections.Generic.IEnumerable<System.String> directories, Mono.Cecil.ReaderParameters parameters) => throw new global::System.NotSupportedException();
    }

    public sealed class ByReferenceType : Mono.Cecil.TypeSpecification
    {
        public ByReferenceType(Mono.Cecil.TypeReference type) { }
        public override string FullName { get => throw new global::System.NotSupportedException(); }
        public override bool IsByReference { get => throw new global::System.NotSupportedException(); }
        public override bool IsValueType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override string Name { get => throw new global::System.NotSupportedException(); }
    }

    public sealed class CallSite : Mono.Cecil.IMetadataTokenProvider, Mono.Cecil.IMethodSignature
    {
        public CallSite(Mono.Cecil.TypeReference returnType) { }
        public Mono.Cecil.MethodCallingConvention CallingConvention { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool ExplicitThis { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public string FullName { get => throw new global::System.NotSupportedException(); }
        public bool HasParameters { get => throw new global::System.NotSupportedException(); }
        public bool HasThis { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.MetadataToken MetadataToken { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.MethodReturnType MethodReturnType { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.ModuleDefinition Module { get => throw new global::System.NotSupportedException(); }
        public string Name { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public string Namespace { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.ParameterDefinition> Parameters { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.TypeReference ReturnType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.IMetadataScope Scope { get => throw new global::System.NotSupportedException(); }
        public override string ToString() => throw new global::System.NotSupportedException();
    }

    public sealed class CustomAttribute : Mono.Cecil.ICustomAttribute
    {
        public CustomAttribute(Mono.Cecil.MethodReference constructor) { }
        public CustomAttribute(Mono.Cecil.MethodReference constructor, System.Byte[] blob) { }
        public Mono.Cecil.TypeReference AttributeType { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.MethodReference Constructor { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.CustomAttributeArgument> ConstructorArguments { get => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.CustomAttributeNamedArgument> Fields { get => throw new global::System.NotSupportedException(); }
        public bool HasConstructorArguments { get => throw new global::System.NotSupportedException(); }
        public bool HasFields { get => throw new global::System.NotSupportedException(); }
        public bool HasProperties { get => throw new global::System.NotSupportedException(); }
        public bool IsResolved { get => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.CustomAttributeNamedArgument> Properties { get => throw new global::System.NotSupportedException(); }
        public System.Byte[] GetBlob() => throw new global::System.NotSupportedException();
    }

    public struct CustomAttributeArgument
    {
        public CustomAttributeArgument(Mono.Cecil.TypeReference type, object value) { this = default; }
        public Mono.Cecil.TypeReference Type { get => throw new global::System.NotSupportedException(); }
        public object Value { get => throw new global::System.NotSupportedException(); }
    }

    public struct CustomAttributeNamedArgument
    {
        public CustomAttributeNamedArgument(string name, Mono.Cecil.CustomAttributeArgument argument) { this = default; }
        public Mono.Cecil.CustomAttributeArgument Argument { get => throw new global::System.NotSupportedException(); }
        public string Name { get => throw new global::System.NotSupportedException(); }
    }

    public sealed class CustomMarshalInfo : Mono.Cecil.MarshalInfo
    {
        public CustomMarshalInfo() : base(default(Mono.Cecil.NativeType)) { }
        public string Cookie { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public System.Guid Guid { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.TypeReference ManagedType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public string UnmanagedType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
    }

    public class DefaultAssemblyResolver : Mono.Cecil.BaseAssemblyResolver
    {
        public DefaultAssemblyResolver() { }
        protected override void Dispose(bool disposing) => throw new global::System.NotSupportedException();
        protected void RegisterAssembly(Mono.Cecil.AssemblyDefinition assembly) => throw new global::System.NotSupportedException();
        public override Mono.Cecil.AssemblyDefinition Resolve(Mono.Cecil.AssemblyNameReference name) => throw new global::System.NotSupportedException();
    }

    public class DefaultMetadataImporter : Mono.Cecil.IMetadataImporter
    {
        protected readonly Mono.Cecil.ModuleDefinition module;
        public DefaultMetadataImporter(Mono.Cecil.ModuleDefinition module) { }
        public virtual Mono.Cecil.AssemblyNameReference ImportReference(Mono.Cecil.AssemblyNameReference name) => throw new global::System.NotSupportedException();
        public virtual Mono.Cecil.FieldReference ImportReference(Mono.Cecil.FieldReference field, Mono.Cecil.IGenericParameterProvider context) => throw new global::System.NotSupportedException();
        public virtual Mono.Cecil.MethodReference ImportReference(Mono.Cecil.MethodReference method, Mono.Cecil.IGenericParameterProvider context) => throw new global::System.NotSupportedException();
        public virtual Mono.Cecil.TypeReference ImportReference(Mono.Cecil.TypeReference type, Mono.Cecil.IGenericParameterProvider context) => throw new global::System.NotSupportedException();
        protected Mono.Cecil.IMetadataScope ImportScope(Mono.Cecil.IMetadataScope scope) => throw new global::System.NotSupportedException();
        protected virtual Mono.Cecil.IMetadataScope ImportScope(Mono.Cecil.TypeReference type) => throw new global::System.NotSupportedException();
    }

    public class DefaultReflectionImporter : Mono.Cecil.IReflectionImporter
    {
        protected readonly Mono.Cecil.ModuleDefinition module;
        public DefaultReflectionImporter(Mono.Cecil.ModuleDefinition module) { }
        public virtual Mono.Cecil.AssemblyNameReference ImportReference(System.Reflection.AssemblyName name) => throw new global::System.NotSupportedException();
        public virtual Mono.Cecil.FieldReference ImportReference(System.Reflection.FieldInfo field, Mono.Cecil.IGenericParameterProvider context) => throw new global::System.NotSupportedException();
        public virtual Mono.Cecil.MethodReference ImportReference(System.Reflection.MethodBase method, Mono.Cecil.IGenericParameterProvider context) => throw new global::System.NotSupportedException();
        public virtual Mono.Cecil.TypeReference ImportReference(System.Type type, Mono.Cecil.IGenericParameterProvider context) => throw new global::System.NotSupportedException();
        protected Mono.Cecil.AssemblyNameReference ImportScope(System.Reflection.Assembly assembly) => throw new global::System.NotSupportedException();
        protected virtual Mono.Cecil.IMetadataScope ImportScope(System.Type type) => throw new global::System.NotSupportedException();
    }

    public sealed class EmbeddedResource : Mono.Cecil.Resource
    {
        public EmbeddedResource(string name, Mono.Cecil.ManifestResourceAttributes attributes, System.Byte[] data) { }
        public EmbeddedResource(string name, Mono.Cecil.ManifestResourceAttributes attributes, System.IO.Stream stream) { }
        public override Mono.Cecil.ResourceType ResourceType { get => throw new global::System.NotSupportedException(); }
        public System.Byte[] GetResourceData() => throw new global::System.NotSupportedException();
        public System.IO.Stream GetResourceStream() => throw new global::System.NotSupportedException();
    }

    [global::System.Flags]
    public enum EventAttributes : ushort
    {
        None = 0,
        SpecialName = 512,
        RTSpecialName = 1024,
    }

    public sealed class EventDefinition : Mono.Cecil.EventReference, Mono.Cecil.ICustomAttributeProvider, Mono.Cecil.IMemberDefinition, Mono.Cecil.IMetadataTokenProvider
    {
        public EventDefinition(string name, Mono.Cecil.EventAttributes attributes, Mono.Cecil.TypeReference eventType) : base(default(string), default(Mono.Cecil.TypeReference)) { }
        public Mono.Cecil.MethodDefinition AddMethod { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.EventAttributes Attributes { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.CustomAttribute> CustomAttributes { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.TypeDefinition DeclaringType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool HasCustomAttributes { get => throw new global::System.NotSupportedException(); }
        public bool HasOtherMethods { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.MethodDefinition InvokeMethod { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override bool IsDefinition { get => throw new global::System.NotSupportedException(); }
        public bool IsRuntimeSpecialName { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsSpecialName { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.MethodDefinition> OtherMethods { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.MethodDefinition RemoveMethod { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override Mono.Cecil.EventDefinition Resolve() => throw new global::System.NotSupportedException();
    }

    public abstract class EventReference : Mono.Cecil.MemberReference
    {
        protected EventReference(string name, Mono.Cecil.TypeReference eventType) { }
        public Mono.Cecil.TypeReference EventType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override string FullName { get => throw new global::System.NotSupportedException(); }
        protected override Mono.Cecil.IMemberDefinition ResolveDefinition() => throw new global::System.NotSupportedException();
        public abstract Mono.Cecil.EventDefinition Resolve();
    }

    public sealed class ExportedType : Mono.Cecil.IMetadataTokenProvider
    {
        public ExportedType(string @namespace, string name, Mono.Cecil.ModuleDefinition module, Mono.Cecil.IMetadataScope scope) { }
        public Mono.Cecil.TypeAttributes Attributes { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.ExportedType DeclaringType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public string FullName { get => throw new global::System.NotSupportedException(); }
        public bool HasSecurity { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public int Identifier { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsAbstract { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsAnsiClass { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsAutoClass { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsAutoLayout { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsBeforeFieldInit { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsClass { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsExplicitLayout { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsForwarder { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsImport { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsInterface { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsNestedAssembly { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsNestedFamily { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsNestedFamilyAndAssembly { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsNestedFamilyOrAssembly { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsNestedPrivate { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsNestedPublic { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsNotPublic { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsPublic { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsRuntimeSpecialName { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsSealed { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsSequentialLayout { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsSerializable { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsSpecialName { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsUnicodeClass { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.MetadataToken MetadataToken { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public string Name { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public string Namespace { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.IMetadataScope Scope { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.TypeDefinition Resolve() => throw new global::System.NotSupportedException();
        public override string ToString() => throw new global::System.NotSupportedException();
    }

    [global::System.Flags]
    public enum FieldAttributes : ushort
    {
        FieldAccessMask = 7,
        CompilerControlled = 0,
        Private = 1,
        FamANDAssem = 2,
        Assembly = 3,
        Family = 4,
        FamORAssem = 5,
        Public = 6,
        Static = 16,
        InitOnly = 32,
        Literal = 64,
        NotSerialized = 128,
        SpecialName = 512,
        PInvokeImpl = 8192,
        RTSpecialName = 1024,
        HasFieldMarshal = 4096,
        HasDefault = 32768,
        HasFieldRVA = 256,
    }

    public sealed class FieldDefinition : Mono.Cecil.FieldReference, Mono.Cecil.IConstantProvider, Mono.Cecil.ICustomAttributeProvider, Mono.Cecil.IMarshalInfoProvider, Mono.Cecil.IMemberDefinition, Mono.Cecil.IMetadataTokenProvider
    {
        public FieldDefinition(string name, Mono.Cecil.FieldAttributes attributes, Mono.Cecil.TypeReference fieldType) : base(default(string), default(Mono.Cecil.TypeReference)) { }
        public Mono.Cecil.FieldAttributes Attributes { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public object Constant { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.CustomAttribute> CustomAttributes { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.TypeDefinition DeclaringType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool HasConstant { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool HasCustomAttributes { get => throw new global::System.NotSupportedException(); }
        public bool HasDefault { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool HasFieldRVA { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool HasLayoutInfo { get => throw new global::System.NotSupportedException(); }
        public bool HasMarshalInfo { get => throw new global::System.NotSupportedException(); }
        public System.Byte[] InitialValue { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsAssembly { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsCompilerControlled { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override bool IsDefinition { get => throw new global::System.NotSupportedException(); }
        public bool IsFamily { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsFamilyAndAssembly { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsFamilyOrAssembly { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsInitOnly { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsLiteral { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsNotSerialized { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsPInvokeImpl { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsPrivate { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsPublic { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsRuntimeSpecialName { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsSpecialName { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsStatic { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.MarshalInfo MarshalInfo { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public int Offset { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public int RVA { get => throw new global::System.NotSupportedException(); }
        public override Mono.Cecil.FieldDefinition Resolve() => throw new global::System.NotSupportedException();
    }

    public class FieldReference : Mono.Cecil.MemberReference
    {
        public FieldReference(string name, Mono.Cecil.TypeReference fieldType) { }
        public FieldReference(string name, Mono.Cecil.TypeReference fieldType, Mono.Cecil.TypeReference declaringType) { }
        public override bool ContainsGenericParameter { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.TypeReference FieldType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override string FullName { get => throw new global::System.NotSupportedException(); }
        protected override Mono.Cecil.IMemberDefinition ResolveDefinition() => throw new global::System.NotSupportedException();
        public virtual Mono.Cecil.FieldDefinition Resolve() => throw new global::System.NotSupportedException();
    }

    public sealed class FixedArrayMarshalInfo : Mono.Cecil.MarshalInfo
    {
        public FixedArrayMarshalInfo() : base(default(Mono.Cecil.NativeType)) { }
        public Mono.Cecil.NativeType ElementType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public int Size { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
    }

    public sealed class FixedSysStringMarshalInfo : Mono.Cecil.MarshalInfo
    {
        public FixedSysStringMarshalInfo() : base(default(Mono.Cecil.NativeType)) { }
        public int Size { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
    }

    public sealed class FunctionPointerType : Mono.Cecil.TypeSpecification, Mono.Cecil.IMetadataTokenProvider, Mono.Cecil.IMethodSignature
    {
        public FunctionPointerType() { }
        public Mono.Cecil.MethodCallingConvention CallingConvention { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override bool ContainsGenericParameter { get => throw new global::System.NotSupportedException(); }
        public bool ExplicitThis { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override string FullName { get => throw new global::System.NotSupportedException(); }
        public bool HasParameters { get => throw new global::System.NotSupportedException(); }
        public bool HasThis { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override bool IsFunctionPointer { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.MethodReturnType MethodReturnType { get => throw new global::System.NotSupportedException(); }
        public override Mono.Cecil.ModuleDefinition Module { get => throw new global::System.NotSupportedException(); }
        public override string Name { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override string Namespace { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.ParameterDefinition> Parameters { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.TypeReference ReturnType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override Mono.Cecil.IMetadataScope Scope { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override Mono.Cecil.TypeReference GetElementType() => throw new global::System.NotSupportedException();
        public override Mono.Cecil.TypeDefinition Resolve() => throw new global::System.NotSupportedException();
    }

    public sealed class GenericInstanceMethod : Mono.Cecil.MethodSpecification, Mono.Cecil.IGenericContext, Mono.Cecil.IGenericInstance, Mono.Cecil.IMetadataTokenProvider
    {
        public GenericInstanceMethod(Mono.Cecil.MethodReference method) { }
        public override bool ContainsGenericParameter { get => throw new global::System.NotSupportedException(); }
        public override string FullName { get => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.TypeReference> GenericArguments { get => throw new global::System.NotSupportedException(); }
        public bool HasGenericArguments { get => throw new global::System.NotSupportedException(); }
        public override bool IsGenericInstance { get => throw new global::System.NotSupportedException(); }
        Mono.Cecil.IGenericParameterProvider Mono.Cecil.IGenericContext.Method { get => throw new global::System.NotSupportedException(); }
        Mono.Cecil.IGenericParameterProvider Mono.Cecil.IGenericContext.Type { get => throw new global::System.NotSupportedException(); }
    }

    public sealed class GenericInstanceType : Mono.Cecil.TypeSpecification, Mono.Cecil.IGenericContext, Mono.Cecil.IGenericInstance, Mono.Cecil.IMetadataTokenProvider
    {
        public GenericInstanceType(Mono.Cecil.TypeReference type) { }
        public override bool ContainsGenericParameter { get => throw new global::System.NotSupportedException(); }
        public override Mono.Cecil.TypeReference DeclaringType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override string FullName { get => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.TypeReference> GenericArguments { get => throw new global::System.NotSupportedException(); }
        public bool HasGenericArguments { get => throw new global::System.NotSupportedException(); }
        public override bool IsGenericInstance { get => throw new global::System.NotSupportedException(); }
        Mono.Cecil.IGenericParameterProvider Mono.Cecil.IGenericContext.Type { get => throw new global::System.NotSupportedException(); }
    }

    public sealed class GenericParameter : Mono.Cecil.TypeReference, Mono.Cecil.ICustomAttributeProvider, Mono.Cecil.IMetadataTokenProvider
    {
        public GenericParameter(Mono.Cecil.IGenericParameterProvider owner) : base(default(string), default(string)) { }
        public GenericParameter(string name, Mono.Cecil.IGenericParameterProvider owner) : base(default(string), default(string)) { }
        public bool AllowByRefLikeConstraint { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.GenericParameterAttributes Attributes { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.GenericParameterConstraint> Constraints { get => throw new global::System.NotSupportedException(); }
        public override bool ContainsGenericParameter { get => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.CustomAttribute> CustomAttributes { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.MethodReference DeclaringMethod { get => throw new global::System.NotSupportedException(); }
        public override Mono.Cecil.TypeReference DeclaringType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override string FullName { get => throw new global::System.NotSupportedException(); }
        public bool HasConstraints { get => throw new global::System.NotSupportedException(); }
        public bool HasCustomAttributes { get => throw new global::System.NotSupportedException(); }
        public bool HasDefaultConstructorConstraint { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool HasNotNullableValueTypeConstraint { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool HasReferenceTypeConstraint { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsContravariant { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsCovariant { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override bool IsGenericParameter { get => throw new global::System.NotSupportedException(); }
        public bool IsNonVariant { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override Mono.Cecil.MetadataType MetadataType { get => throw new global::System.NotSupportedException(); }
        public override Mono.Cecil.ModuleDefinition Module { get => throw new global::System.NotSupportedException(); }
        public override string Name { get => throw new global::System.NotSupportedException(); }
        public override string Namespace { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.IGenericParameterProvider Owner { get => throw new global::System.NotSupportedException(); }
        public int Position { get => throw new global::System.NotSupportedException(); }
        public override Mono.Cecil.IMetadataScope Scope { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.GenericParameterType Type { get => throw new global::System.NotSupportedException(); }
        public override Mono.Cecil.TypeDefinition Resolve() => throw new global::System.NotSupportedException();
    }

    [global::System.Flags]
    public enum GenericParameterAttributes : ushort
    {
        VarianceMask = 3,
        NonVariant = 0,
        Covariant = 1,
        Contravariant = 2,
        SpecialConstraintMask = 28,
        ReferenceTypeConstraint = 4,
        NotNullableValueTypeConstraint = 8,
        DefaultConstructorConstraint = 16,
        AllowByRefLikeConstraint = 32,
    }

    public sealed class GenericParameterConstraint : Mono.Cecil.ICustomAttributeProvider, Mono.Cecil.IMetadataTokenProvider
    {
        public GenericParameterConstraint(Mono.Cecil.TypeReference constraintType) { }
        public Mono.Cecil.TypeReference ConstraintType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.CustomAttribute> CustomAttributes { get => throw new global::System.NotSupportedException(); }
        public bool HasCustomAttributes { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.MetadataToken MetadataToken { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
    }

    public enum GenericParameterType : int
    {
        Type = 0,
        Method = 1,
    }

    public interface IAssemblyResolver : System.IDisposable
    {
        Mono.Cecil.AssemblyDefinition Resolve(Mono.Cecil.AssemblyNameReference name);
        Mono.Cecil.AssemblyDefinition Resolve(Mono.Cecil.AssemblyNameReference name, Mono.Cecil.ReaderParameters parameters);
    }

    public interface IConstantProvider : Mono.Cecil.IMetadataTokenProvider
    {
        object Constant { get; set; }
        bool HasConstant { get; set; }
    }

    public interface ICustomAttribute
    {
        Mono.Cecil.TypeReference AttributeType { get; }
        Mono.Collections.Generic.Collection<Mono.Cecil.CustomAttributeArgument> ConstructorArguments { get; }
        Mono.Collections.Generic.Collection<Mono.Cecil.CustomAttributeNamedArgument> Fields { get; }
        bool HasConstructorArguments { get; }
        bool HasFields { get; }
        bool HasProperties { get; }
        Mono.Collections.Generic.Collection<Mono.Cecil.CustomAttributeNamedArgument> Properties { get; }
    }

    public interface ICustomAttributeProvider : Mono.Cecil.IMetadataTokenProvider
    {
        Mono.Collections.Generic.Collection<Mono.Cecil.CustomAttribute> CustomAttributes { get; }
        bool HasCustomAttributes { get; }
    }

    public interface IGenericInstance : Mono.Cecil.IMetadataTokenProvider
    {
        Mono.Collections.Generic.Collection<Mono.Cecil.TypeReference> GenericArguments { get; }
        bool HasGenericArguments { get; }
    }

    public interface IGenericParameterProvider : Mono.Cecil.IMetadataTokenProvider
    {
        Mono.Cecil.GenericParameterType GenericParameterType { get; }
        Mono.Collections.Generic.Collection<Mono.Cecil.GenericParameter> GenericParameters { get; }
        bool HasGenericParameters { get; }
        bool IsDefinition { get; }
        Mono.Cecil.ModuleDefinition Module { get; }
    }

    public interface IMarshalInfoProvider : Mono.Cecil.IMetadataTokenProvider
    {
        bool HasMarshalInfo { get; }
        Mono.Cecil.MarshalInfo MarshalInfo { get; set; }
    }

    public interface IMemberDefinition : Mono.Cecil.ICustomAttributeProvider, Mono.Cecil.IMetadataTokenProvider
    {
        Mono.Cecil.TypeDefinition DeclaringType { get; set; }
        string FullName { get; }
        bool IsRuntimeSpecialName { get; set; }
        bool IsSpecialName { get; set; }
        string Name { get; set; }
    }

    public interface IMetadataImporter
    {
        Mono.Cecil.AssemblyNameReference ImportReference(Mono.Cecil.AssemblyNameReference reference);
        Mono.Cecil.FieldReference ImportReference(Mono.Cecil.FieldReference field, Mono.Cecil.IGenericParameterProvider context);
        Mono.Cecil.MethodReference ImportReference(Mono.Cecil.MethodReference method, Mono.Cecil.IGenericParameterProvider context);
        Mono.Cecil.TypeReference ImportReference(Mono.Cecil.TypeReference type, Mono.Cecil.IGenericParameterProvider context);
    }

    public interface IMetadataImporterProvider
    {
        Mono.Cecil.IMetadataImporter GetMetadataImporter(Mono.Cecil.ModuleDefinition module);
    }

    public interface IMetadataResolver
    {
        Mono.Cecil.FieldDefinition Resolve(Mono.Cecil.FieldReference field);
        Mono.Cecil.MethodDefinition Resolve(Mono.Cecil.MethodReference method);
        Mono.Cecil.TypeDefinition Resolve(Mono.Cecil.TypeReference type);
    }

    public interface IMetadataScope : Mono.Cecil.IMetadataTokenProvider
    {
        Mono.Cecil.MetadataScopeType MetadataScopeType { get; }
        string Name { get; set; }
    }

    public interface IMetadataTokenProvider
    {
        Mono.Cecil.MetadataToken MetadataToken { get; set; }
    }

    public interface IMethodSignature : Mono.Cecil.IMetadataTokenProvider
    {
        Mono.Cecil.MethodCallingConvention CallingConvention { get; set; }
        bool ExplicitThis { get; set; }
        bool HasParameters { get; }
        bool HasThis { get; set; }
        Mono.Cecil.MethodReturnType MethodReturnType { get; }
        Mono.Collections.Generic.Collection<Mono.Cecil.ParameterDefinition> Parameters { get; }
        Mono.Cecil.TypeReference ReturnType { get; set; }
    }

    public interface IModifierType
    {
        Mono.Cecil.TypeReference ElementType { get; }
        Mono.Cecil.TypeReference ModifierType { get; }
    }

    public interface IReflectionImporter
    {
        Mono.Cecil.AssemblyNameReference ImportReference(System.Reflection.AssemblyName reference);
        Mono.Cecil.FieldReference ImportReference(System.Reflection.FieldInfo field, Mono.Cecil.IGenericParameterProvider context);
        Mono.Cecil.MethodReference ImportReference(System.Reflection.MethodBase method, Mono.Cecil.IGenericParameterProvider context);
        Mono.Cecil.TypeReference ImportReference(System.Type type, Mono.Cecil.IGenericParameterProvider context);
    }

    public interface IReflectionImporterProvider
    {
        Mono.Cecil.IReflectionImporter GetReflectionImporter(Mono.Cecil.ModuleDefinition module);
    }

    public interface ISecurityDeclarationProvider : Mono.Cecil.IMetadataTokenProvider
    {
        bool HasSecurityDeclarations { get; }
        Mono.Collections.Generic.Collection<Mono.Cecil.SecurityDeclaration> SecurityDeclarations { get; }
    }

    public sealed class InterfaceImplementation : Mono.Cecil.ICustomAttributeProvider, Mono.Cecil.IMetadataTokenProvider
    {
        public InterfaceImplementation(Mono.Cecil.TypeReference interfaceType) { }
        public Mono.Collections.Generic.Collection<Mono.Cecil.CustomAttribute> CustomAttributes { get => throw new global::System.NotSupportedException(); }
        public bool HasCustomAttributes { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.TypeReference InterfaceType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.MetadataToken MetadataToken { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
    }

    public sealed class LinkedResource : Mono.Cecil.Resource
    {
        public LinkedResource(string name, Mono.Cecil.ManifestResourceAttributes flags) { }
        public LinkedResource(string name, Mono.Cecil.ManifestResourceAttributes flags, string file) { }
        public string File { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public System.Byte[] Hash { get => throw new global::System.NotSupportedException(); }
        public override Mono.Cecil.ResourceType ResourceType { get => throw new global::System.NotSupportedException(); }
    }

    [global::System.Flags]
    public enum ManifestResourceAttributes : uint
    {
        VisibilityMask = 7,
        Public = 1,
        Private = 2,
    }

    public class MarshalInfo
    {
        public MarshalInfo(Mono.Cecil.NativeType native) { }
        public Mono.Cecil.NativeType NativeType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
    }

    public abstract class MemberReference : Mono.Cecil.IMetadataTokenProvider
    {
        internal MemberReference() { }
        public virtual bool ContainsGenericParameter { get => throw new global::System.NotSupportedException(); }
        public virtual Mono.Cecil.TypeReference DeclaringType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public abstract string FullName { get; }
        public virtual bool IsDefinition { get => throw new global::System.NotSupportedException(); }
        public bool IsWindowsRuntimeProjection { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.MetadataToken MetadataToken { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public virtual Mono.Cecil.ModuleDefinition Module { get => throw new global::System.NotSupportedException(); }
        public virtual string Name { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        protected abstract Mono.Cecil.IMemberDefinition ResolveDefinition();
        public Mono.Cecil.IMemberDefinition Resolve() => throw new global::System.NotSupportedException();
        public override string ToString() => throw new global::System.NotSupportedException();
    }

    public enum MetadataKind : int
    {
        Ecma335 = 0,
        WindowsMetadata = 1,
        ManagedWindowsMetadata = 2,
    }

    public class MetadataResolver : Mono.Cecil.IMetadataResolver
    {
        public MetadataResolver(Mono.Cecil.IAssemblyResolver assemblyResolver) { }
        public Mono.Cecil.IAssemblyResolver AssemblyResolver { get => throw new global::System.NotSupportedException(); }
        public static Mono.Cecil.MethodDefinition GetMethod(Mono.Collections.Generic.Collection<Mono.Cecil.MethodDefinition> methods, Mono.Cecil.MethodReference reference) => throw new global::System.NotSupportedException();
        public virtual Mono.Cecil.FieldDefinition Resolve(Mono.Cecil.FieldReference field) => throw new global::System.NotSupportedException();
        public virtual Mono.Cecil.MethodDefinition Resolve(Mono.Cecil.MethodReference method) => throw new global::System.NotSupportedException();
        public virtual Mono.Cecil.TypeDefinition Resolve(Mono.Cecil.TypeReference type) => throw new global::System.NotSupportedException();
    }

    public enum MetadataScopeType : int
    {
        AssemblyNameReference = 0,
        ModuleReference = 1,
        ModuleDefinition = 2,
    }

    public struct MetadataToken : System.IEquatable<Mono.Cecil.MetadataToken>
    {
        public static readonly Mono.Cecil.MetadataToken Zero;
        public MetadataToken(Mono.Cecil.TokenType type) { this = default; }
        public MetadataToken(Mono.Cecil.TokenType type, int rid) { this = default; }
        public MetadataToken(Mono.Cecil.TokenType type, uint rid) { this = default; }
        public MetadataToken(uint token) { this = default; }
        public uint RID { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.TokenType TokenType { get => throw new global::System.NotSupportedException(); }
        public bool Equals(Mono.Cecil.MetadataToken other) => throw new global::System.NotSupportedException();
        public override bool Equals(object obj) => throw new global::System.NotSupportedException();
        public override int GetHashCode() => throw new global::System.NotSupportedException();
        public int ToInt32() => throw new global::System.NotSupportedException();
        public override string ToString() => throw new global::System.NotSupportedException();
        public uint ToUInt32() => throw new global::System.NotSupportedException();
        public static bool operator ==(Mono.Cecil.MetadataToken one, Mono.Cecil.MetadataToken other) => throw new global::System.NotSupportedException();
        public static bool operator !=(Mono.Cecil.MetadataToken one, Mono.Cecil.MetadataToken other) => throw new global::System.NotSupportedException();
    }

    public enum MetadataType : byte
    {
        Void = 1,
        Boolean = 2,
        Char = 3,
        SByte = 4,
        Byte = 5,
        Int16 = 6,
        UInt16 = 7,
        Int32 = 8,
        UInt32 = 9,
        Int64 = 10,
        UInt64 = 11,
        Single = 12,
        Double = 13,
        String = 14,
        Pointer = 15,
        ByReference = 16,
        ValueType = 17,
        Class = 18,
        Var = 19,
        Array = 20,
        GenericInstance = 21,
        TypedByReference = 22,
        IntPtr = 24,
        UIntPtr = 25,
        FunctionPointer = 27,
        Object = 28,
        MVar = 30,
        RequiredModifier = 31,
        OptionalModifier = 32,
        Sentinel = 65,
        Pinned = 69,
    }

    [global::System.Flags]
    public enum MethodAttributes : ushort
    {
        MemberAccessMask = 7,
        CompilerControlled = 0,
        Private = 1,
        FamANDAssem = 2,
        Assembly = 3,
        Family = 4,
        FamORAssem = 5,
        Public = 6,
        Static = 16,
        Final = 32,
        Virtual = 64,
        HideBySig = 128,
        VtableLayoutMask = 256,
        ReuseSlot = 0,
        NewSlot = 256,
        CheckAccessOnOverride = 512,
        Abstract = 1024,
        SpecialName = 2048,
        PInvokeImpl = 8192,
        UnmanagedExport = 8,
        RTSpecialName = 4096,
        HasSecurity = 16384,
        RequireSecObject = 32768,
    }

    public enum MethodCallingConvention : byte
    {
        Default = 0,
        C = 1,
        StdCall = 2,
        ThisCall = 3,
        FastCall = 4,
        VarArg = 5,
        Unmanaged = 9,
        Generic = 16,
    }

    public sealed class MethodDefinition : Mono.Cecil.MethodReference, Mono.Cecil.Cil.ICustomDebugInformationProvider, Mono.Cecil.ICustomAttributeProvider, Mono.Cecil.IMemberDefinition, Mono.Cecil.IMetadataTokenProvider, Mono.Cecil.ISecurityDeclarationProvider
    {
        public MethodDefinition(string name, Mono.Cecil.MethodAttributes attributes, Mono.Cecil.TypeReference returnType) : base(default(string), default(Mono.Cecil.TypeReference)) { }
        public bool AggressiveInlining { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool AggressiveOptimization { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.MethodAttributes Attributes { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.Cil.MethodBody Body { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.CustomAttribute> CustomAttributes { get => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.Cil.CustomDebugInformation> CustomDebugInformations { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.Cil.MethodDebugInformation DebugInformation { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.TypeDefinition DeclaringType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override Mono.Collections.Generic.Collection<Mono.Cecil.GenericParameter> GenericParameters { get => throw new global::System.NotSupportedException(); }
        public bool HasBody { get => throw new global::System.NotSupportedException(); }
        public bool HasCustomAttributes { get => throw new global::System.NotSupportedException(); }
        public bool HasCustomDebugInformations { get => throw new global::System.NotSupportedException(); }
        public override bool HasGenericParameters { get => throw new global::System.NotSupportedException(); }
        public bool HasOverrides { get => throw new global::System.NotSupportedException(); }
        public bool HasPInvokeInfo { get => throw new global::System.NotSupportedException(); }
        public bool HasSecurity { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool HasSecurityDeclarations { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.MethodImplAttributes ImplAttributes { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsAbstract { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsAddOn { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsAssembly { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsCheckAccessOnOverride { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsCompilerControlled { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsConstructor { get => throw new global::System.NotSupportedException(); }
        public override bool IsDefinition { get => throw new global::System.NotSupportedException(); }
        public bool IsFamily { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsFamilyAndAssembly { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsFamilyOrAssembly { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsFinal { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsFire { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsForwardRef { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsGetter { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsHideBySig { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsIL { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsInternalCall { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsManaged { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsNative { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsNewSlot { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsOther { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsPInvokeImpl { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsPreserveSig { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsPrivate { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsPublic { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsRemoveOn { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsReuseSlot { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsRuntime { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsRuntimeSpecialName { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsSetter { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsSpecialName { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsStatic { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsSynchronized { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsUnmanaged { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsUnmanagedExport { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsVirtual { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override string Name { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool NoInlining { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool NoOptimization { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.MethodReference> Overrides { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.PInvokeInfo PInvokeInfo { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public int RVA { get => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.SecurityDeclaration> SecurityDeclarations { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.MethodSemanticsAttributes SemanticsAttributes { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override Mono.Cecil.MethodDefinition Resolve() => throw new global::System.NotSupportedException();
    }

    [global::System.Flags]
    public enum MethodImplAttributes : ushort
    {
        CodeTypeMask = 3,
        IL = 0,
        Native = 1,
        OPTIL = 2,
        Runtime = 3,
        ManagedMask = 4,
        Unmanaged = 4,
        Managed = 0,
        ForwardRef = 16,
        PreserveSig = 128,
        InternalCall = 4096,
        Synchronized = 32,
        NoOptimization = 64,
        NoInlining = 8,
        AggressiveInlining = 256,
        AggressiveOptimization = 512,
    }

    public class MethodReference : Mono.Cecil.MemberReference, Mono.Cecil.IGenericContext, Mono.Cecil.IGenericParameterProvider, Mono.Cecil.IMetadataTokenProvider, Mono.Cecil.IMethodSignature
    {
        public MethodReference(string name, Mono.Cecil.TypeReference returnType) { }
        public MethodReference(string name, Mono.Cecil.TypeReference returnType, Mono.Cecil.TypeReference declaringType) { }
        public virtual Mono.Cecil.MethodCallingConvention CallingConvention { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override bool ContainsGenericParameter { get => throw new global::System.NotSupportedException(); }
        public virtual bool ExplicitThis { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override string FullName { get => throw new global::System.NotSupportedException(); }
        public virtual Mono.Collections.Generic.Collection<Mono.Cecil.GenericParameter> GenericParameters { get => throw new global::System.NotSupportedException(); }
        public virtual bool HasGenericParameters { get => throw new global::System.NotSupportedException(); }
        public virtual bool HasParameters { get => throw new global::System.NotSupportedException(); }
        public virtual bool HasThis { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public virtual bool IsGenericInstance { get => throw new global::System.NotSupportedException(); }
        public virtual Mono.Cecil.MethodReturnType MethodReturnType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        Mono.Cecil.IGenericParameterProvider Mono.Cecil.IGenericContext.Method { get => throw new global::System.NotSupportedException(); }
        Mono.Cecil.IGenericParameterProvider Mono.Cecil.IGenericContext.Type { get => throw new global::System.NotSupportedException(); }
        Mono.Cecil.GenericParameterType Mono.Cecil.IGenericParameterProvider.GenericParameterType { get => throw new global::System.NotSupportedException(); }
        public virtual Mono.Collections.Generic.Collection<Mono.Cecil.ParameterDefinition> Parameters { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.TypeReference ReturnType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public virtual Mono.Cecil.MethodReference GetElementMethod() => throw new global::System.NotSupportedException();
        protected override Mono.Cecil.IMemberDefinition ResolveDefinition() => throw new global::System.NotSupportedException();
        public virtual Mono.Cecil.MethodDefinition Resolve() => throw new global::System.NotSupportedException();
    }

    public sealed class MethodReturnType : Mono.Cecil.IConstantProvider, Mono.Cecil.ICustomAttributeProvider, Mono.Cecil.IMarshalInfoProvider, Mono.Cecil.IMetadataTokenProvider
    {
        public MethodReturnType(Mono.Cecil.IMethodSignature method) { }
        public Mono.Cecil.ParameterAttributes Attributes { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public object Constant { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.CustomAttribute> CustomAttributes { get => throw new global::System.NotSupportedException(); }
        public bool HasConstant { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool HasCustomAttributes { get => throw new global::System.NotSupportedException(); }
        public bool HasDefault { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool HasFieldMarshal { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool HasMarshalInfo { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.MarshalInfo MarshalInfo { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.MetadataToken MetadataToken { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.IMethodSignature Method { get => throw new global::System.NotSupportedException(); }
        public string Name { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.TypeReference ReturnType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
    }

    [global::System.Flags]
    public enum MethodSemanticsAttributes : ushort
    {
        None = 0,
        Setter = 1,
        Getter = 2,
        Other = 4,
        AddOn = 8,
        RemoveOn = 16,
        Fire = 32,
    }

    public abstract class MethodSpecification : Mono.Cecil.MethodReference
    {
        internal MethodSpecification() : base(default(string), default(Mono.Cecil.TypeReference)) { }
        public override Mono.Cecil.MethodCallingConvention CallingConvention { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override bool ContainsGenericParameter { get => throw new global::System.NotSupportedException(); }
        public override Mono.Cecil.TypeReference DeclaringType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.MethodReference ElementMethod { get => throw new global::System.NotSupportedException(); }
        public override bool ExplicitThis { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override bool HasParameters { get => throw new global::System.NotSupportedException(); }
        public override bool HasThis { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override Mono.Cecil.MethodReturnType MethodReturnType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override Mono.Cecil.ModuleDefinition Module { get => throw new global::System.NotSupportedException(); }
        public override string Name { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override Mono.Collections.Generic.Collection<Mono.Cecil.ParameterDefinition> Parameters { get => throw new global::System.NotSupportedException(); }
        public override sealed Mono.Cecil.MethodReference GetElementMethod() => throw new global::System.NotSupportedException();
    }

    [global::System.Flags]
    public enum ModuleAttributes : int
    {
        ILOnly = 1,
        Required32Bit = 2,
        ILLibrary = 4,
        StrongNameSigned = 8,
        Preferred32Bit = 131072,
    }

    [global::System.Flags]
    public enum ModuleCharacteristics : int
    {
        HighEntropyVA = 32,
        DynamicBase = 64,
        NoSEH = 1024,
        NXCompat = 256,
        AppContainer = 4096,
        TerminalServerAware = 32768,
    }

    public sealed class ModuleDefinition : Mono.Cecil.ModuleReference, Mono.Cecil.Cil.ICustomDebugInformationProvider, Mono.Cecil.ICustomAttributeProvider, Mono.Cecil.IMetadataTokenProvider, System.IDisposable
    {
        internal ModuleDefinition() : base(default(string)) { }
        public Mono.Cecil.TargetArchitecture Architecture { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.AssemblyDefinition Assembly { get => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.AssemblyNameReference> AssemblyReferences { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.IAssemblyResolver AssemblyResolver { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.ModuleAttributes Attributes { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.ModuleCharacteristics Characteristics { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.CustomAttribute> CustomAttributes { get => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.Cil.CustomDebugInformation> CustomDebugInformations { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.MethodDefinition EntryPoint { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.ExportedType> ExportedTypes { get => throw new global::System.NotSupportedException(); }
        public string FileName { get => throw new global::System.NotSupportedException(); }
        public string FullyQualifiedName { get => throw new global::System.NotSupportedException(); }
        public bool HasAssemblyReferences { get => throw new global::System.NotSupportedException(); }
        public bool HasCustomAttributes { get => throw new global::System.NotSupportedException(); }
        public bool HasCustomDebugInformations { get => throw new global::System.NotSupportedException(); }
        public bool HasDebugHeader { get => throw new global::System.NotSupportedException(); }
        public bool HasExportedTypes { get => throw new global::System.NotSupportedException(); }
        public bool HasModuleReferences { get => throw new global::System.NotSupportedException(); }
        public bool HasResources { get => throw new global::System.NotSupportedException(); }
        public bool HasSymbols { get => throw new global::System.NotSupportedException(); }
        public bool HasTypes { get => throw new global::System.NotSupportedException(); }
        public bool IsMain { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.ModuleKind Kind { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.MetadataKind MetadataKind { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.IMetadataResolver MetadataResolver { get => throw new global::System.NotSupportedException(); }
        public override Mono.Cecil.MetadataScopeType MetadataScopeType { get => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.ModuleReference> ModuleReferences { get => throw new global::System.NotSupportedException(); }
        public System.Guid Mvid { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.Resource> Resources { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.TargetRuntime Runtime { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public string RuntimeVersion { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.Cil.ISymbolReader SymbolReader { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.TypeSystem TypeSystem { get => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.TypeDefinition> Types { get => throw new global::System.NotSupportedException(); }
        public static Mono.Cecil.ModuleDefinition CreateModule(string name, Mono.Cecil.ModuleKind kind) => throw new global::System.NotSupportedException();
        public static Mono.Cecil.ModuleDefinition CreateModule(string name, Mono.Cecil.ModuleParameters parameters) => throw new global::System.NotSupportedException();
        public void Dispose() => throw new global::System.NotSupportedException();
        public System.Collections.Generic.IEnumerable<Mono.Cecil.CustomAttribute> GetCustomAttributes() => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.ImageDebugHeader GetDebugHeader() => throw new global::System.NotSupportedException();
        public System.Collections.Generic.IEnumerable<Mono.Cecil.MemberReference> GetMemberReferences() => throw new global::System.NotSupportedException();
        public System.Collections.Generic.IEnumerable<Mono.Cecil.TypeReference> GetTypeReferences() => throw new global::System.NotSupportedException();
        public Mono.Cecil.TypeDefinition GetType(string fullName) => throw new global::System.NotSupportedException();
        public Mono.Cecil.TypeReference GetType(string fullName, bool runtimeName) => throw new global::System.NotSupportedException();
        public Mono.Cecil.TypeDefinition GetType(string @namespace, string name) => throw new global::System.NotSupportedException();
        public System.Collections.Generic.IEnumerable<Mono.Cecil.TypeDefinition> GetTypes() => throw new global::System.NotSupportedException();
        public bool HasTypeReference(string fullName) => throw new global::System.NotSupportedException();
        public bool HasTypeReference(string scope, string fullName) => throw new global::System.NotSupportedException();
        public void ImmediateRead() => throw new global::System.NotSupportedException();
        public Mono.Cecil.FieldReference ImportReference(Mono.Cecil.FieldReference field) => throw new global::System.NotSupportedException();
        public Mono.Cecil.FieldReference ImportReference(Mono.Cecil.FieldReference field, Mono.Cecil.IGenericParameterProvider context) => throw new global::System.NotSupportedException();
        public Mono.Cecil.MethodReference ImportReference(Mono.Cecil.MethodReference method) => throw new global::System.NotSupportedException();
        public Mono.Cecil.MethodReference ImportReference(Mono.Cecil.MethodReference method, Mono.Cecil.IGenericParameterProvider context) => throw new global::System.NotSupportedException();
        public Mono.Cecil.TypeReference ImportReference(Mono.Cecil.TypeReference type) => throw new global::System.NotSupportedException();
        public Mono.Cecil.TypeReference ImportReference(Mono.Cecil.TypeReference type, Mono.Cecil.IGenericParameterProvider context) => throw new global::System.NotSupportedException();
        public Mono.Cecil.FieldReference ImportReference(System.Reflection.FieldInfo field) => throw new global::System.NotSupportedException();
        public Mono.Cecil.FieldReference ImportReference(System.Reflection.FieldInfo field, Mono.Cecil.IGenericParameterProvider context) => throw new global::System.NotSupportedException();
        public Mono.Cecil.MethodReference ImportReference(System.Reflection.MethodBase method) => throw new global::System.NotSupportedException();
        public Mono.Cecil.MethodReference ImportReference(System.Reflection.MethodBase method, Mono.Cecil.IGenericParameterProvider context) => throw new global::System.NotSupportedException();
        public Mono.Cecil.TypeReference ImportReference(System.Type type) => throw new global::System.NotSupportedException();
        public Mono.Cecil.TypeReference ImportReference(System.Type type, Mono.Cecil.IGenericParameterProvider context) => throw new global::System.NotSupportedException();
        public Mono.Cecil.FieldReference Import(Mono.Cecil.FieldReference field) => throw new global::System.NotSupportedException();
        public Mono.Cecil.FieldReference Import(Mono.Cecil.FieldReference field, Mono.Cecil.IGenericParameterProvider context) => throw new global::System.NotSupportedException();
        public Mono.Cecil.MethodReference Import(Mono.Cecil.MethodReference method) => throw new global::System.NotSupportedException();
        public Mono.Cecil.MethodReference Import(Mono.Cecil.MethodReference method, Mono.Cecil.IGenericParameterProvider context) => throw new global::System.NotSupportedException();
        public Mono.Cecil.TypeReference Import(Mono.Cecil.TypeReference type) => throw new global::System.NotSupportedException();
        public Mono.Cecil.TypeReference Import(Mono.Cecil.TypeReference type, Mono.Cecil.IGenericParameterProvider context) => throw new global::System.NotSupportedException();
        public Mono.Cecil.FieldReference Import(System.Reflection.FieldInfo field) => throw new global::System.NotSupportedException();
        public Mono.Cecil.FieldReference Import(System.Reflection.FieldInfo field, Mono.Cecil.IGenericParameterProvider context) => throw new global::System.NotSupportedException();
        public Mono.Cecil.MethodReference Import(System.Reflection.MethodBase method) => throw new global::System.NotSupportedException();
        public Mono.Cecil.MethodReference Import(System.Reflection.MethodBase method, Mono.Cecil.IGenericParameterProvider context) => throw new global::System.NotSupportedException();
        public Mono.Cecil.TypeReference Import(System.Type type) => throw new global::System.NotSupportedException();
        public Mono.Cecil.TypeReference Import(System.Type type, Mono.Cecil.IGenericParameterProvider context) => throw new global::System.NotSupportedException();
        public Mono.Cecil.IMetadataTokenProvider LookupToken(Mono.Cecil.MetadataToken token) => throw new global::System.NotSupportedException();
        public Mono.Cecil.IMetadataTokenProvider LookupToken(int token) => throw new global::System.NotSupportedException();
        public static Mono.Cecil.ModuleDefinition ReadModule(System.IO.Stream stream) => throw new global::System.NotSupportedException();
        public static Mono.Cecil.ModuleDefinition ReadModule(System.IO.Stream stream, Mono.Cecil.ReaderParameters parameters) => throw new global::System.NotSupportedException();
        public static Mono.Cecil.ModuleDefinition ReadModule(string fileName) => throw new global::System.NotSupportedException();
        public static Mono.Cecil.ModuleDefinition ReadModule(string fileName, Mono.Cecil.ReaderParameters parameters) => throw new global::System.NotSupportedException();
        public void ReadSymbols() => throw new global::System.NotSupportedException();
        public void ReadSymbols(Mono.Cecil.Cil.ISymbolReader reader) => throw new global::System.NotSupportedException();
        public void ReadSymbols(Mono.Cecil.Cil.ISymbolReader reader, bool throwIfSymbolsAreNotMaching) => throw new global::System.NotSupportedException();
        public bool TryGetTypeReference(string fullName, out Mono.Cecil.TypeReference type) => throw new global::System.NotSupportedException();
        public bool TryGetTypeReference(string scope, string fullName, out Mono.Cecil.TypeReference type) => throw new global::System.NotSupportedException();
        public void Write() => throw new global::System.NotSupportedException();
        public void Write(Mono.Cecil.WriterParameters parameters) => throw new global::System.NotSupportedException();
        public void Write(System.IO.Stream stream) => throw new global::System.NotSupportedException();
        public void Write(System.IO.Stream stream, Mono.Cecil.WriterParameters parameters) => throw new global::System.NotSupportedException();
        public void Write(string fileName) => throw new global::System.NotSupportedException();
        public void Write(string fileName, Mono.Cecil.WriterParameters parameters) => throw new global::System.NotSupportedException();
    }

    public enum ModuleKind : int
    {
        Dll = 0,
        Console = 1,
        Windows = 2,
        NetModule = 3,
    }

    public sealed class ModuleParameters
    {
        public ModuleParameters() { }
        public Mono.Cecil.TargetArchitecture Architecture { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.IAssemblyResolver AssemblyResolver { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.ModuleKind Kind { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.IMetadataImporterProvider MetadataImporterProvider { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.IMetadataResolver MetadataResolver { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.IReflectionImporterProvider ReflectionImporterProvider { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.TargetRuntime Runtime { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public System.Nullable<System.UInt32> Timestamp { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
    }

    public class ModuleReference : Mono.Cecil.IMetadataScope, Mono.Cecil.IMetadataTokenProvider
    {
        public ModuleReference(string name) { }
        public virtual Mono.Cecil.MetadataScopeType MetadataScopeType { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.MetadataToken MetadataToken { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public string Name { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override string ToString() => throw new global::System.NotSupportedException();
    }

    public enum NativeType : int
    {
        None = 102,
        Boolean = 2,
        I1 = 3,
        U1 = 4,
        I2 = 5,
        U2 = 6,
        I4 = 7,
        U4 = 8,
        I8 = 9,
        U8 = 10,
        R4 = 11,
        R8 = 12,
        LPStr = 20,
        Int = 31,
        UInt = 32,
        Func = 38,
        Array = 42,
        Currency = 15,
        BStr = 19,
        LPWStr = 21,
        LPTStr = 22,
        FixedSysString = 23,
        IUnknown = 25,
        IDispatch = 26,
        Struct = 27,
        IntF = 28,
        SafeArray = 29,
        FixedArray = 30,
        ByValStr = 34,
        ANSIBStr = 35,
        TBStr = 36,
        VariantBool = 37,
        ASAny = 40,
        LPStruct = 43,
        CustomMarshaler = 44,
        Error = 45,
        Max = 80,
    }

    public sealed class OptionalModifierType : Mono.Cecil.TypeSpecification, Mono.Cecil.IModifierType
    {
        public OptionalModifierType(Mono.Cecil.TypeReference modifierType, Mono.Cecil.TypeReference type) { }
        public override bool ContainsGenericParameter { get => throw new global::System.NotSupportedException(); }
        public override string FullName { get => throw new global::System.NotSupportedException(); }
        public override bool IsOptionalModifier { get => throw new global::System.NotSupportedException(); }
        public override bool IsValueType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.TypeReference ModifierType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override string Name { get => throw new global::System.NotSupportedException(); }
    }

    [global::System.Flags]
    public enum PInvokeAttributes : ushort
    {
        NoMangle = 1,
        CharSetMask = 6,
        CharSetNotSpec = 0,
        CharSetAnsi = 2,
        CharSetUnicode = 4,
        CharSetAuto = 6,
        SupportsLastError = 64,
        CallConvMask = 1792,
        CallConvWinapi = 256,
        CallConvCdecl = 512,
        CallConvStdCall = 768,
        CallConvThiscall = 1024,
        CallConvFastcall = 1280,
        BestFitMask = 48,
        BestFitEnabled = 16,
        BestFitDisabled = 32,
        ThrowOnUnmappableCharMask = 12288,
        ThrowOnUnmappableCharEnabled = 4096,
        ThrowOnUnmappableCharDisabled = 8192,
    }

    public sealed class PInvokeInfo
    {
        public PInvokeInfo(Mono.Cecil.PInvokeAttributes attributes, string entryPoint, Mono.Cecil.ModuleReference module) { }
        public Mono.Cecil.PInvokeAttributes Attributes { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public string EntryPoint { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsBestFitDisabled { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsBestFitEnabled { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsCallConvCdecl { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsCallConvFastcall { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsCallConvStdCall { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsCallConvThiscall { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsCallConvWinapi { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsCharSetAnsi { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsCharSetAuto { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsCharSetNotSpec { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsCharSetUnicode { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsNoMangle { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsThrowOnUnmappableCharDisabled { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsThrowOnUnmappableCharEnabled { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.ModuleReference Module { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool SupportsLastError { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
    }

    [global::System.Flags]
    public enum ParameterAttributes : ushort
    {
        None = 0,
        In = 1,
        Out = 2,
        Lcid = 4,
        Retval = 8,
        Optional = 16,
        HasDefault = 4096,
        HasFieldMarshal = 8192,
        Unused = 53216,
    }

    public sealed class ParameterDefinition : Mono.Cecil.ParameterReference, Mono.Cecil.IConstantProvider, Mono.Cecil.ICustomAttributeProvider, Mono.Cecil.IMarshalInfoProvider, Mono.Cecil.IMetadataTokenProvider
    {
        public ParameterDefinition(Mono.Cecil.TypeReference parameterType) { }
        public ParameterDefinition(string name, Mono.Cecil.ParameterAttributes attributes, Mono.Cecil.TypeReference parameterType) { }
        public Mono.Cecil.ParameterAttributes Attributes { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public object Constant { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.CustomAttribute> CustomAttributes { get => throw new global::System.NotSupportedException(); }
        public bool HasConstant { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool HasCustomAttributes { get => throw new global::System.NotSupportedException(); }
        public bool HasDefault { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool HasFieldMarshal { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool HasMarshalInfo { get => throw new global::System.NotSupportedException(); }
        public bool IsIn { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsLcid { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsOptional { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsOut { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsReturnValue { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.MarshalInfo MarshalInfo { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.IMethodSignature Method { get => throw new global::System.NotSupportedException(); }
        public int Sequence { get => throw new global::System.NotSupportedException(); }
        public override Mono.Cecil.ParameterDefinition Resolve() => throw new global::System.NotSupportedException();
    }

    public abstract class ParameterReference : Mono.Cecil.IMetadataTokenProvider
    {
        protected Mono.Cecil.TypeReference parameter_type;
        internal ParameterReference() { }
        public int Index { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.MetadataToken MetadataToken { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public string Name { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.TypeReference ParameterType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public abstract Mono.Cecil.ParameterDefinition Resolve();
        public override string ToString() => throw new global::System.NotSupportedException();
    }

    public sealed class PinnedType : Mono.Cecil.TypeSpecification
    {
        public PinnedType(Mono.Cecil.TypeReference type) { }
        public override bool IsPinned { get => throw new global::System.NotSupportedException(); }
        public override bool IsValueType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
    }

    public sealed class PointerType : Mono.Cecil.TypeSpecification
    {
        public PointerType(Mono.Cecil.TypeReference type) { }
        public override string FullName { get => throw new global::System.NotSupportedException(); }
        public override bool IsPointer { get => throw new global::System.NotSupportedException(); }
        public override bool IsValueType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override string Name { get => throw new global::System.NotSupportedException(); }
    }

    [global::System.Flags]
    public enum PropertyAttributes : ushort
    {
        None = 0,
        SpecialName = 512,
        RTSpecialName = 1024,
        HasDefault = 4096,
        Unused = 59903,
    }

    public sealed class PropertyDefinition : Mono.Cecil.PropertyReference, Mono.Cecil.IConstantProvider, Mono.Cecil.ICustomAttributeProvider, Mono.Cecil.IMemberDefinition, Mono.Cecil.IMetadataTokenProvider
    {
        public PropertyDefinition(string name, Mono.Cecil.PropertyAttributes attributes, Mono.Cecil.TypeReference propertyType) { }
        public Mono.Cecil.PropertyAttributes Attributes { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public object Constant { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.CustomAttribute> CustomAttributes { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.TypeDefinition DeclaringType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override string FullName { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.MethodDefinition GetMethod { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool HasConstant { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool HasCustomAttributes { get => throw new global::System.NotSupportedException(); }
        public bool HasDefault { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool HasOtherMethods { get => throw new global::System.NotSupportedException(); }
        public bool HasParameters { get => throw new global::System.NotSupportedException(); }
        public bool HasThis { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override bool IsDefinition { get => throw new global::System.NotSupportedException(); }
        public bool IsRuntimeSpecialName { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsSpecialName { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.MethodDefinition> OtherMethods { get => throw new global::System.NotSupportedException(); }
        public override Mono.Collections.Generic.Collection<Mono.Cecil.ParameterDefinition> Parameters { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.MethodDefinition SetMethod { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override Mono.Cecil.PropertyDefinition Resolve() => throw new global::System.NotSupportedException();
    }

    public abstract class PropertyReference : Mono.Cecil.MemberReference
    {
        internal PropertyReference() { }
        public abstract Mono.Collections.Generic.Collection<Mono.Cecil.ParameterDefinition> Parameters { get; }
        public Mono.Cecil.TypeReference PropertyType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        protected override Mono.Cecil.IMemberDefinition ResolveDefinition() => throw new global::System.NotSupportedException();
        public abstract Mono.Cecil.PropertyDefinition Resolve();
    }

    public sealed class ReaderParameters
    {
        public ReaderParameters() { }
        public ReaderParameters(Mono.Cecil.ReadingMode readingMode) { }
        public bool ApplyWindowsRuntimeProjections { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.IAssemblyResolver AssemblyResolver { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool InMemory { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.IMetadataImporterProvider MetadataImporterProvider { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.IMetadataResolver MetadataResolver { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool ReadSymbols { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool ReadWrite { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.ReadingMode ReadingMode { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.IReflectionImporterProvider ReflectionImporterProvider { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.Cil.ISymbolReaderProvider SymbolReaderProvider { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public System.IO.Stream SymbolStream { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool ThrowIfSymbolsAreNotMatching { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
    }

    public enum ReadingMode : int
    {
        Immediate = 1,
        Deferred = 2,
    }

    public sealed class RequiredModifierType : Mono.Cecil.TypeSpecification, Mono.Cecil.IModifierType
    {
        public RequiredModifierType(Mono.Cecil.TypeReference modifierType, Mono.Cecil.TypeReference type) { }
        public override bool ContainsGenericParameter { get => throw new global::System.NotSupportedException(); }
        public override string FullName { get => throw new global::System.NotSupportedException(); }
        public override bool IsRequiredModifier { get => throw new global::System.NotSupportedException(); }
        public override bool IsValueType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.TypeReference ModifierType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override string Name { get => throw new global::System.NotSupportedException(); }
    }

    [global::System.Serializable]
    public sealed class ResolutionException : System.Exception
    {
        public ResolutionException(Mono.Cecil.MemberReference member) { }
        public ResolutionException(Mono.Cecil.MemberReference member, System.Exception innerException) { }
        public Mono.Cecil.MemberReference Member { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.IMetadataScope Scope { get => throw new global::System.NotSupportedException(); }
    }

    public abstract class Resource
    {
        internal Resource() { }
        public Mono.Cecil.ManifestResourceAttributes Attributes { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsPrivate { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsPublic { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public string Name { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public abstract Mono.Cecil.ResourceType ResourceType { get; }
    }

    public enum ResourceType : int
    {
        Linked = 0,
        Embedded = 1,
        AssemblyLinked = 2,
    }

    public sealed class SafeArrayMarshalInfo : Mono.Cecil.MarshalInfo
    {
        public SafeArrayMarshalInfo() : base(default(Mono.Cecil.NativeType)) { }
        public Mono.Cecil.VariantType ElementType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
    }

    public enum SecurityAction : ushort
    {
        Request = 1,
        Demand = 2,
        Assert = 3,
        Deny = 4,
        PermitOnly = 5,
        LinkDemand = 6,
        InheritDemand = 7,
        RequestMinimum = 8,
        RequestOptional = 9,
        RequestRefuse = 10,
        PreJitGrant = 11,
        PreJitDeny = 12,
        NonCasDemand = 13,
        NonCasLinkDemand = 14,
        NonCasInheritance = 15,
    }

    public sealed class SecurityAttribute : Mono.Cecil.ICustomAttribute
    {
        public SecurityAttribute(Mono.Cecil.TypeReference attributeType) { }
        public Mono.Cecil.TypeReference AttributeType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.CustomAttributeNamedArgument> Fields { get => throw new global::System.NotSupportedException(); }
        public bool HasFields { get => throw new global::System.NotSupportedException(); }
        public bool HasProperties { get => throw new global::System.NotSupportedException(); }
        Mono.Collections.Generic.Collection<Mono.Cecil.CustomAttributeArgument> Mono.Cecil.ICustomAttribute.ConstructorArguments { get => throw new global::System.NotSupportedException(); }
        bool Mono.Cecil.ICustomAttribute.HasConstructorArguments { get => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.CustomAttributeNamedArgument> Properties { get => throw new global::System.NotSupportedException(); }
    }

    public sealed class SecurityDeclaration
    {
        public SecurityDeclaration(Mono.Cecil.SecurityAction action) { }
        public SecurityDeclaration(Mono.Cecil.SecurityAction action, System.Byte[] blob) { }
        public Mono.Cecil.SecurityAction Action { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool HasSecurityAttributes { get => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.SecurityAttribute> SecurityAttributes { get => throw new global::System.NotSupportedException(); }
        public System.Byte[] GetBlob() => throw new global::System.NotSupportedException();
    }

    public sealed class SentinelType : Mono.Cecil.TypeSpecification
    {
        public SentinelType(Mono.Cecil.TypeReference type) { }
        public override bool IsSentinel { get => throw new global::System.NotSupportedException(); }
        public override bool IsValueType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
    }

    public enum TargetArchitecture : int
    {
        I386 = 332,
        AMD64 = 34404,
        IA64 = 512,
        ARM = 448,
        ARMv7 = 452,
        ARM64 = 43620,
    }

    public enum TargetRuntime : int
    {
        Net_1_0 = 0,
        Net_1_1 = 1,
        Net_2_0 = 2,
        Net_4_0 = 3,
    }

    public enum TokenType : uint
    {
        Module = 0,
        TypeRef = 16777216,
        TypeDef = 33554432,
        Field = 67108864,
        Method = 100663296,
        Param = 134217728,
        InterfaceImpl = 150994944,
        MemberRef = 167772160,
        CustomAttribute = 201326592,
        Permission = 234881024,
        Signature = 285212672,
        Event = 335544320,
        Property = 385875968,
        ModuleRef = 436207616,
        TypeSpec = 452984832,
        Assembly = 536870912,
        AssemblyRef = 587202560,
        File = 637534208,
        ExportedType = 654311424,
        ManifestResource = 671088640,
        GenericParam = 704643072,
        MethodSpec = 721420288,
        GenericParamConstraint = 738197504,
        Document = 805306368,
        MethodDebugInformation = 822083584,
        LocalScope = 838860800,
        LocalVariable = 855638016,
        LocalConstant = 872415232,
        ImportScope = 889192448,
        StateMachineMethod = 905969664,
        CustomDebugInformation = 922746880,
        String = 1879048192,
    }

    [global::System.Flags]
    public enum TypeAttributes : uint
    {
        VisibilityMask = 7,
        NotPublic = 0,
        Public = 1,
        NestedPublic = 2,
        NestedPrivate = 3,
        NestedFamily = 4,
        NestedAssembly = 5,
        NestedFamANDAssem = 6,
        NestedFamORAssem = 7,
        LayoutMask = 24,
        AutoLayout = 0,
        SequentialLayout = 8,
        ExplicitLayout = 16,
        ClassSemanticMask = 32,
        Class = 0,
        Interface = 32,
        Abstract = 128,
        Sealed = 256,
        SpecialName = 1024,
        Import = 4096,
        Serializable = 8192,
        WindowsRuntime = 16384,
        StringFormatMask = 196608,
        AnsiClass = 0,
        UnicodeClass = 65536,
        AutoClass = 131072,
        BeforeFieldInit = 1048576,
        RTSpecialName = 2048,
        HasSecurity = 262144,
        Forwarder = 2097152,
    }

    public sealed class TypeDefinition : Mono.Cecil.TypeReference, Mono.Cecil.Cil.ICustomDebugInformationProvider, Mono.Cecil.ICustomAttributeProvider, Mono.Cecil.IMemberDefinition, Mono.Cecil.IMetadataTokenProvider, Mono.Cecil.ISecurityDeclarationProvider
    {
        public TypeDefinition(string @namespace, string name, Mono.Cecil.TypeAttributes attributes) : base(default(string), default(string)) { }
        public TypeDefinition(string @namespace, string name, Mono.Cecil.TypeAttributes attributes, Mono.Cecil.TypeReference baseType) : base(default(string), default(string)) { }
        public Mono.Cecil.TypeAttributes Attributes { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.TypeReference BaseType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public int ClassSize { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.CustomAttribute> CustomAttributes { get => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.Cil.CustomDebugInformation> CustomDebugInformations { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.TypeDefinition DeclaringType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.EventDefinition> Events { get => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.FieldDefinition> Fields { get => throw new global::System.NotSupportedException(); }
        public override Mono.Collections.Generic.Collection<Mono.Cecil.GenericParameter> GenericParameters { get => throw new global::System.NotSupportedException(); }
        public bool HasCustomAttributes { get => throw new global::System.NotSupportedException(); }
        public bool HasCustomDebugInformations { get => throw new global::System.NotSupportedException(); }
        public bool HasEvents { get => throw new global::System.NotSupportedException(); }
        public bool HasFields { get => throw new global::System.NotSupportedException(); }
        public override bool HasGenericParameters { get => throw new global::System.NotSupportedException(); }
        public bool HasInterfaces { get => throw new global::System.NotSupportedException(); }
        public bool HasLayoutInfo { get => throw new global::System.NotSupportedException(); }
        public bool HasMethods { get => throw new global::System.NotSupportedException(); }
        public bool HasNestedTypes { get => throw new global::System.NotSupportedException(); }
        public bool HasProperties { get => throw new global::System.NotSupportedException(); }
        public bool HasSecurity { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool HasSecurityDeclarations { get => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.InterfaceImplementation> Interfaces { get => throw new global::System.NotSupportedException(); }
        public bool IsAbstract { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsAnsiClass { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsAutoClass { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsAutoLayout { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsBeforeFieldInit { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsClass { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override bool IsDefinition { get => throw new global::System.NotSupportedException(); }
        public bool IsEnum { get => throw new global::System.NotSupportedException(); }
        public bool IsExplicitLayout { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsImport { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsInterface { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsNestedAssembly { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsNestedFamily { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsNestedFamilyAndAssembly { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsNestedFamilyOrAssembly { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsNestedPrivate { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsNestedPublic { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsNotPublic { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override bool IsPrimitive { get => throw new global::System.NotSupportedException(); }
        public bool IsPublic { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsRuntimeSpecialName { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsSealed { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsSequentialLayout { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsSerializable { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsSpecialName { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsUnicodeClass { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override bool IsValueType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsWindowsRuntime { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override Mono.Cecil.MetadataType MetadataType { get => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.MethodDefinition> Methods { get => throw new global::System.NotSupportedException(); }
        public override string Name { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.TypeDefinition> NestedTypes { get => throw new global::System.NotSupportedException(); }
        public short PackingSize { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.PropertyDefinition> Properties { get => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.SecurityDeclaration> SecurityDeclarations { get => throw new global::System.NotSupportedException(); }
        protected override void ClearFullName() => throw new global::System.NotSupportedException();
        public override Mono.Cecil.TypeDefinition Resolve() => throw new global::System.NotSupportedException();
    }

    public class TypeReference : Mono.Cecil.MemberReference, Mono.Cecil.IGenericContext, Mono.Cecil.IGenericParameterProvider, Mono.Cecil.IMetadataTokenProvider
    {
        protected Mono.Collections.Generic.Collection<Mono.Cecil.GenericParameter> generic_parameters;
        protected TypeReference(string @namespace, string name) { }
        public TypeReference(string @namespace, string name, Mono.Cecil.ModuleDefinition module, Mono.Cecil.IMetadataScope scope) { }
        public TypeReference(string @namespace, string name, Mono.Cecil.ModuleDefinition module, Mono.Cecil.IMetadataScope scope, bool valueType) { }
        public override Mono.Cecil.TypeReference DeclaringType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override string FullName { get => throw new global::System.NotSupportedException(); }
        public virtual Mono.Collections.Generic.Collection<Mono.Cecil.GenericParameter> GenericParameters { get => throw new global::System.NotSupportedException(); }
        public virtual bool HasGenericParameters { get => throw new global::System.NotSupportedException(); }
        public virtual bool IsArray { get => throw new global::System.NotSupportedException(); }
        public virtual bool IsByReference { get => throw new global::System.NotSupportedException(); }
        public virtual bool IsFunctionPointer { get => throw new global::System.NotSupportedException(); }
        public virtual bool IsGenericInstance { get => throw new global::System.NotSupportedException(); }
        public virtual bool IsGenericParameter { get => throw new global::System.NotSupportedException(); }
        public bool IsNested { get => throw new global::System.NotSupportedException(); }
        public virtual bool IsOptionalModifier { get => throw new global::System.NotSupportedException(); }
        public virtual bool IsPinned { get => throw new global::System.NotSupportedException(); }
        public virtual bool IsPointer { get => throw new global::System.NotSupportedException(); }
        public virtual bool IsPrimitive { get => throw new global::System.NotSupportedException(); }
        public virtual bool IsRequiredModifier { get => throw new global::System.NotSupportedException(); }
        public virtual bool IsSentinel { get => throw new global::System.NotSupportedException(); }
        public virtual bool IsValueType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public virtual Mono.Cecil.MetadataType MetadataType { get => throw new global::System.NotSupportedException(); }
        public override Mono.Cecil.ModuleDefinition Module { get => throw new global::System.NotSupportedException(); }
        Mono.Cecil.IGenericParameterProvider Mono.Cecil.IGenericContext.Method { get => throw new global::System.NotSupportedException(); }
        Mono.Cecil.IGenericParameterProvider Mono.Cecil.IGenericContext.Type { get => throw new global::System.NotSupportedException(); }
        Mono.Cecil.GenericParameterType Mono.Cecil.IGenericParameterProvider.GenericParameterType { get => throw new global::System.NotSupportedException(); }
        public override string Name { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public virtual string Namespace { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public virtual Mono.Cecil.IMetadataScope Scope { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        protected virtual void ClearFullName() => throw new global::System.NotSupportedException();
        public virtual Mono.Cecil.TypeReference GetElementType() => throw new global::System.NotSupportedException();
        protected override Mono.Cecil.IMemberDefinition ResolveDefinition() => throw new global::System.NotSupportedException();
        public virtual Mono.Cecil.TypeDefinition Resolve() => throw new global::System.NotSupportedException();
    }

    public abstract class TypeSpecification : Mono.Cecil.TypeReference
    {
        internal TypeSpecification() : base(default(string), default(string)) { }
        public override bool ContainsGenericParameter { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.TypeReference ElementType { get => throw new global::System.NotSupportedException(); }
        public override string FullName { get => throw new global::System.NotSupportedException(); }
        public override Mono.Cecil.MetadataType MetadataType { get => throw new global::System.NotSupportedException(); }
        public override Mono.Cecil.ModuleDefinition Module { get => throw new global::System.NotSupportedException(); }
        public override string Name { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override string Namespace { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override Mono.Cecil.IMetadataScope Scope { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override Mono.Cecil.TypeReference GetElementType() => throw new global::System.NotSupportedException();
    }

    public abstract class TypeSystem
    {
        internal TypeSystem() { }
        public Mono.Cecil.TypeReference Boolean { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.TypeReference Byte { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.TypeReference Char { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.IMetadataScope CoreLibrary { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.IMetadataScope Corlib { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.TypeReference Double { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.TypeReference Int16 { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.TypeReference Int32 { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.TypeReference Int64 { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.TypeReference IntPtr { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.TypeReference Object { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.TypeReference SByte { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.TypeReference Single { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.TypeReference String { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.TypeReference TypedReference { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.TypeReference UInt16 { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.TypeReference UInt32 { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.TypeReference UInt64 { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.TypeReference UIntPtr { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.TypeReference Void { get => throw new global::System.NotSupportedException(); }
    }

    public enum VariantType : int
    {
        None = 0,
        I2 = 2,
        I4 = 3,
        R4 = 4,
        R8 = 5,
        CY = 6,
        Date = 7,
        BStr = 8,
        Dispatch = 9,
        Error = 10,
        Bool = 11,
        Variant = 12,
        Unknown = 13,
        Decimal = 14,
        I1 = 16,
        UI1 = 17,
        UI2 = 18,
        UI4 = 19,
        I8 = 20,
        UI8 = 21,
        Int = 22,
        UInt = 23,
    }

    public sealed class WriterParameters
    {
        public WriterParameters() { }
        public bool DeterministicMvid { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool HasStrongNameKey { get => throw new global::System.NotSupportedException(); }
        public System.Byte[] StrongNameKeyBlob { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public string StrongNameKeyContainer { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public System.Reflection.StrongNameKeyPair StrongNameKeyPair { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public System.IO.Stream SymbolStream { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.Cil.ISymbolWriterProvider SymbolWriterProvider { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public System.Nullable<System.UInt32> Timestamp { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool WriteSymbols { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
    }

}

namespace Mono.Cecil.Cil
{
    public sealed class AsyncMethodBodyDebugInformation : Mono.Cecil.Cil.CustomDebugInformation
    {
        public static System.Guid KindIdentifier;
        public AsyncMethodBodyDebugInformation() { }
        public AsyncMethodBodyDebugInformation(Mono.Cecil.Cil.Instruction catchHandler) { }
        public Mono.Cecil.Cil.InstructionOffset CatchHandler { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override Mono.Cecil.Cil.CustomDebugInformationKind Kind { get => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.MethodDefinition> ResumeMethods { get => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.Cil.InstructionOffset> Resumes { get => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.Cil.InstructionOffset> Yields { get => throw new global::System.NotSupportedException(); }
    }

    public sealed class BinaryCustomDebugInformation : Mono.Cecil.Cil.CustomDebugInformation
    {
        public BinaryCustomDebugInformation(System.Guid identifier, System.Byte[] data) { }
        public System.Byte[] Data { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override Mono.Cecil.Cil.CustomDebugInformationKind Kind { get => throw new global::System.NotSupportedException(); }
    }

    public enum Code : int
    {
        Nop = 0,
        Break = 1,
        Ldarg_0 = 2,
        Ldarg_1 = 3,
        Ldarg_2 = 4,
        Ldarg_3 = 5,
        Ldloc_0 = 6,
        Ldloc_1 = 7,
        Ldloc_2 = 8,
        Ldloc_3 = 9,
        Stloc_0 = 10,
        Stloc_1 = 11,
        Stloc_2 = 12,
        Stloc_3 = 13,
        Ldarg_S = 14,
        Ldarga_S = 15,
        Starg_S = 16,
        Ldloc_S = 17,
        Ldloca_S = 18,
        Stloc_S = 19,
        Ldnull = 20,
        Ldc_I4_M1 = 21,
        Ldc_I4_0 = 22,
        Ldc_I4_1 = 23,
        Ldc_I4_2 = 24,
        Ldc_I4_3 = 25,
        Ldc_I4_4 = 26,
        Ldc_I4_5 = 27,
        Ldc_I4_6 = 28,
        Ldc_I4_7 = 29,
        Ldc_I4_8 = 30,
        Ldc_I4_S = 31,
        Ldc_I4 = 32,
        Ldc_I8 = 33,
        Ldc_R4 = 34,
        Ldc_R8 = 35,
        Dup = 36,
        Pop = 37,
        Jmp = 38,
        Call = 39,
        Calli = 40,
        Ret = 41,
        Br_S = 42,
        Brfalse_S = 43,
        Brtrue_S = 44,
        Beq_S = 45,
        Bge_S = 46,
        Bgt_S = 47,
        Ble_S = 48,
        Blt_S = 49,
        Bne_Un_S = 50,
        Bge_Un_S = 51,
        Bgt_Un_S = 52,
        Ble_Un_S = 53,
        Blt_Un_S = 54,
        Br = 55,
        Brfalse = 56,
        Brtrue = 57,
        Beq = 58,
        Bge = 59,
        Bgt = 60,
        Ble = 61,
        Blt = 62,
        Bne_Un = 63,
        Bge_Un = 64,
        Bgt_Un = 65,
        Ble_Un = 66,
        Blt_Un = 67,
        Switch = 68,
        Ldind_I1 = 69,
        Ldind_U1 = 70,
        Ldind_I2 = 71,
        Ldind_U2 = 72,
        Ldind_I4 = 73,
        Ldind_U4 = 74,
        Ldind_I8 = 75,
        Ldind_I = 76,
        Ldind_R4 = 77,
        Ldind_R8 = 78,
        Ldind_Ref = 79,
        Stind_Ref = 80,
        Stind_I1 = 81,
        Stind_I2 = 82,
        Stind_I4 = 83,
        Stind_I8 = 84,
        Stind_R4 = 85,
        Stind_R8 = 86,
        Add = 87,
        Sub = 88,
        Mul = 89,
        Div = 90,
        Div_Un = 91,
        Rem = 92,
        Rem_Un = 93,
        And = 94,
        Or = 95,
        Xor = 96,
        Shl = 97,
        Shr = 98,
        Shr_Un = 99,
        Neg = 100,
        Not = 101,
        Conv_I1 = 102,
        Conv_I2 = 103,
        Conv_I4 = 104,
        Conv_I8 = 105,
        Conv_R4 = 106,
        Conv_R8 = 107,
        Conv_U4 = 108,
        Conv_U8 = 109,
        Callvirt = 110,
        Cpobj = 111,
        Ldobj = 112,
        Ldstr = 113,
        Newobj = 114,
        Castclass = 115,
        Isinst = 116,
        Conv_R_Un = 117,
        Unbox = 118,
        Throw = 119,
        Ldfld = 120,
        Ldflda = 121,
        Stfld = 122,
        Ldsfld = 123,
        Ldsflda = 124,
        Stsfld = 125,
        Stobj = 126,
        Conv_Ovf_I1_Un = 127,
        Conv_Ovf_I2_Un = 128,
        Conv_Ovf_I4_Un = 129,
        Conv_Ovf_I8_Un = 130,
        Conv_Ovf_U1_Un = 131,
        Conv_Ovf_U2_Un = 132,
        Conv_Ovf_U4_Un = 133,
        Conv_Ovf_U8_Un = 134,
        Conv_Ovf_I_Un = 135,
        Conv_Ovf_U_Un = 136,
        Box = 137,
        Newarr = 138,
        Ldlen = 139,
        Ldelema = 140,
        Ldelem_I1 = 141,
        Ldelem_U1 = 142,
        Ldelem_I2 = 143,
        Ldelem_U2 = 144,
        Ldelem_I4 = 145,
        Ldelem_U4 = 146,
        Ldelem_I8 = 147,
        Ldelem_I = 148,
        Ldelem_R4 = 149,
        Ldelem_R8 = 150,
        Ldelem_Ref = 151,
        Stelem_I = 152,
        Stelem_I1 = 153,
        Stelem_I2 = 154,
        Stelem_I4 = 155,
        Stelem_I8 = 156,
        Stelem_R4 = 157,
        Stelem_R8 = 158,
        Stelem_Ref = 159,
        Ldelem_Any = 160,
        Stelem_Any = 161,
        Unbox_Any = 162,
        Conv_Ovf_I1 = 163,
        Conv_Ovf_U1 = 164,
        Conv_Ovf_I2 = 165,
        Conv_Ovf_U2 = 166,
        Conv_Ovf_I4 = 167,
        Conv_Ovf_U4 = 168,
        Conv_Ovf_I8 = 169,
        Conv_Ovf_U8 = 170,
        Refanyval = 171,
        Ckfinite = 172,
        Mkrefany = 173,
        Ldtoken = 174,
        Conv_U2 = 175,
        Conv_U1 = 176,
        Conv_I = 177,
        Conv_Ovf_I = 178,
        Conv_Ovf_U = 179,
        Add_Ovf = 180,
        Add_Ovf_Un = 181,
        Mul_Ovf = 182,
        Mul_Ovf_Un = 183,
        Sub_Ovf = 184,
        Sub_Ovf_Un = 185,
        Endfinally = 186,
        Leave = 187,
        Leave_S = 188,
        Stind_I = 189,
        Conv_U = 190,
        Arglist = 191,
        Ceq = 192,
        Cgt = 193,
        Cgt_Un = 194,
        Clt = 195,
        Clt_Un = 196,
        Ldftn = 197,
        Ldvirtftn = 198,
        Ldarg = 199,
        Ldarga = 200,
        Starg = 201,
        Ldloc = 202,
        Ldloca = 203,
        Stloc = 204,
        Localloc = 205,
        Endfilter = 206,
        Unaligned = 207,
        Volatile = 208,
        Tail = 209,
        Initobj = 210,
        Constrained = 211,
        Cpblk = 212,
        Initblk = 213,
        No = 214,
        Rethrow = 215,
        Sizeof = 216,
        Refanytype = 217,
        Readonly = 218,
    }

    public sealed class ConstantDebugInformation : Mono.Cecil.Cil.DebugInformation
    {
        public ConstantDebugInformation(string name, Mono.Cecil.TypeReference constant_type, object value) { }
        public Mono.Cecil.TypeReference ConstantType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public string Name { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public object Value { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
    }

    public abstract class CustomDebugInformation : Mono.Cecil.Cil.DebugInformation
    {
        internal CustomDebugInformation() { }
        public System.Guid Identifier { get => throw new global::System.NotSupportedException(); }
        public abstract Mono.Cecil.Cil.CustomDebugInformationKind Kind { get; }
    }

    public enum CustomDebugInformationKind : int
    {
        Binary = 0,
        StateMachineScope = 1,
        DynamicVariable = 2,
        DefaultNamespace = 3,
        AsyncMethodBody = 4,
        EmbeddedSource = 5,
        SourceLink = 6,
    }

    public abstract class DebugInformation : Mono.Cecil.Cil.ICustomDebugInformationProvider, Mono.Cecil.IMetadataTokenProvider
    {
        internal DebugInformation() { }
        public Mono.Collections.Generic.Collection<Mono.Cecil.Cil.CustomDebugInformation> CustomDebugInformations { get => throw new global::System.NotSupportedException(); }
        public bool HasCustomDebugInformations { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.MetadataToken MetadataToken { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
    }

    public class DefaultSymbolReaderProvider : Mono.Cecil.Cil.ISymbolReaderProvider
    {
        public DefaultSymbolReaderProvider() { }
        public DefaultSymbolReaderProvider(bool throwIfNoSymbol) { }
        public Mono.Cecil.Cil.ISymbolReader GetSymbolReader(Mono.Cecil.ModuleDefinition module, System.IO.Stream symbolStream) => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.ISymbolReader GetSymbolReader(Mono.Cecil.ModuleDefinition module, string fileName) => throw new global::System.NotSupportedException();
    }

    public class DefaultSymbolWriterProvider : Mono.Cecil.Cil.ISymbolWriterProvider
    {
        public DefaultSymbolWriterProvider() { }
        public Mono.Cecil.Cil.ISymbolWriter GetSymbolWriter(Mono.Cecil.ModuleDefinition module, System.IO.Stream symbolStream) => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.ISymbolWriter GetSymbolWriter(Mono.Cecil.ModuleDefinition module, string fileName) => throw new global::System.NotSupportedException();
    }

    public sealed class Document : Mono.Cecil.Cil.DebugInformation
    {
        public Document(string url) { }
        public System.Byte[] EmbeddedSource { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public System.Byte[] Hash { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.Cil.DocumentHashAlgorithm HashAlgorithm { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public System.Guid HashAlgorithmGuid { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.Cil.DocumentLanguage Language { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public System.Guid LanguageGuid { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.Cil.DocumentLanguageVendor LanguageVendor { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public System.Guid LanguageVendorGuid { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.Cil.DocumentType Type { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public System.Guid TypeGuid { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public string Url { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
    }

    public enum DocumentHashAlgorithm : int
    {
        None = 0,
        MD5 = 1,
        SHA1 = 2,
        SHA256 = 3,
    }

    public enum DocumentLanguage : int
    {
        Other = 0,
        C = 1,
        Cpp = 2,
        CSharp = 3,
        Basic = 4,
        Java = 5,
        Cobol = 6,
        Pascal = 7,
        Cil = 8,
        JScript = 9,
        Smc = 10,
        MCpp = 11,
        FSharp = 12,
    }

    public enum DocumentLanguageVendor : int
    {
        Other = 0,
        Microsoft = 1,
    }

    public enum DocumentType : int
    {
        Other = 0,
        Text = 1,
    }

    public sealed class EmbeddedPortablePdbReader : Mono.Cecil.Cil.ISymbolReader, System.IDisposable
    {
        internal EmbeddedPortablePdbReader() { }
        public void Dispose() => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.ISymbolWriterProvider GetWriterProvider() => throw new global::System.NotSupportedException();
        public bool ProcessDebugHeader(Mono.Cecil.Cil.ImageDebugHeader header) => throw new global::System.NotSupportedException();
        public Mono.Collections.Generic.Collection<Mono.Cecil.Cil.CustomDebugInformation> Read(Mono.Cecil.Cil.ICustomDebugInformationProvider provider) => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.MethodDebugInformation Read(Mono.Cecil.MethodDefinition method) => throw new global::System.NotSupportedException();
    }

    public sealed class EmbeddedPortablePdbReaderProvider : Mono.Cecil.Cil.ISymbolReaderProvider
    {
        public EmbeddedPortablePdbReaderProvider() { }
        public Mono.Cecil.Cil.ISymbolReader GetSymbolReader(Mono.Cecil.ModuleDefinition module, System.IO.Stream symbolStream) => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.ISymbolReader GetSymbolReader(Mono.Cecil.ModuleDefinition module, string fileName) => throw new global::System.NotSupportedException();
    }

    public sealed class EmbeddedPortablePdbWriter : Mono.Cecil.Cil.ISymbolWriter, System.IDisposable
    {
        internal EmbeddedPortablePdbWriter() { }
        public void Dispose() => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.ImageDebugHeader GetDebugHeader() => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.ISymbolReaderProvider GetReaderProvider() => throw new global::System.NotSupportedException();
        public void Write() => throw new global::System.NotSupportedException();
        public void Write(Mono.Cecil.Cil.ICustomDebugInformationProvider provider) => throw new global::System.NotSupportedException();
        public void Write(Mono.Cecil.Cil.MethodDebugInformation info) => throw new global::System.NotSupportedException();
    }

    public sealed class EmbeddedPortablePdbWriterProvider : Mono.Cecil.Cil.ISymbolWriterProvider
    {
        public EmbeddedPortablePdbWriterProvider() { }
        public Mono.Cecil.Cil.ISymbolWriter GetSymbolWriter(Mono.Cecil.ModuleDefinition module, System.IO.Stream symbolStream) => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.ISymbolWriter GetSymbolWriter(Mono.Cecil.ModuleDefinition module, string fileName) => throw new global::System.NotSupportedException();
    }

    public sealed class EmbeddedSourceDebugInformation : Mono.Cecil.Cil.CustomDebugInformation
    {
        public static System.Guid KindIdentifier;
        public EmbeddedSourceDebugInformation(System.Byte[] content, bool compress) { }
        public bool Compress { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public System.Byte[] Content { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override Mono.Cecil.Cil.CustomDebugInformationKind Kind { get => throw new global::System.NotSupportedException(); }
    }

    public sealed class ExceptionHandler
    {
        public ExceptionHandler(Mono.Cecil.Cil.ExceptionHandlerType handlerType) { }
        public Mono.Cecil.TypeReference CatchType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.Cil.Instruction FilterStart { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.Cil.Instruction HandlerEnd { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.Cil.Instruction HandlerStart { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.Cil.ExceptionHandlerType HandlerType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.Cil.Instruction TryEnd { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.Cil.Instruction TryStart { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
    }

    public enum ExceptionHandlerType : int
    {
        Catch = 0,
        Filter = 1,
        Finally = 2,
        Fault = 4,
    }

    public enum FlowControl : int
    {
        Branch = 0,
        Break = 1,
        Call = 2,
        Cond_Branch = 3,
        Meta = 4,
        Next = 5,
        Phi = 6,
        Return = 7,
        Throw = 8,
    }

    public interface ICustomDebugInformationProvider : Mono.Cecil.IMetadataTokenProvider
    {
        Mono.Collections.Generic.Collection<Mono.Cecil.Cil.CustomDebugInformation> CustomDebugInformations { get; }
        bool HasCustomDebugInformations { get; }
    }

    public sealed class ILProcessor
    {
        internal ILProcessor() { }
        public Mono.Cecil.Cil.MethodBody Body { get => throw new global::System.NotSupportedException(); }
        public void Append(Mono.Cecil.Cil.Instruction instruction) => throw new global::System.NotSupportedException();
        public void Clear() => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.Instruction Create(Mono.Cecil.Cil.OpCode opcode) => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.Instruction Create(Mono.Cecil.Cil.OpCode opcode, Mono.Cecil.CallSite site) => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.Instruction Create(Mono.Cecil.Cil.OpCode opcode, Mono.Cecil.Cil.Instruction target) => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.Instruction Create(Mono.Cecil.Cil.OpCode opcode, Mono.Cecil.Cil.Instruction[] targets) => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.Instruction Create(Mono.Cecil.Cil.OpCode opcode, Mono.Cecil.Cil.VariableDefinition variable) => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.Instruction Create(Mono.Cecil.Cil.OpCode opcode, Mono.Cecil.FieldReference field) => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.Instruction Create(Mono.Cecil.Cil.OpCode opcode, Mono.Cecil.MethodReference method) => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.Instruction Create(Mono.Cecil.Cil.OpCode opcode, Mono.Cecil.ParameterDefinition parameter) => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.Instruction Create(Mono.Cecil.Cil.OpCode opcode, Mono.Cecil.TypeReference type) => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.Instruction Create(Mono.Cecil.Cil.OpCode opcode, byte value) => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.Instruction Create(Mono.Cecil.Cil.OpCode opcode, double value) => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.Instruction Create(Mono.Cecil.Cil.OpCode opcode, int value) => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.Instruction Create(Mono.Cecil.Cil.OpCode opcode, long value) => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.Instruction Create(Mono.Cecil.Cil.OpCode opcode, sbyte value) => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.Instruction Create(Mono.Cecil.Cil.OpCode opcode, float value) => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.Instruction Create(Mono.Cecil.Cil.OpCode opcode, string value) => throw new global::System.NotSupportedException();
        public void Emit(Mono.Cecil.Cil.OpCode opcode) => throw new global::System.NotSupportedException();
        public void Emit(Mono.Cecil.Cil.OpCode opcode, Mono.Cecil.CallSite site) => throw new global::System.NotSupportedException();
        public void Emit(Mono.Cecil.Cil.OpCode opcode, Mono.Cecil.Cil.Instruction target) => throw new global::System.NotSupportedException();
        public void Emit(Mono.Cecil.Cil.OpCode opcode, Mono.Cecil.Cil.Instruction[] targets) => throw new global::System.NotSupportedException();
        public void Emit(Mono.Cecil.Cil.OpCode opcode, Mono.Cecil.Cil.VariableDefinition variable) => throw new global::System.NotSupportedException();
        public void Emit(Mono.Cecil.Cil.OpCode opcode, Mono.Cecil.FieldReference field) => throw new global::System.NotSupportedException();
        public void Emit(Mono.Cecil.Cil.OpCode opcode, Mono.Cecil.MethodReference method) => throw new global::System.NotSupportedException();
        public void Emit(Mono.Cecil.Cil.OpCode opcode, Mono.Cecil.ParameterDefinition parameter) => throw new global::System.NotSupportedException();
        public void Emit(Mono.Cecil.Cil.OpCode opcode, Mono.Cecil.TypeReference type) => throw new global::System.NotSupportedException();
        public void Emit(Mono.Cecil.Cil.OpCode opcode, byte value) => throw new global::System.NotSupportedException();
        public void Emit(Mono.Cecil.Cil.OpCode opcode, double value) => throw new global::System.NotSupportedException();
        public void Emit(Mono.Cecil.Cil.OpCode opcode, int value) => throw new global::System.NotSupportedException();
        public void Emit(Mono.Cecil.Cil.OpCode opcode, long value) => throw new global::System.NotSupportedException();
        public void Emit(Mono.Cecil.Cil.OpCode opcode, sbyte value) => throw new global::System.NotSupportedException();
        public void Emit(Mono.Cecil.Cil.OpCode opcode, float value) => throw new global::System.NotSupportedException();
        public void Emit(Mono.Cecil.Cil.OpCode opcode, string value) => throw new global::System.NotSupportedException();
        public void InsertAfter(Mono.Cecil.Cil.Instruction target, Mono.Cecil.Cil.Instruction instruction) => throw new global::System.NotSupportedException();
        public void InsertAfter(int index, Mono.Cecil.Cil.Instruction instruction) => throw new global::System.NotSupportedException();
        public void InsertBefore(Mono.Cecil.Cil.Instruction target, Mono.Cecil.Cil.Instruction instruction) => throw new global::System.NotSupportedException();
        public void RemoveAt(int index) => throw new global::System.NotSupportedException();
        public void Remove(Mono.Cecil.Cil.Instruction instruction) => throw new global::System.NotSupportedException();
        public void Replace(Mono.Cecil.Cil.Instruction target, Mono.Cecil.Cil.Instruction instruction) => throw new global::System.NotSupportedException();
        public void Replace(int index, Mono.Cecil.Cil.Instruction instruction) => throw new global::System.NotSupportedException();
    }

    public interface ISymbolReader : System.IDisposable
    {
        Mono.Cecil.Cil.ISymbolWriterProvider GetWriterProvider();
        bool ProcessDebugHeader(Mono.Cecil.Cil.ImageDebugHeader header);
        Mono.Collections.Generic.Collection<Mono.Cecil.Cil.CustomDebugInformation> Read(Mono.Cecil.Cil.ICustomDebugInformationProvider provider);
        Mono.Cecil.Cil.MethodDebugInformation Read(Mono.Cecil.MethodDefinition method);
    }

    public interface ISymbolReaderProvider
    {
        Mono.Cecil.Cil.ISymbolReader GetSymbolReader(Mono.Cecil.ModuleDefinition module, System.IO.Stream symbolStream);
        Mono.Cecil.Cil.ISymbolReader GetSymbolReader(Mono.Cecil.ModuleDefinition module, string fileName);
    }

    public interface ISymbolWriter : System.IDisposable
    {
        Mono.Cecil.Cil.ImageDebugHeader GetDebugHeader();
        Mono.Cecil.Cil.ISymbolReaderProvider GetReaderProvider();
        void Write();
        void Write(Mono.Cecil.Cil.ICustomDebugInformationProvider provider);
        void Write(Mono.Cecil.Cil.MethodDebugInformation info);
    }

    public interface ISymbolWriterProvider
    {
        Mono.Cecil.Cil.ISymbolWriter GetSymbolWriter(Mono.Cecil.ModuleDefinition module, System.IO.Stream symbolStream);
        Mono.Cecil.Cil.ISymbolWriter GetSymbolWriter(Mono.Cecil.ModuleDefinition module, string fileName);
    }

    public struct ImageDebugDirectory
    {
        public const int Size = (int)28;
        public int AddressOfRawData;
        public int Characteristics;
        public short MajorVersion;
        public short MinorVersion;
        public int PointerToRawData;
        public int SizeOfData;
        public int TimeDateStamp;
        public Mono.Cecil.Cil.ImageDebugType Type;
    }

    public sealed class ImageDebugHeader
    {
        public ImageDebugHeader() { }
        public ImageDebugHeader(Mono.Cecil.Cil.ImageDebugHeaderEntry entry) { }
        public ImageDebugHeader(Mono.Cecil.Cil.ImageDebugHeaderEntry[] entries) { }
        public Mono.Cecil.Cil.ImageDebugHeaderEntry[] Entries { get => throw new global::System.NotSupportedException(); }
        public bool HasEntries { get => throw new global::System.NotSupportedException(); }
    }

    public sealed class ImageDebugHeaderEntry
    {
        public ImageDebugHeaderEntry(Mono.Cecil.Cil.ImageDebugDirectory directory, System.Byte[] data) { }
        public System.Byte[] Data { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.Cil.ImageDebugDirectory Directory { get => throw new global::System.NotSupportedException(); }
    }

    public enum ImageDebugType : int
    {
        CodeView = 2,
        Deterministic = 16,
        EmbeddedPortablePdb = 17,
        PdbChecksum = 19,
    }

    public sealed class ImportDebugInformation : Mono.Cecil.Cil.DebugInformation
    {
        public ImportDebugInformation() { }
        public bool HasTargets { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.Cil.ImportDebugInformation Parent { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.Cil.ImportTarget> Targets { get => throw new global::System.NotSupportedException(); }
    }

    public sealed class ImportTarget
    {
        public ImportTarget(Mono.Cecil.Cil.ImportTargetKind kind) { }
        public string Alias { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.AssemblyNameReference AssemblyReference { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.Cil.ImportTargetKind Kind { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public string Namespace { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.TypeReference Type { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
    }

    public enum ImportTargetKind : byte
    {
        ImportNamespace = 1,
        ImportNamespaceInAssembly = 2,
        ImportType = 3,
        ImportXmlNamespaceWithAlias = 4,
        ImportAlias = 5,
        DefineAssemblyAlias = 6,
        DefineNamespaceAlias = 7,
        DefineNamespaceInAssemblyAlias = 8,
        DefineTypeAlias = 9,
    }

    public sealed class Instruction
    {
        internal Instruction() { }
        public Mono.Cecil.Cil.Instruction Next { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public int Offset { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.Cil.OpCode OpCode { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public object Operand { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.Cil.Instruction Previous { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public static Mono.Cecil.Cil.Instruction Create(Mono.Cecil.Cil.OpCode opcode) => throw new global::System.NotSupportedException();
        public static Mono.Cecil.Cil.Instruction Create(Mono.Cecil.Cil.OpCode opcode, Mono.Cecil.CallSite site) => throw new global::System.NotSupportedException();
        public static Mono.Cecil.Cil.Instruction Create(Mono.Cecil.Cil.OpCode opcode, Mono.Cecil.Cil.Instruction target) => throw new global::System.NotSupportedException();
        public static Mono.Cecil.Cil.Instruction Create(Mono.Cecil.Cil.OpCode opcode, Mono.Cecil.Cil.Instruction[] targets) => throw new global::System.NotSupportedException();
        public static Mono.Cecil.Cil.Instruction Create(Mono.Cecil.Cil.OpCode opcode, Mono.Cecil.Cil.VariableDefinition variable) => throw new global::System.NotSupportedException();
        public static Mono.Cecil.Cil.Instruction Create(Mono.Cecil.Cil.OpCode opcode, Mono.Cecil.FieldReference field) => throw new global::System.NotSupportedException();
        public static Mono.Cecil.Cil.Instruction Create(Mono.Cecil.Cil.OpCode opcode, Mono.Cecil.MethodReference method) => throw new global::System.NotSupportedException();
        public static Mono.Cecil.Cil.Instruction Create(Mono.Cecil.Cil.OpCode opcode, Mono.Cecil.ParameterDefinition parameter) => throw new global::System.NotSupportedException();
        public static Mono.Cecil.Cil.Instruction Create(Mono.Cecil.Cil.OpCode opcode, Mono.Cecil.TypeReference type) => throw new global::System.NotSupportedException();
        public static Mono.Cecil.Cil.Instruction Create(Mono.Cecil.Cil.OpCode opcode, byte value) => throw new global::System.NotSupportedException();
        public static Mono.Cecil.Cil.Instruction Create(Mono.Cecil.Cil.OpCode opcode, double value) => throw new global::System.NotSupportedException();
        public static Mono.Cecil.Cil.Instruction Create(Mono.Cecil.Cil.OpCode opcode, int value) => throw new global::System.NotSupportedException();
        public static Mono.Cecil.Cil.Instruction Create(Mono.Cecil.Cil.OpCode opcode, long value) => throw new global::System.NotSupportedException();
        public static Mono.Cecil.Cil.Instruction Create(Mono.Cecil.Cil.OpCode opcode, sbyte value) => throw new global::System.NotSupportedException();
        public static Mono.Cecil.Cil.Instruction Create(Mono.Cecil.Cil.OpCode opcode, float value) => throw new global::System.NotSupportedException();
        public static Mono.Cecil.Cil.Instruction Create(Mono.Cecil.Cil.OpCode opcode, string value) => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.Instruction GetPrototype() => throw new global::System.NotSupportedException();
        public int GetSize() => throw new global::System.NotSupportedException();
        public override string ToString() => throw new global::System.NotSupportedException();
    }

    public struct InstructionOffset
    {
        public InstructionOffset(Mono.Cecil.Cil.Instruction instruction) { this = default; }
        public InstructionOffset(int offset) { this = default; }
        public bool IsEndOfMethod { get => throw new global::System.NotSupportedException(); }
        public int Offset { get => throw new global::System.NotSupportedException(); }
    }

    public sealed class MethodBody
    {
        public MethodBody(Mono.Cecil.MethodDefinition method) { }
        public int CodeSize { get => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.Cil.ExceptionHandler> ExceptionHandlers { get => throw new global::System.NotSupportedException(); }
        public bool HasExceptionHandlers { get => throw new global::System.NotSupportedException(); }
        public bool HasVariables { get => throw new global::System.NotSupportedException(); }
        public bool InitLocals { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.Cil.Instruction> Instructions { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.MetadataToken LocalVarToken { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public int MaxStackSize { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.MethodDefinition Method { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.ParameterDefinition ThisParameter { get => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.Cil.VariableDefinition> Variables { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.Cil.ILProcessor GetILProcessor() => throw new global::System.NotSupportedException();
    }

    public sealed class MethodDebugInformation : Mono.Cecil.Cil.DebugInformation
    {
        internal MethodDebugInformation() { }
        public bool HasSequencePoints { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.MethodDefinition Method { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.Cil.ScopeDebugInformation Scope { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.Cil.SequencePoint> SequencePoints { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.MethodDefinition StateMachineKickOffMethod { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public System.Collections.Generic.IEnumerable<Mono.Cecil.Cil.ScopeDebugInformation> GetScopes() => throw new global::System.NotSupportedException();
        public System.Collections.Generic.IDictionary<Mono.Cecil.Cil.Instruction, Mono.Cecil.Cil.SequencePoint> GetSequencePointMapping() => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.SequencePoint GetSequencePoint(Mono.Cecil.Cil.Instruction instruction) => throw new global::System.NotSupportedException();
        public bool TryGetName(Mono.Cecil.Cil.VariableDefinition variable, out string name) => throw new global::System.NotSupportedException();
    }

    public struct OpCode : System.IEquatable<Mono.Cecil.Cil.OpCode>
    {
        public Mono.Cecil.Cil.Code Code { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.Cil.FlowControl FlowControl { get => throw new global::System.NotSupportedException(); }
        public string Name { get => throw new global::System.NotSupportedException(); }
        public byte Op1 { get => throw new global::System.NotSupportedException(); }
        public byte Op2 { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.Cil.OpCodeType OpCodeType { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.Cil.OperandType OperandType { get => throw new global::System.NotSupportedException(); }
        public int Size { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.Cil.StackBehaviour StackBehaviourPop { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.Cil.StackBehaviour StackBehaviourPush { get => throw new global::System.NotSupportedException(); }
        public short Value { get => throw new global::System.NotSupportedException(); }
        public bool Equals(Mono.Cecil.Cil.OpCode opcode) => throw new global::System.NotSupportedException();
        public override bool Equals(object obj) => throw new global::System.NotSupportedException();
        public override int GetHashCode() => throw new global::System.NotSupportedException();
        public override string ToString() => throw new global::System.NotSupportedException();
        public static bool operator ==(Mono.Cecil.Cil.OpCode one, Mono.Cecil.Cil.OpCode other) => throw new global::System.NotSupportedException();
        public static bool operator !=(Mono.Cecil.Cil.OpCode one, Mono.Cecil.Cil.OpCode other) => throw new global::System.NotSupportedException();
    }

    public enum OpCodeType : int
    {
        Annotation = 0,
        Macro = 1,
        Nternal = 2,
        Objmodel = 3,
        Prefix = 4,
        Primitive = 5,
    }

    public static class OpCodes
    {
        public static readonly Mono.Cecil.Cil.OpCode Add;
        public static readonly Mono.Cecil.Cil.OpCode Add_Ovf;
        public static readonly Mono.Cecil.Cil.OpCode Add_Ovf_Un;
        public static readonly Mono.Cecil.Cil.OpCode And;
        public static readonly Mono.Cecil.Cil.OpCode Arglist;
        public static readonly Mono.Cecil.Cil.OpCode Beq;
        public static readonly Mono.Cecil.Cil.OpCode Beq_S;
        public static readonly Mono.Cecil.Cil.OpCode Bge;
        public static readonly Mono.Cecil.Cil.OpCode Bge_S;
        public static readonly Mono.Cecil.Cil.OpCode Bge_Un;
        public static readonly Mono.Cecil.Cil.OpCode Bge_Un_S;
        public static readonly Mono.Cecil.Cil.OpCode Bgt;
        public static readonly Mono.Cecil.Cil.OpCode Bgt_S;
        public static readonly Mono.Cecil.Cil.OpCode Bgt_Un;
        public static readonly Mono.Cecil.Cil.OpCode Bgt_Un_S;
        public static readonly Mono.Cecil.Cil.OpCode Ble;
        public static readonly Mono.Cecil.Cil.OpCode Ble_S;
        public static readonly Mono.Cecil.Cil.OpCode Ble_Un;
        public static readonly Mono.Cecil.Cil.OpCode Ble_Un_S;
        public static readonly Mono.Cecil.Cil.OpCode Blt;
        public static readonly Mono.Cecil.Cil.OpCode Blt_S;
        public static readonly Mono.Cecil.Cil.OpCode Blt_Un;
        public static readonly Mono.Cecil.Cil.OpCode Blt_Un_S;
        public static readonly Mono.Cecil.Cil.OpCode Bne_Un;
        public static readonly Mono.Cecil.Cil.OpCode Bne_Un_S;
        public static readonly Mono.Cecil.Cil.OpCode Box;
        public static readonly Mono.Cecil.Cil.OpCode Br;
        public static readonly Mono.Cecil.Cil.OpCode Br_S;
        public static readonly Mono.Cecil.Cil.OpCode Break;
        public static readonly Mono.Cecil.Cil.OpCode Brfalse;
        public static readonly Mono.Cecil.Cil.OpCode Brfalse_S;
        public static readonly Mono.Cecil.Cil.OpCode Brtrue;
        public static readonly Mono.Cecil.Cil.OpCode Brtrue_S;
        public static readonly Mono.Cecil.Cil.OpCode Call;
        public static readonly Mono.Cecil.Cil.OpCode Calli;
        public static readonly Mono.Cecil.Cil.OpCode Callvirt;
        public static readonly Mono.Cecil.Cil.OpCode Castclass;
        public static readonly Mono.Cecil.Cil.OpCode Ceq;
        public static readonly Mono.Cecil.Cil.OpCode Cgt;
        public static readonly Mono.Cecil.Cil.OpCode Cgt_Un;
        public static readonly Mono.Cecil.Cil.OpCode Ckfinite;
        public static readonly Mono.Cecil.Cil.OpCode Clt;
        public static readonly Mono.Cecil.Cil.OpCode Clt_Un;
        public static readonly Mono.Cecil.Cil.OpCode Constrained;
        public static readonly Mono.Cecil.Cil.OpCode Conv_I;
        public static readonly Mono.Cecil.Cil.OpCode Conv_I1;
        public static readonly Mono.Cecil.Cil.OpCode Conv_I2;
        public static readonly Mono.Cecil.Cil.OpCode Conv_I4;
        public static readonly Mono.Cecil.Cil.OpCode Conv_I8;
        public static readonly Mono.Cecil.Cil.OpCode Conv_Ovf_I;
        public static readonly Mono.Cecil.Cil.OpCode Conv_Ovf_I1;
        public static readonly Mono.Cecil.Cil.OpCode Conv_Ovf_I1_Un;
        public static readonly Mono.Cecil.Cil.OpCode Conv_Ovf_I2;
        public static readonly Mono.Cecil.Cil.OpCode Conv_Ovf_I2_Un;
        public static readonly Mono.Cecil.Cil.OpCode Conv_Ovf_I4;
        public static readonly Mono.Cecil.Cil.OpCode Conv_Ovf_I4_Un;
        public static readonly Mono.Cecil.Cil.OpCode Conv_Ovf_I8;
        public static readonly Mono.Cecil.Cil.OpCode Conv_Ovf_I8_Un;
        public static readonly Mono.Cecil.Cil.OpCode Conv_Ovf_I_Un;
        public static readonly Mono.Cecil.Cil.OpCode Conv_Ovf_U;
        public static readonly Mono.Cecil.Cil.OpCode Conv_Ovf_U1;
        public static readonly Mono.Cecil.Cil.OpCode Conv_Ovf_U1_Un;
        public static readonly Mono.Cecil.Cil.OpCode Conv_Ovf_U2;
        public static readonly Mono.Cecil.Cil.OpCode Conv_Ovf_U2_Un;
        public static readonly Mono.Cecil.Cil.OpCode Conv_Ovf_U4;
        public static readonly Mono.Cecil.Cil.OpCode Conv_Ovf_U4_Un;
        public static readonly Mono.Cecil.Cil.OpCode Conv_Ovf_U8;
        public static readonly Mono.Cecil.Cil.OpCode Conv_Ovf_U8_Un;
        public static readonly Mono.Cecil.Cil.OpCode Conv_Ovf_U_Un;
        public static readonly Mono.Cecil.Cil.OpCode Conv_R4;
        public static readonly Mono.Cecil.Cil.OpCode Conv_R8;
        public static readonly Mono.Cecil.Cil.OpCode Conv_R_Un;
        public static readonly Mono.Cecil.Cil.OpCode Conv_U;
        public static readonly Mono.Cecil.Cil.OpCode Conv_U1;
        public static readonly Mono.Cecil.Cil.OpCode Conv_U2;
        public static readonly Mono.Cecil.Cil.OpCode Conv_U4;
        public static readonly Mono.Cecil.Cil.OpCode Conv_U8;
        public static readonly Mono.Cecil.Cil.OpCode Cpblk;
        public static readonly Mono.Cecil.Cil.OpCode Cpobj;
        public static readonly Mono.Cecil.Cil.OpCode Div;
        public static readonly Mono.Cecil.Cil.OpCode Div_Un;
        public static readonly Mono.Cecil.Cil.OpCode Dup;
        public static readonly Mono.Cecil.Cil.OpCode Endfilter;
        public static readonly Mono.Cecil.Cil.OpCode Endfinally;
        public static readonly Mono.Cecil.Cil.OpCode Initblk;
        public static readonly Mono.Cecil.Cil.OpCode Initobj;
        public static readonly Mono.Cecil.Cil.OpCode Isinst;
        public static readonly Mono.Cecil.Cil.OpCode Jmp;
        public static readonly Mono.Cecil.Cil.OpCode Ldarg;
        public static readonly Mono.Cecil.Cil.OpCode Ldarg_0;
        public static readonly Mono.Cecil.Cil.OpCode Ldarg_1;
        public static readonly Mono.Cecil.Cil.OpCode Ldarg_2;
        public static readonly Mono.Cecil.Cil.OpCode Ldarg_3;
        public static readonly Mono.Cecil.Cil.OpCode Ldarg_S;
        public static readonly Mono.Cecil.Cil.OpCode Ldarga;
        public static readonly Mono.Cecil.Cil.OpCode Ldarga_S;
        public static readonly Mono.Cecil.Cil.OpCode Ldc_I4;
        public static readonly Mono.Cecil.Cil.OpCode Ldc_I4_0;
        public static readonly Mono.Cecil.Cil.OpCode Ldc_I4_1;
        public static readonly Mono.Cecil.Cil.OpCode Ldc_I4_2;
        public static readonly Mono.Cecil.Cil.OpCode Ldc_I4_3;
        public static readonly Mono.Cecil.Cil.OpCode Ldc_I4_4;
        public static readonly Mono.Cecil.Cil.OpCode Ldc_I4_5;
        public static readonly Mono.Cecil.Cil.OpCode Ldc_I4_6;
        public static readonly Mono.Cecil.Cil.OpCode Ldc_I4_7;
        public static readonly Mono.Cecil.Cil.OpCode Ldc_I4_8;
        public static readonly Mono.Cecil.Cil.OpCode Ldc_I4_M1;
        public static readonly Mono.Cecil.Cil.OpCode Ldc_I4_S;
        public static readonly Mono.Cecil.Cil.OpCode Ldc_I8;
        public static readonly Mono.Cecil.Cil.OpCode Ldc_R4;
        public static readonly Mono.Cecil.Cil.OpCode Ldc_R8;
        public static readonly Mono.Cecil.Cil.OpCode Ldelem_Any;
        public static readonly Mono.Cecil.Cil.OpCode Ldelem_I;
        public static readonly Mono.Cecil.Cil.OpCode Ldelem_I1;
        public static readonly Mono.Cecil.Cil.OpCode Ldelem_I2;
        public static readonly Mono.Cecil.Cil.OpCode Ldelem_I4;
        public static readonly Mono.Cecil.Cil.OpCode Ldelem_I8;
        public static readonly Mono.Cecil.Cil.OpCode Ldelem_R4;
        public static readonly Mono.Cecil.Cil.OpCode Ldelem_R8;
        public static readonly Mono.Cecil.Cil.OpCode Ldelem_Ref;
        public static readonly Mono.Cecil.Cil.OpCode Ldelem_U1;
        public static readonly Mono.Cecil.Cil.OpCode Ldelem_U2;
        public static readonly Mono.Cecil.Cil.OpCode Ldelem_U4;
        public static readonly Mono.Cecil.Cil.OpCode Ldelema;
        public static readonly Mono.Cecil.Cil.OpCode Ldfld;
        public static readonly Mono.Cecil.Cil.OpCode Ldflda;
        public static readonly Mono.Cecil.Cil.OpCode Ldftn;
        public static readonly Mono.Cecil.Cil.OpCode Ldind_I;
        public static readonly Mono.Cecil.Cil.OpCode Ldind_I1;
        public static readonly Mono.Cecil.Cil.OpCode Ldind_I2;
        public static readonly Mono.Cecil.Cil.OpCode Ldind_I4;
        public static readonly Mono.Cecil.Cil.OpCode Ldind_I8;
        public static readonly Mono.Cecil.Cil.OpCode Ldind_R4;
        public static readonly Mono.Cecil.Cil.OpCode Ldind_R8;
        public static readonly Mono.Cecil.Cil.OpCode Ldind_Ref;
        public static readonly Mono.Cecil.Cil.OpCode Ldind_U1;
        public static readonly Mono.Cecil.Cil.OpCode Ldind_U2;
        public static readonly Mono.Cecil.Cil.OpCode Ldind_U4;
        public static readonly Mono.Cecil.Cil.OpCode Ldlen;
        public static readonly Mono.Cecil.Cil.OpCode Ldloc;
        public static readonly Mono.Cecil.Cil.OpCode Ldloc_0;
        public static readonly Mono.Cecil.Cil.OpCode Ldloc_1;
        public static readonly Mono.Cecil.Cil.OpCode Ldloc_2;
        public static readonly Mono.Cecil.Cil.OpCode Ldloc_3;
        public static readonly Mono.Cecil.Cil.OpCode Ldloc_S;
        public static readonly Mono.Cecil.Cil.OpCode Ldloca;
        public static readonly Mono.Cecil.Cil.OpCode Ldloca_S;
        public static readonly Mono.Cecil.Cil.OpCode Ldnull;
        public static readonly Mono.Cecil.Cil.OpCode Ldobj;
        public static readonly Mono.Cecil.Cil.OpCode Ldsfld;
        public static readonly Mono.Cecil.Cil.OpCode Ldsflda;
        public static readonly Mono.Cecil.Cil.OpCode Ldstr;
        public static readonly Mono.Cecil.Cil.OpCode Ldtoken;
        public static readonly Mono.Cecil.Cil.OpCode Ldvirtftn;
        public static readonly Mono.Cecil.Cil.OpCode Leave;
        public static readonly Mono.Cecil.Cil.OpCode Leave_S;
        public static readonly Mono.Cecil.Cil.OpCode Localloc;
        public static readonly Mono.Cecil.Cil.OpCode Mkrefany;
        public static readonly Mono.Cecil.Cil.OpCode Mul;
        public static readonly Mono.Cecil.Cil.OpCode Mul_Ovf;
        public static readonly Mono.Cecil.Cil.OpCode Mul_Ovf_Un;
        public static readonly Mono.Cecil.Cil.OpCode Neg;
        public static readonly Mono.Cecil.Cil.OpCode Newarr;
        public static readonly Mono.Cecil.Cil.OpCode Newobj;
        public static readonly Mono.Cecil.Cil.OpCode No;
        public static readonly Mono.Cecil.Cil.OpCode Nop;
        public static readonly Mono.Cecil.Cil.OpCode Not;
        public static readonly Mono.Cecil.Cil.OpCode Or;
        public static readonly Mono.Cecil.Cil.OpCode Pop;
        public static readonly Mono.Cecil.Cil.OpCode Readonly;
        public static readonly Mono.Cecil.Cil.OpCode Refanytype;
        public static readonly Mono.Cecil.Cil.OpCode Refanyval;
        public static readonly Mono.Cecil.Cil.OpCode Rem;
        public static readonly Mono.Cecil.Cil.OpCode Rem_Un;
        public static readonly Mono.Cecil.Cil.OpCode Ret;
        public static readonly Mono.Cecil.Cil.OpCode Rethrow;
        public static readonly Mono.Cecil.Cil.OpCode Shl;
        public static readonly Mono.Cecil.Cil.OpCode Shr;
        public static readonly Mono.Cecil.Cil.OpCode Shr_Un;
        public static readonly Mono.Cecil.Cil.OpCode Sizeof;
        public static readonly Mono.Cecil.Cil.OpCode Starg;
        public static readonly Mono.Cecil.Cil.OpCode Starg_S;
        public static readonly Mono.Cecil.Cil.OpCode Stelem_Any;
        public static readonly Mono.Cecil.Cil.OpCode Stelem_I;
        public static readonly Mono.Cecil.Cil.OpCode Stelem_I1;
        public static readonly Mono.Cecil.Cil.OpCode Stelem_I2;
        public static readonly Mono.Cecil.Cil.OpCode Stelem_I4;
        public static readonly Mono.Cecil.Cil.OpCode Stelem_I8;
        public static readonly Mono.Cecil.Cil.OpCode Stelem_R4;
        public static readonly Mono.Cecil.Cil.OpCode Stelem_R8;
        public static readonly Mono.Cecil.Cil.OpCode Stelem_Ref;
        public static readonly Mono.Cecil.Cil.OpCode Stfld;
        public static readonly Mono.Cecil.Cil.OpCode Stind_I;
        public static readonly Mono.Cecil.Cil.OpCode Stind_I1;
        public static readonly Mono.Cecil.Cil.OpCode Stind_I2;
        public static readonly Mono.Cecil.Cil.OpCode Stind_I4;
        public static readonly Mono.Cecil.Cil.OpCode Stind_I8;
        public static readonly Mono.Cecil.Cil.OpCode Stind_R4;
        public static readonly Mono.Cecil.Cil.OpCode Stind_R8;
        public static readonly Mono.Cecil.Cil.OpCode Stind_Ref;
        public static readonly Mono.Cecil.Cil.OpCode Stloc;
        public static readonly Mono.Cecil.Cil.OpCode Stloc_0;
        public static readonly Mono.Cecil.Cil.OpCode Stloc_1;
        public static readonly Mono.Cecil.Cil.OpCode Stloc_2;
        public static readonly Mono.Cecil.Cil.OpCode Stloc_3;
        public static readonly Mono.Cecil.Cil.OpCode Stloc_S;
        public static readonly Mono.Cecil.Cil.OpCode Stobj;
        public static readonly Mono.Cecil.Cil.OpCode Stsfld;
        public static readonly Mono.Cecil.Cil.OpCode Sub;
        public static readonly Mono.Cecil.Cil.OpCode Sub_Ovf;
        public static readonly Mono.Cecil.Cil.OpCode Sub_Ovf_Un;
        public static readonly Mono.Cecil.Cil.OpCode Switch;
        public static readonly Mono.Cecil.Cil.OpCode Tail;
        public static readonly Mono.Cecil.Cil.OpCode Throw;
        public static readonly Mono.Cecil.Cil.OpCode Unaligned;
        public static readonly Mono.Cecil.Cil.OpCode Unbox;
        public static readonly Mono.Cecil.Cil.OpCode Unbox_Any;
        public static readonly Mono.Cecil.Cil.OpCode Volatile;
        public static readonly Mono.Cecil.Cil.OpCode Xor;
    }

    public enum OperandType : int
    {
        InlineBrTarget = 0,
        InlineField = 1,
        InlineI = 2,
        InlineI8 = 3,
        InlineMethod = 4,
        InlineNone = 5,
        InlinePhi = 6,
        InlineR = 7,
        InlineSig = 8,
        InlineString = 9,
        InlineSwitch = 10,
        InlineTok = 11,
        InlineType = 12,
        InlineVar = 13,
        InlineArg = 14,
        ShortInlineBrTarget = 15,
        ShortInlineI = 16,
        ShortInlineR = 17,
        ShortInlineVar = 18,
        ShortInlineArg = 19,
    }

    public sealed class PortablePdbReader : Mono.Cecil.Cil.ISymbolReader, System.IDisposable
    {
        internal PortablePdbReader() { }
        public void Dispose() => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.ISymbolWriterProvider GetWriterProvider() => throw new global::System.NotSupportedException();
        public bool ProcessDebugHeader(Mono.Cecil.Cil.ImageDebugHeader header) => throw new global::System.NotSupportedException();
        public Mono.Collections.Generic.Collection<Mono.Cecil.Cil.CustomDebugInformation> Read(Mono.Cecil.Cil.ICustomDebugInformationProvider provider) => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.MethodDebugInformation Read(Mono.Cecil.MethodDefinition method) => throw new global::System.NotSupportedException();
    }

    public sealed class PortablePdbReaderProvider : Mono.Cecil.Cil.ISymbolReaderProvider
    {
        public PortablePdbReaderProvider() { }
        public Mono.Cecil.Cil.ISymbolReader GetSymbolReader(Mono.Cecil.ModuleDefinition module, System.IO.Stream symbolStream) => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.ISymbolReader GetSymbolReader(Mono.Cecil.ModuleDefinition module, string fileName) => throw new global::System.NotSupportedException();
    }

    public sealed class PortablePdbWriter : Mono.Cecil.Cil.ISymbolWriter, System.IDisposable
    {
        internal PortablePdbWriter() { }
        public void Dispose() => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.ImageDebugHeader GetDebugHeader() => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.ISymbolReaderProvider GetReaderProvider() => throw new global::System.NotSupportedException();
        public void Write() => throw new global::System.NotSupportedException();
        public void Write(Mono.Cecil.Cil.ICustomDebugInformationProvider provider) => throw new global::System.NotSupportedException();
        public void Write(Mono.Cecil.Cil.MethodDebugInformation info) => throw new global::System.NotSupportedException();
    }

    public sealed class PortablePdbWriterProvider : Mono.Cecil.Cil.ISymbolWriterProvider
    {
        public PortablePdbWriterProvider() { }
        public Mono.Cecil.Cil.ISymbolWriter GetSymbolWriter(Mono.Cecil.ModuleDefinition module, System.IO.Stream symbolStream) => throw new global::System.NotSupportedException();
        public Mono.Cecil.Cil.ISymbolWriter GetSymbolWriter(Mono.Cecil.ModuleDefinition module, string fileName) => throw new global::System.NotSupportedException();
    }

    public sealed class ScopeDebugInformation : Mono.Cecil.Cil.DebugInformation
    {
        public ScopeDebugInformation(Mono.Cecil.Cil.Instruction start, Mono.Cecil.Cil.Instruction end) { }
        public Mono.Collections.Generic.Collection<Mono.Cecil.Cil.ConstantDebugInformation> Constants { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.Cil.InstructionOffset End { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool HasConstants { get => throw new global::System.NotSupportedException(); }
        public bool HasScopes { get => throw new global::System.NotSupportedException(); }
        public bool HasVariables { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.Cil.ImportDebugInformation Import { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.Cil.ScopeDebugInformation> Scopes { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.Cil.InstructionOffset Start { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.Cil.VariableDebugInformation> Variables { get => throw new global::System.NotSupportedException(); }
        public bool TryGetName(Mono.Cecil.Cil.VariableDefinition variable, out string name) => throw new global::System.NotSupportedException();
    }

    public sealed class SequencePoint
    {
        public SequencePoint(Mono.Cecil.Cil.Instruction instruction, Mono.Cecil.Cil.Document document) { }
        public Mono.Cecil.Cil.Document Document { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public int EndColumn { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public int EndLine { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public bool IsHidden { get => throw new global::System.NotSupportedException(); }
        public int Offset { get => throw new global::System.NotSupportedException(); }
        public int StartColumn { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public int StartLine { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
    }

    public sealed class SourceLinkDebugInformation : Mono.Cecil.Cil.CustomDebugInformation
    {
        public static System.Guid KindIdentifier;
        public SourceLinkDebugInformation(string content) { }
        public string Content { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public override Mono.Cecil.Cil.CustomDebugInformationKind Kind { get => throw new global::System.NotSupportedException(); }
    }

    public enum StackBehaviour : int
    {
        Pop0 = 0,
        Pop1 = 1,
        Pop1_pop1 = 2,
        Popi = 3,
        Popi_pop1 = 4,
        Popi_popi = 5,
        Popi_popi8 = 6,
        Popi_popi_popi = 7,
        Popi_popr4 = 8,
        Popi_popr8 = 9,
        Popref = 10,
        Popref_pop1 = 11,
        Popref_popi = 12,
        Popref_popi_popi = 13,
        Popref_popi_popi8 = 14,
        Popref_popi_popr4 = 15,
        Popref_popi_popr8 = 16,
        Popref_popi_popref = 17,
        PopAll = 18,
        Push0 = 19,
        Push1 = 20,
        Push1_push1 = 21,
        Pushi = 22,
        Pushi8 = 23,
        Pushr4 = 24,
        Pushr8 = 25,
        Pushref = 26,
        Varpop = 27,
        Varpush = 28,
    }

    public sealed class StateMachineScope
    {
        public StateMachineScope(Mono.Cecil.Cil.Instruction start, Mono.Cecil.Cil.Instruction end) { }
        public Mono.Cecil.Cil.InstructionOffset End { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.Cil.InstructionOffset Start { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
    }

    public sealed class StateMachineScopeDebugInformation : Mono.Cecil.Cil.CustomDebugInformation
    {
        public static System.Guid KindIdentifier;
        public StateMachineScopeDebugInformation() { }
        public override Mono.Cecil.Cil.CustomDebugInformationKind Kind { get => throw new global::System.NotSupportedException(); }
        public Mono.Collections.Generic.Collection<Mono.Cecil.Cil.StateMachineScope> Scopes { get => throw new global::System.NotSupportedException(); }
    }

    [global::System.Serializable]
    public sealed class SymbolsNotFoundException : System.IO.FileNotFoundException
    {
        public SymbolsNotFoundException(string message) { }
    }

    [global::System.Serializable]
    public sealed class SymbolsNotMatchingException : System.InvalidOperationException
    {
        public SymbolsNotMatchingException(string message) { }
    }

    [global::System.Flags]
    public enum VariableAttributes : ushort
    {
        None = 0,
        DebuggerHidden = 1,
    }

    public sealed class VariableDebugInformation : Mono.Cecil.Cil.DebugInformation
    {
        public VariableDebugInformation(Mono.Cecil.Cil.VariableDefinition variable, string name) { }
        public Mono.Cecil.Cil.VariableAttributes Attributes { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public int Index { get => throw new global::System.NotSupportedException(); }
        public bool IsDebuggerHidden { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public string Name { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
    }

    public sealed class VariableDefinition : Mono.Cecil.Cil.VariableReference
    {
        public VariableDefinition(Mono.Cecil.TypeReference variableType) { }
        public bool IsPinned { get => throw new global::System.NotSupportedException(); }
        public override Mono.Cecil.Cil.VariableDefinition Resolve() => throw new global::System.NotSupportedException();
    }

    public struct VariableIndex
    {
        public VariableIndex(Mono.Cecil.Cil.VariableDefinition variable) { this = default; }
        public VariableIndex(int index) { this = default; }
        public int Index { get => throw new global::System.NotSupportedException(); }
    }

    public abstract class VariableReference
    {
        protected Mono.Cecil.TypeReference variable_type;
        internal VariableReference() { }
        public int Index { get => throw new global::System.NotSupportedException(); }
        public Mono.Cecil.TypeReference VariableType { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public abstract Mono.Cecil.Cil.VariableDefinition Resolve();
        public override string ToString() => throw new global::System.NotSupportedException();
    }

}

namespace Mono.Collections.Generic
{
    public class Collection<T> : System.Collections.Generic.ICollection<T>, System.Collections.Generic.IEnumerable<T>, System.Collections.Generic.IList<T>, System.Collections.ICollection, System.Collections.IEnumerable, System.Collections.IList
    {
        public Collection() { }
        public Collection(System.Collections.Generic.ICollection<T> items) { }
        public Collection(int capacity) { }
        public int Capacity { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public int Count { get => throw new global::System.NotSupportedException(); }
        bool System.Collections.Generic.ICollection<T>.IsReadOnly { get => throw new global::System.NotSupportedException(); }
        int System.Collections.ICollection.Count { get => throw new global::System.NotSupportedException(); }
        bool System.Collections.ICollection.IsSynchronized { get => throw new global::System.NotSupportedException(); }
        object System.Collections.ICollection.SyncRoot { get => throw new global::System.NotSupportedException(); }
        bool System.Collections.IList.IsFixedSize { get => throw new global::System.NotSupportedException(); }
        bool System.Collections.IList.IsReadOnly { get => throw new global::System.NotSupportedException(); }
        object System.Collections.IList.this[int index] { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public T this[int index] { get => throw new global::System.NotSupportedException(); set => throw new global::System.NotSupportedException(); }
        public void Add(T item) => throw new global::System.NotSupportedException();
        public void Clear() => throw new global::System.NotSupportedException();
        public bool Contains(T item) => throw new global::System.NotSupportedException();
        public void CopyTo(T[] array, int arrayIndex) => throw new global::System.NotSupportedException();
        public Mono.Collections.Generic.Collection<T>.Enumerator GetEnumerator() => throw new global::System.NotSupportedException();
        public int IndexOf(T item) => throw new global::System.NotSupportedException();
        public void Insert(int index, T item) => throw new global::System.NotSupportedException();
        protected virtual void OnAdd(T item, int index) => throw new global::System.NotSupportedException();
        protected virtual void OnClear() => throw new global::System.NotSupportedException();
        protected virtual void OnInsert(T item, int index) => throw new global::System.NotSupportedException();
        protected virtual void OnRemove(T item, int index) => throw new global::System.NotSupportedException();
        protected virtual void OnSet(T item, int index) => throw new global::System.NotSupportedException();
        public void RemoveAt(int index) => throw new global::System.NotSupportedException();
        public bool Remove(T item) => throw new global::System.NotSupportedException();
        protected void Resize(int new_size) => throw new global::System.NotSupportedException();
        public T[] ToArray() => throw new global::System.NotSupportedException();
        System.Collections.Generic.IEnumerator<T> System.Collections.Generic.IEnumerable<T>.GetEnumerator() => throw new global::System.NotSupportedException();
        void System.Collections.ICollection.CopyTo(System.Array array, int index) => throw new global::System.NotSupportedException();
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => throw new global::System.NotSupportedException();
        int System.Collections.IList.Add(object value) => throw new global::System.NotSupportedException();
        void System.Collections.IList.Clear() => throw new global::System.NotSupportedException();
        bool System.Collections.IList.Contains(object value) => throw new global::System.NotSupportedException();
        int System.Collections.IList.IndexOf(object value) => throw new global::System.NotSupportedException();
        void System.Collections.IList.Insert(int index, object value) => throw new global::System.NotSupportedException();
        void System.Collections.IList.RemoveAt(int index) => throw new global::System.NotSupportedException();
        void System.Collections.IList.Remove(object value) => throw new global::System.NotSupportedException();
        public struct Enumerator : System.Collections.Generic.IEnumerator<T>, System.Collections.IEnumerator, System.IDisposable
        {
            public T Current { get => throw new global::System.NotSupportedException(); }
            object System.Collections.IEnumerator.Current { get => throw new global::System.NotSupportedException(); }
            public void Dispose() => throw new global::System.NotSupportedException();
            public bool MoveNext() => throw new global::System.NotSupportedException();
            public void Reset() => throw new global::System.NotSupportedException();
        }
    }

    public sealed class ReadOnlyCollection<T> : Mono.Collections.Generic.Collection<T>, System.Collections.Generic.ICollection<T>, System.Collections.Generic.IEnumerable<T>, System.Collections.ICollection, System.Collections.IEnumerable, System.Collections.IList
    {
        public ReadOnlyCollection(Mono.Collections.Generic.Collection<T> collection) { }
        public ReadOnlyCollection(T[] array) { }
        public static Mono.Collections.Generic.ReadOnlyCollection<T> Empty { get => throw new global::System.NotSupportedException(); }
        bool System.Collections.Generic.ICollection<T>.IsReadOnly { get => throw new global::System.NotSupportedException(); }
        bool System.Collections.IList.IsFixedSize { get => throw new global::System.NotSupportedException(); }
        bool System.Collections.IList.IsReadOnly { get => throw new global::System.NotSupportedException(); }
        protected override void OnAdd(T item, int index) => throw new global::System.NotSupportedException();
        protected override void OnClear() => throw new global::System.NotSupportedException();
        protected override void OnInsert(T item, int index) => throw new global::System.NotSupportedException();
        protected override void OnRemove(T item, int index) => throw new global::System.NotSupportedException();
        protected override void OnSet(T item, int index) => throw new global::System.NotSupportedException();
    }

}
