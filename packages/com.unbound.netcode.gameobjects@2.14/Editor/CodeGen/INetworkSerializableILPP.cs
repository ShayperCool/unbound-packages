using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Unity.CompilationPipeline.Common.Diagnostics;
using Unity.CompilationPipeline.Common.ILPostProcessing;

namespace Unity.Netcode.Editor.CodeGen
{
    /// <summary>
    /// Scans assemblies referencing Unity.Netcode.Runtime for:
    ///   - INetworkSerializable types (unmanaged structs, managed structs, and classes with parameterless ctor)
    ///   - INetworkSerializeByMemcpy types
    ///   - [GenerateSerializationForType(typeof(T))] explicit registrations
    ///   - [GenerateSerializationForGenericParameter(index)] instantiated generic arguments (e.g. NetworkVariable&lt;T&gt;)
    /// including assembly-internal types, and emits a [RuntimeInitializeOnLoadMethod(AfterAssembliesLoaded)]
    /// initializer that populates NetworkVariableSerialization&lt;T&gt; delegates with zero runtime reflection.
    /// </summary>
    internal sealed class INetworkSerializableILPP : ILPostProcessor
    {
        public override ILPostProcessor GetInstance() => this;

        public override bool WillProcess(ICompiledAssembly compiledAssembly)
        {
            return CodeGenHelpers.ReferencesNetcodeRuntime(compiledAssembly)
                && !string.Equals(compiledAssembly.Name, CodeGenHelpers.RuntimeAssemblyName, StringComparison.OrdinalIgnoreCase);
        }

