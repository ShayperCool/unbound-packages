using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Unity.CompilationPipeline.Common.Diagnostics;
using Unity.CompilationPipeline.Common.ILPostProcessing;

namespace Unity.Netcode.Editor.CodeGen
{
    internal sealed class PostProcessorAssemblyResolver : IAssemblyResolver
    {
        private readonly Dictionary<string, string> m_ReferencePaths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, AssemblyDefinition> m_Cache = new Dictionary<string, AssemblyDefinition>(StringComparer.OrdinalIgnoreCase);
        private AssemblyDefinition m_SelfAssembly;

        public PostProcessorAssemblyResolver(ICompiledAssembly compiledAssembly)
        {
            if (compiledAssembly.References != null)
            {
                for (int i = 0; i < compiledAssembly.References.Length; i++)
                {
                    string path = compiledAssembly.References[i];
                    if (string.IsNullOrEmpty(path)) continue;
                    string name = Path.GetFileNameWithoutExtension(path);
                    if (!m_ReferencePaths.ContainsKey(name))
                    {
                        m_ReferencePaths[name] = path;
                    }
                }
            }
        }

        public void SetSelfAssembly(AssemblyDefinition self)
        {
            m_SelfAssembly = self;
        }

        public AssemblyDefinition Resolve(AssemblyNameReference name)
        {
            return Resolve(name, new ReaderParameters(ReadingMode.Deferred));
        }

        public AssemblyDefinition Resolve(AssemblyNameReference name, ReaderParameters parameters)
        {
            if (name == null) return null;
            if (m_SelfAssembly != null && string.Equals(name.Name, m_SelfAssembly.Name.Name, StringComparison.OrdinalIgnoreCase))
            {
                return m_SelfAssembly;
            }
            if (m_Cache.TryGetValue(name.Name, out var cached))
            {
                return cached;
            }
            if (m_ReferencePaths.TryGetValue(name.Name, out var path) && File.Exists(path))
            {
                var rp = new ReaderParameters(ReadingMode.Deferred)
                {
                    AssemblyResolver = this,
                    InMemory = true,
                };
                var bytes = File.ReadAllBytes(path);
                var asm = AssemblyDefinition.ReadAssembly(new MemoryStream(bytes), rp);
                m_Cache[name.Name] = asm;
                return asm;
            }
            return null;
        }

        public AssemblyDefinition ResolveByName(string assemblyName)
        {
            return Resolve(new AssemblyNameReference(assemblyName, new Version(0, 0, 0, 0)));
        }

        public void Dispose()
        {
            foreach (var kv in m_Cache)
            {
                kv.Value?.Dispose();
            }
            m_Cache.Clear();
        }
    }

    internal static class CodeGenHelpers
    {
        public const string RuntimeAssemblyName = "Unity.Netcode.Runtime";

