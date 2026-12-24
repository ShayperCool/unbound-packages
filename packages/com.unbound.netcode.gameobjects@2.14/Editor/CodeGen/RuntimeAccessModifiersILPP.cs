using System;
using System.Collections.Generic;
using Mono.Cecil;
using Unity.CompilationPipeline.Common.Diagnostics;
using Unity.CompilationPipeline.Common.ILPostProcessing;

namespace Unity.Netcode.Editor.CodeGen
{
    /// <summary>
    /// Promotes internal RPC and serialization bridge members in Unity.Netcode.Runtime to public
    /// at IL post-processing time so IL-woven user assemblies can invoke them legally under CoreCLR
    /// without exposing them in the C# public API surface.
    /// </summary>
    internal sealed class RuntimeAccessModifiersILPP : ILPostProcessor
    {
        public override ILPostProcessor GetInstance() => this;

        public override bool WillProcess(ICompiledAssembly compiledAssembly)
        {
            return compiledAssembly != null
                && string.Equals(compiledAssembly.Name, CodeGenHelpers.RuntimeAssemblyName, StringComparison.OrdinalIgnoreCase);
        }

        public override ILPostProcessResult Process(ICompiledAssembly compiledAssembly)
        {
            if (!WillProcess(compiledAssembly)) return null;

            using var resolver = new PostProcessorAssemblyResolver(compiledAssembly);
            using var assembly = CodeGenHelpers.ReadAssembly(compiledAssembly, resolver, out bool hasSymbols);
            var module = assembly.MainModule;
            bool modified = false;

            var rpcParamsType = module.GetType("Unity.Netcode.__RpcParams");
            if (rpcParamsType != null && !rpcParamsType.IsPublic)
            {
                rpcParamsType.IsPublic = true;
                modified = true;
            }

            var nmType = module.GetType("Unity.Netcode.NetworkManager");
            if (nmType != null)
            {
                foreach (var nt in nmType.NestedTypes)
                {
                    if (nt.Name == "RpcReceiveHandler")
                    {
                        nt.IsNestedPublic = true;
                        modified = true;
                    }
                }
                foreach (var m in nmType.Methods)
                {
                    if (m.Name == "__rpc_register" || m.Name == "__rpc_compute_generic_id")
                    {
                        m.IsPublic = true;
                        modified = true;
                    }
                }
                foreach (var f in nmType.Fields)
                {
                    if (f.Name == "__rpc_func_table")
                    {
                        f.IsPublic = true;
                        modified = true;
                    }
                }
            }

            var nbType = module.GetType("Unity.Netcode.NetworkBehaviour");
            if (nbType != null)
            {
                foreach (var f in nbType.Fields)
                {
                    if (f.Name == "__rpc_exec_stage" || f.Name == "NetworkVariableFields")
                    {
                        f.IsPublic = true;
                        modified = true;
                    }
                }
                foreach (var m in nbType.Methods)
                {
                    if (m.Name.StartsWith("__rpc_", StringComparison.Ordinal)
                        || m.Name == "__initializeVariables"
                        || m.Name == "__addNetworkVariable")
                    {
                        m.IsPublic = true;
                        modified = true;
                    }
                }
            }

            var typedInitType = module.GetType("Unity.Netcode.NetworkVariableSerializationTypedInitializers");
            if (typedInitType != null)
            {
                foreach (var m in typedInitType.Methods)
                {
                    if (m.Name == "InitializeSerializer_AnyINetworkSerializable"
                        || m.Name == "InitializeEqualityChecker_GenericIEquatable"
                        || m.Name == "InitializeEqualityChecker_Default")
                    {
                        m.IsPublic = true;
                        modified = true;
                    }
                }
            }

            if (!modified) return null;

            var result = CodeGenHelpers.WriteAssembly(assembly, hasSymbols);
            return new ILPostProcessResult(result, new List<DiagnosticMessage>());
        }
    }
}