        public override ILPostProcessResult Process(ICompiledAssembly compiledAssembly)
        {
            if (!WillProcess(compiledAssembly)) return null;

            using var resolver = new PostProcessorAssemblyResolver(compiledAssembly);
            using var assembly = CodeGenHelpers.ReadAssembly(compiledAssembly, resolver, out bool hasSymbols);
            var module = assembly.MainModule;

            var runtimeAsm = resolver.ResolveByName(CodeGenHelpers.RuntimeAssemblyName);
            if (runtimeAsm == null) return null;

            var typedInitDef = runtimeAsm.MainModule.GetType("Unity.Netcode.NetworkVariableSerializationTypedInitializers");
            if (typedInitDef == null) return null;

            var initAttrCtorDef = CodeGenHelpers.FindRuntimeInitAttrCtor(resolver, out var loadTypeEnumDef);
            if (initAttrCtorDef == null) return null;

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var unmanagedNetSerTypes = new List<TypeReference>();
            var anyNetSerTypes = new List<TypeReference>();
            var memcpyTypes = new List<TypeReference>();

            void ConsiderType(TypeReference tref)
            {
                if (tref == null || tref is ByReferenceType || tref is ArrayType || tref is PointerType) return;
                if (ContainsGenericParameter(tref)) return;
                TypeDefinition td;
                try { td = tref.Resolve(); }
                catch { return; }
                if (td == null || td.IsInterface || td.IsAbstract) return;
                if (td.HasGenericParameters && !(tref is GenericInstanceType)) return;
                if (!IsTypeReferenceAccessible(tref, module)) return;

                string key = tref.FullName;
                if (!seen.Add(key)) return;

                var imported = module.ImportReference(tref);
                if (CodeGenHelpers.ImplementsInterface(td, "Unity.Netcode.INetworkSerializable"))
                {
                    if (td.IsValueType && IsUnmanaged(td))
                    {
                        unmanagedNetSerTypes.Add(imported);
                    }
                    else if (td.IsValueType || td.Methods.Any(m => m.IsConstructor && !m.IsStatic && m.Parameters.Count == 0 && m.IsPublic))
                    {
                        // Covers BOTH managed structs (e.g. struct with string field) and classes with a public parameterless ctor
                        // (required by CLR DefaultConstructorConstraint `where T : new()`).
                        anyNetSerTypes.Add(imported);
                    }
                }
                else if (td.IsValueType && IsUnmanaged(td) && CodeGenHelpers.ImplementsInterface(td, "Unity.Netcode.INetworkSerializeByMemcpy"))
                {
                    memcpyTypes.Add(imported);
                }
            }

            void ScanGenerateAttributes(ICustomAttributeProvider provider)
            {
                if (provider == null || !provider.HasCustomAttributes) return;
                for (int i = 0; i < provider.CustomAttributes.Count; i++)
                {
                    var ca = provider.CustomAttributes[i];
                    if (ca.AttributeType.FullName == "Unity.Netcode.GenerateSerializationForTypeAttribute"
                        && ca.ConstructorArguments.Count >= 1
                        && ca.ConstructorArguments[0].Value is TypeReference targetType)
                    {
                        ConsiderType(targetType);
                    }
                }
            }

            void ScanGenericTypeReference(TypeReference tref)
            {
                if (tref is GenericInstanceType git)
                {
                    TypeDefinition elemDef;
                    try { elemDef = git.ElementType.Resolve(); }
                    catch { elemDef = null; }
                    if (elemDef != null && elemDef.HasCustomAttributes)
                    {
                        for (int i = 0; i < elemDef.CustomAttributes.Count; i++)
                        {
                            var ca = elemDef.CustomAttributes[i];
                            if (ca.AttributeType.FullName == "Unity.Netcode.GenerateSerializationForGenericParameterAttribute"
                                && ca.ConstructorArguments.Count >= 1)
                            {
                                int idx = Convert.ToInt32(ca.ConstructorArguments[0].Value);
                                if (idx >= 0 && idx < git.GenericArguments.Count)
                                {
                                    ConsiderType(git.GenericArguments[idx]);
                                }
                            }
                        }
                    }
                    for (int i = 0; i < git.GenericArguments.Count; i++)
                    {
                        ScanGenericTypeReference(git.GenericArguments[i]);
                    }
                }
            }

            ScanGenerateAttributes(assembly);

            foreach (var t in CodeGenHelpers.GetAllTypes(module))
            {
                ConsiderType(t);
                ScanGenerateAttributes(t);

                if (t.HasFields)
                {
                    for (int i = 0; i < t.Fields.Count; i++)
                    {
                        ScanGenericTypeReference(t.Fields[i].FieldType);
                    }
                }
                if (t.HasMethods)
                {
                    for (int i = 0; i < t.Methods.Count; i++)
                    {
                        var m = t.Methods[i];
                        ScanGenerateAttributes(m);
                        for (int p = 0; p < m.Parameters.Count; p++)
                        {
                            ScanGenericTypeReference(m.Parameters[p].ParameterType);
                        }
                    }
                }
            }

            if (unmanagedNetSerTypes.Count == 0 && anyNetSerTypes.Count == 0 && memcpyTypes.Count == 0)
            {
                return null;
            }

            var initUnmanagedNetSer = module.ImportReference(typedInitDef.Methods.First(m => m.Name == "InitializeSerializer_UnmanagedINetworkSerializable"));
            var initAnyNetSer = module.ImportReference(typedInitDef.Methods.First(m => m.Name == "InitializeSerializer_AnyINetworkSerializable"));
            var initMemcpy = module.ImportReference(typedInitDef.Methods.First(m => m.Name == "InitializeSerializer_UnmanagedByMemcpy"));
            var initEqUnmanagedIEq = module.ImportReference(typedInitDef.Methods.First(m => m.Name == "InitializeEqualityChecker_UnmanagedIEquatable"));
            var initEqUnmanagedVal = module.ImportReference(typedInitDef.Methods.First(m => m.Name == "InitializeEqualityChecker_UnmanagedValueEquals"));
            var initEqGenericIEq = module.ImportReference(typedInitDef.Methods.First(m => m.Name == "InitializeEqualityChecker_GenericIEquatable"));
            var initEqDefault = module.ImportReference(typedInitDef.Methods.First(m => m.Name == "InitializeEqualityChecker_Default"));

            var initType = new TypeDefinition(
                "__UnboundNetcodeGenerated",
                "__SerializationInitializer",
                TypeAttributes.NotPublic | TypeAttributes.Abstract | TypeAttributes.Sealed | TypeAttributes.BeforeFieldInit,
                module.TypeSystem.Object);

            var initMethod = new MethodDefinition(
                "InitializeSerializers",
                MethodAttributes.Assembly | MethodAttributes.Static | MethodAttributes.HideBySig,
                module.TypeSystem.Void);

            var attr = new CustomAttribute(module.ImportReference(initAttrCtorDef));
            attr.ConstructorArguments.Add(new CustomAttributeArgument(module.ImportReference(loadTypeEnumDef), 2));
            initMethod.CustomAttributes.Add(attr);

            var il = initMethod.Body.GetILProcessor();

            foreach (var t in unmanagedNetSerTypes)
            {
                EmitGenericStaticCall(il, initUnmanagedNetSer, t);
                bool hasIEq = ImplementsIEquatableOfSelf(t.Resolve(), t);
                EmitGenericStaticCall(il, hasIEq ? initEqUnmanagedIEq : initEqUnmanagedVal, t);
            }

            foreach (var t in anyNetSerTypes)
            {
                EmitGenericStaticCall(il, initAnyNetSer, t);
                bool hasIEq = ImplementsIEquatableOfSelf(t.Resolve(), t);
                EmitGenericStaticCall(il, hasIEq ? initEqGenericIEq : initEqDefault, t);
            }

            foreach (var t in memcpyTypes)
            {
                EmitGenericStaticCall(il, initMemcpy, t);
                bool hasIEq = ImplementsIEquatableOfSelf(t.Resolve(), t);
                EmitGenericStaticCall(il, hasIEq ? initEqUnmanagedIEq : initEqUnmanagedVal, t);
            }

            il.Append(il.Create(OpCodes.Ret));
            initType.Methods.Add(initMethod);
            module.Types.Add(initType);

            var outAsm = CodeGenHelpers.WriteAssembly(assembly, hasSymbols);
            return new ILPostProcessResult(outAsm, new List<DiagnosticMessage>());
        }