        public static bool ReferencesNetcodeRuntime(ICompiledAssembly compiledAssembly)
        {
            if (compiledAssembly == null) return false;
            if (string.Equals(compiledAssembly.Name, RuntimeAssemblyName, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            if (compiledAssembly.References == null) return false;
            for (int i = 0; i < compiledAssembly.References.Length; i++)
            {
                string r = compiledAssembly.References[i];
                if (string.IsNullOrEmpty(r)) continue;
                string fn = Path.GetFileNameWithoutExtension(r);
                if (string.Equals(fn, RuntimeAssemblyName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        public static AssemblyDefinition ReadAssembly(ICompiledAssembly compiledAssembly, PostProcessorAssemblyResolver resolver, out bool hasSymbols)
        {
            var peStream = new MemoryStream(compiledAssembly.InMemoryAssembly.PeData);
            var readerParams = new ReaderParameters
            {
                AssemblyResolver = resolver,
                InMemory = true,
                ReadingMode = ReadingMode.Immediate,
            };

            hasSymbols = false;
            if (compiledAssembly.InMemoryAssembly.PdbData != null && compiledAssembly.InMemoryAssembly.PdbData.Length > 0)
            {
                try
                {
                    readerParams.SymbolStream = new MemoryStream(compiledAssembly.InMemoryAssembly.PdbData);
                    readerParams.SymbolReaderProvider = new PortablePdbReaderProvider();
                    readerParams.ReadSymbols = true;
                    hasSymbols = true;
                }
                catch
                {
                    readerParams.ReadSymbols = false;
                    readerParams.SymbolStream = null;
                    hasSymbols = false;
                }
            }

            try
            {
                var asm = AssemblyDefinition.ReadAssembly(peStream, readerParams);
                resolver.SetSelfAssembly(asm);
                return asm;
            }
            catch when (hasSymbols)
            {
                hasSymbols = false;
                var retryStream = new MemoryStream(compiledAssembly.InMemoryAssembly.PeData);
                var retryParams = new ReaderParameters
                {
                    AssemblyResolver = resolver,
                    InMemory = true,
                    ReadingMode = ReadingMode.Immediate,
                    ReadSymbols = false,
                };
                var asm = AssemblyDefinition.ReadAssembly(retryStream, retryParams);
                resolver.SetSelfAssembly(asm);
                return asm;
            }
        }

        public static InMemoryAssembly WriteAssembly(AssemblyDefinition assembly, bool hasSymbols)
        {
            using var peOut = new MemoryStream();
            using var pdbOut = new MemoryStream();
            var writeParams = new WriterParameters();
            if (hasSymbols)
            {
                writeParams.WriteSymbols = true;
                writeParams.SymbolStream = pdbOut;
                writeParams.SymbolWriterProvider = new PortablePdbWriterProvider();
            }

            assembly.Write(peOut, writeParams);
            return new InMemoryAssembly(peOut.ToArray(), hasSymbols ? pdbOut.ToArray() : null);
        }

        public static bool IsSubclassOf(TypeDefinition type, string baseFullName)
        {
            if (type == null || type.IsInterface) return false;
            TypeReference cur = type.BaseType;
            int guard = 0;
            while (cur != null && guard++ < 64)
            {
                if (cur.FullName == baseFullName) return true;
                TypeDefinition resolved;
                try { resolved = cur.Resolve(); }
                catch { return false; }
                if (resolved == null) return false;
                cur = resolved.BaseType;
            }
            return false;
        }

        public static bool ImplementsInterface(TypeDefinition type, string interfaceFullName)
        {
            if (type == null) return false;
            TypeDefinition cur = type;
            int guard = 0;
            while (cur != null && guard++ < 64)
            {
                if (cur.HasInterfaces)
                {
                    for (int i = 0; i < cur.Interfaces.Count; i++)
                    {
                        if (cur.Interfaces[i].InterfaceType.FullName == interfaceFullName)
                        {
                            return true;
                        }
                    }
                }
                if (cur.BaseType == null) break;
                try { cur = cur.BaseType.Resolve(); }
                catch { break; }
            }
            return false;
        }

        public static uint Hash32(string str)
        {
            if (string.IsNullOrEmpty(str)) return 0u;
            uint hash = 2166136261u;
            for (int i = 0; i < str.Length; i++)
            {
                hash ^= str[i];
                hash *= 16777619u;
            }
            return hash;
        }

        public static DiagnosticMessage MakeError(string message, MethodDefinition method = null)
        {
            string file = string.Empty;
            int line = 0;
            int col = 0;
            if (method != null && method.DebugInformation != null && method.DebugInformation.HasSequencePoints)
            {
                var sp = method.DebugInformation.SequencePoints[0];
                file = sp.Document?.Url ?? string.Empty;
                line = sp.StartLine;
                col = sp.StartColumn;
            }
            return new DiagnosticMessage
            {
                DiagnosticType = DiagnosticType.Error,
                MessageData = message,
                File = file,
                Line = line,
                Column = col,
            };
        }

        public static IEnumerable<TypeDefinition> GetAllTypes(ModuleDefinition module)
        {
            foreach (var t in module.Types)
            {
                yield return t;
                foreach (var nested in GetNestedTypesRecursive(t))
                {
                    yield return nested;
                }
            }
        }

        private static IEnumerable<TypeDefinition> GetNestedTypesRecursive(TypeDefinition type)
        {
            if (!type.HasNestedTypes) yield break;
            foreach (var nt in type.NestedTypes)
            {
                yield return nt;
                foreach (var deep in GetNestedTypesRecursive(nt))
                {
                    yield return deep;
                }
            }
        }

        public static TypeDefinition FindTypeInReferences(PostProcessorAssemblyResolver resolver, string assemblyName, string fullName)
        {
            var asm = resolver.ResolveByName(assemblyName);
            if (asm == null) return null;
            return FindTypeInModule(asm.MainModule, fullName);
        }

        public static TypeDefinition FindTypeInModule(ModuleDefinition module, string fullName)
        {
            if (module == null) return null;
            var direct = module.GetType(fullName);
            if (direct != null) return direct;
            // Handle nested types separated by '/' or '+'
            foreach (var t in GetAllTypes(module))
            {
                if (t.FullName == fullName) return t;
            }
            return null;
        }

        public static MethodDefinition FindRuntimeInitAttrCtor(PostProcessorAssemblyResolver resolver, out TypeDefinition loadTypeEnum)
        {
            loadTypeEnum = null;
            string[] candidates = { "UnityEngine.CoreModule", "UnityEngine" };
            for (int i = 0; i < candidates.Length; i++)
            {
                var asm = resolver.ResolveByName(candidates[i]);
                if (asm == null) continue;
                var attrType = FindTypeInModule(asm.MainModule, "UnityEngine.RuntimeInitializeOnLoadMethodAttribute");
                var enumType = FindTypeInModule(asm.MainModule, "UnityEngine.RuntimeInitializeLoadType");
                if (attrType != null && enumType != null)
                {
                    loadTypeEnum = enumType;
                    foreach (var ctor in attrType.Methods)
                    {
                        if (ctor.IsConstructor && ctor.Parameters.Count == 1 && ctor.Parameters[0].ParameterType.FullName == "UnityEngine.RuntimeInitializeLoadType")
                        {
                            return ctor;
                        }
                    }
                }
            }
            return null;
        }
    }
}