        private static bool ContainsGenericParameter(TypeReference tref)
        {
            if (tref == null) return false;
            if (tref is GenericParameter) return true;
            if (tref is GenericInstanceType git)
            {
                for (int i = 0; i < git.GenericArguments.Count; i++)
                {
                    if (ContainsGenericParameter(git.GenericArguments[i])) return true;
                }
                return false;
            }
            if (tref is TypeSpecification ts)
            {
                return ContainsGenericParameter(ts.ElementType);
            }
            return false;
        }

        private static bool IsTypeReferenceAccessible(TypeReference tref, ModuleDefinition targetModule)
        {
            if (tref == null) return false;
            if (tref is GenericInstanceType git)
            {
                if (!IsTypeReferenceAccessible(git.ElementType, targetModule)) return false;
                for (int i = 0; i < git.GenericArguments.Count; i++)
                {
                    if (!IsTypeReferenceAccessible(git.GenericArguments[i], targetModule)) return false;
                }
                return true;
            }
            if (tref is TypeSpecification ts)
            {
                return IsTypeReferenceAccessible(ts.ElementType, targetModule);
            }
            TypeDefinition td;
            try { td = tref.Resolve(); }
            catch { return false; }
            return IsAccessibleFromAssembly(td, targetModule);
        }

        private static bool IsAccessibleFromAssembly(TypeDefinition td, ModuleDefinition targetModule)
        {
            if (td == null) return false;
            bool sameModule = td.Module == targetModule;
            if (!td.IsNested)
            {
                return td.IsPublic || (sameModule && td.IsNotPublic);
            }
            if (!(td.IsNestedPublic || (sameModule && (td.IsNestedAssembly || td.IsNestedFamilyOrAssembly))))
            {
                return false;
            }
            return IsAccessibleFromAssembly(td.DeclaringType, targetModule);
        }

        private static void EmitGenericStaticCall(ILProcessor il, MethodReference genericMethodDef, TypeReference typeArg)
        {
            var gm = new GenericInstanceMethod(genericMethodDef);
            gm.GenericArguments.Add(typeArg);
            il.Append(il.Create(OpCodes.Call, gm));
        }

        private static bool ImplementsIEquatableOfSelf(TypeDefinition type, TypeReference selfRef)
        {
            if (type == null || !type.HasInterfaces) return false;
            for (int i = 0; i < type.Interfaces.Count; i++)
            {
                if (type.Interfaces[i].InterfaceType is GenericInstanceType git
                    && git.ElementType.FullName == "System.IEquatable`1"
                    && git.GenericArguments.Count == 1
                    && (git.GenericArguments[0].FullName == selfRef.FullName || git.GenericArguments[0].FullName == type.FullName))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsUnmanaged(TypeDefinition type, int depth = 0)
        {
            if (type == null || depth > 16) return false;
            if (type.IsPrimitive || type.IsEnum || type.IsPointer) return true;
            if (!type.IsValueType) return false;
            foreach (var f in type.Fields)
            {
                if (f.IsStatic) continue;
                var ft = f.FieldType;
                if (ft.IsPrimitive || ft.IsPointer) continue;
                if (!ft.IsValueType) return false;
                if (ft is GenericInstanceType) return false;
                TypeDefinition ftd;
                try { ftd = ft.Resolve(); }
                catch { return false; }
                if (ftd == null || !IsUnmanaged(ftd, depth + 1)) return false;
            }
            return true;
        }
    }
}
