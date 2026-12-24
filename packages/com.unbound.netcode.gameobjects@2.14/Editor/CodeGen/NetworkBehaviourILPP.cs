using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Mono.Cecil.Rocks;
using Unity.CompilationPipeline.Common.Diagnostics;
using Unity.CompilationPipeline.Common.ILPostProcessing;

namespace Unity.Netcode.Editor.CodeGen
{
    /// <summary>
    /// Clean-room Mono.Cecil ILPostProcessor that weaves:
    ///   1. NetworkBehaviour.__initializeVariables() field discovery overrides (topologically sorted, including generic bases)
    ///   2. Unified [Rpc(SendTo)], legacy [ServerRpc], and legacy [ClientRpc] send prologs & static receive handlers
    ///      (with immediate exec-stage reset for nested RPCs, try/finally FastBufferWriter & NativeArray disposal,
    ///       string[] and NativeArray&lt;INetworkSerializable&gt; support, and generic NetworkBehaviour&lt;T&gt; support)
    ///   3. [RuntimeInitializeOnLoadMethod(AfterAssembliesLoaded)] registration into NetworkManager.__rpc_func_table
    /// </summary>
    internal sealed class NetworkBehaviourILPP : ILPostProcessor
    {
        private enum RpcKind
        {
            None = 0,
            Unified = 1,
            Server = 2,
            Client = 3,
        }

        private struct RpcRegistration
        {
            public uint RpcId;
            public string MethodSig;
            public FieldDefinition GenericRpcIdField;
            public MethodDefinition HandlerMethod;
            public TypeDefinition DeclaringType;
        }

        public override ILPostProcessor GetInstance() => this;

        public override bool WillProcess(ICompiledAssembly compiledAssembly)
        {
            return CodeGenHelpers.ReferencesNetcodeRuntime(compiledAssembly);
        }

        public override ILPostProcessResult Process(ICompiledAssembly compiledAssembly)
        {
            if (!WillProcess(compiledAssembly)) return null;

            var diagnostics = new List<DiagnosticMessage>();
            using var resolver = new PostProcessorAssemblyResolver(compiledAssembly);
            using var assembly = CodeGenHelpers.ReadAssembly(compiledAssembly, resolver, out bool hasSymbols);
            var module = assembly.MainModule;

            var runtimeAsm = string.Equals(compiledAssembly.Name, CodeGenHelpers.RuntimeAssemblyName, StringComparison.OrdinalIgnoreCase)
                ? assembly
                : resolver.ResolveByName(CodeGenHelpers.RuntimeAssemblyName);
            if (runtimeAsm == null) return null;

            var rtModule = runtimeAsm.MainModule;
            var nbBaseDef = rtModule.GetType("Unity.Netcode.NetworkBehaviour");
            var nmDef = rtModule.GetType("Unity.Netcode.NetworkManager");
            var writerDef = rtModule.GetType("Unity.Netcode.FastBufferWriter");
            var readerDef = rtModule.GetType("Unity.Netcode.FastBufferReader");
            var rpcParamsInternalDef = rtModule.GetType("Unity.Netcode.__RpcParams");
            if (nbBaseDef == null || nmDef == null || writerDef == null || readerDef == null || rpcParamsInternalDef == null)
            {
                return null;
            }

            bool modified = false;
            var nonGenericRegistrations = new List<RpcRegistration>();

            // Collect and topologically sort all NetworkBehaviour subclasses (base-before-derived)
            // so FindBaseInitVariables always resolves woven base overrides cleanly.
            var nbSubclasses = CodeGenHelpers.GetAllTypes(module)
                .Where(t => !t.IsInterface && !t.IsValueType && CodeGenHelpers.IsSubclassOf(t, "Unity.Netcode.NetworkBehaviour"))
                .OrderBy(GetInheritanceDepth)
                .ToList();

            // Pass 1: Weave __initializeVariables in strict base-to-derived order
            for (int tIdx = 0; tIdx < nbSubclasses.Count; tIdx++)
            {
                var typeDef = nbSubclasses[tIdx];
                if (WeaveInitializeVariables(module, typeDef, nbBaseDef))
                {
                    modified = true;
                }
            }

            // Pass 2: Weave [Rpc], [ServerRpc], [ClientRpc] methods
            for (int tIdx = 0; tIdx < nbSubclasses.Count; tIdx++)
            {
                var typeDef = nbSubclasses[tIdx];
                var genericTypeRegs = new List<RpcRegistration>();
                var methodsSnapshot = typeDef.Methods.ToList();

                for (int mIdx = 0; mIdx < methodsSnapshot.Count; mIdx++)
                {
                    var method = methodsSnapshot[mIdx];
                    var rpcAttr = FindRpcAttribute(method, out RpcKind kind);
                    if (kind == RpcKind.None || rpcAttr == null) continue;

                    if (method.IsStatic)
                    {
                        diagnostics.Add(CodeGenHelpers.MakeError($"RPC method '{typeDef.FullName}.{method.Name}' cannot be static.", method));
                        continue;
                    }
                    if (method.HasGenericParameters)
                    {
                        diagnostics.Add(CodeGenHelpers.MakeError($"RPC method '{typeDef.FullName}.{method.Name}' cannot have generic method parameters.", method));
                        continue;
                    }
                    if (method.IsAbstract || !method.HasBody) continue;

                    if (WeaveRpcMethod(module, resolver, rtModule, nbBaseDef, writerDef, readerDef, rpcParamsInternalDef, typeDef, method, rpcAttr, kind, diagnostics, out var reg))
                    {
                        modified = true;
                        if (typeDef.HasGenericParameters)
                        {
                            genericTypeRegs.Add(reg);
                        }
                        else
                        {
                            nonGenericRegistrations.Add(reg);
                        }
                    }
                }

                if (genericTypeRegs.Count > 0)
                {
                    EmitGenericTypeCctorRegistration(module, resolver, nmDef, typeDef, genericTypeRegs);
                    modified = true;
                }
            }

            if (diagnostics.Any(d => d.DiagnosticType == DiagnosticType.Error))
            {
                return new ILPostProcessResult(null, diagnostics);
            }

            if (nonGenericRegistrations.Count > 0)
            {
                EmitRpcRegistrationInitializer(module, resolver, nmDef, nonGenericRegistrations);
                modified = true;
            }

            if (!modified) return null;

            var outAsm = CodeGenHelpers.WriteAssembly(assembly, hasSymbols);
            return new ILPostProcessResult(outAsm, diagnostics);
        }

        private static int GetInheritanceDepth(TypeDefinition type)
        {
            int depth = 0;
            TypeReference cur = type.BaseType;
            while (cur != null && depth < 64)
            {
                depth++;
                try { cur = cur.Resolve()?.BaseType; }
                catch { break; }
            }
            return depth;
        }

        private static TypeReference MakeSelfTypeReference(TypeDefinition typeDef)
        {
            if (!typeDef.HasGenericParameters) return typeDef;
            var git = new GenericInstanceType(typeDef);
            for (int i = 0; i < typeDef.GenericParameters.Count; i++)
            {
                git.GenericArguments.Add(typeDef.GenericParameters[i]);
            }
            return git;
        }

        private static bool WeaveInitializeVariables(ModuleDefinition module, TypeDefinition typeDef, TypeDefinition nbBaseDef)
        {
            if (typeDef.Methods.Any(m => m.Name == "__initializeVariables")) return false;

            var varFields = new List<FieldDefinition>();
            for (int i = 0; i < typeDef.Fields.Count; i++)
            {
                var f = typeDef.Fields[i];
                if (f.IsStatic) continue;
                TypeDefinition fTypeDef;
                try { fTypeDef = f.FieldType.Resolve(); }
                catch { continue; }
                if (fTypeDef != null && (fTypeDef.FullName == "Unity.Netcode.NetworkVariableBase" || CodeGenHelpers.IsSubclassOf(fTypeDef, "Unity.Netcode.NetworkVariableBase")))
                {
                    varFields.Add(f);
                }
            }
            if (varFields.Count == 0) return false;

            var baseInitMethod = FindBaseInitVariables(module, typeDef, nbBaseDef);
            var addVarMethod = nbBaseDef.Methods.FirstOrDefault(m => m.Name == "__addNetworkVariable" && m.Parameters.Count == 1);
            if (baseInitMethod == null || addVarMethod == null) return false;

            var addVarRef = module.ImportReference(addVarMethod);
            var selfTypeRef = MakeSelfTypeReference(typeDef);

            var initMethod = new MethodDefinition(
                "__initializeVariables",
                MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.HideBySig,
                module.TypeSystem.Void);

            var il = initMethod.Body.GetILProcessor();

            // base.__initializeVariables();
            il.Append(il.Create(OpCodes.Ldarg_0));
            il.Append(il.Create(OpCodes.Call, baseInitMethod));

            for (int i = 0; i < varFields.Count; i++)
            {
                var fi = varFields[i];
                FieldReference fieldRef = typeDef.HasGenericParameters
                    ? new FieldReference(fi.Name, fi.FieldType, selfTypeRef)
                    : (FieldReference)fi;

                il.Append(il.Create(OpCodes.Ldarg_0));
                il.Append(il.Create(OpCodes.Ldarg_0));
                il.Append(il.Create(OpCodes.Ldfld, fieldRef));
                il.Append(il.Create(OpCodes.Call, addVarRef));
            }

            il.Append(il.Create(OpCodes.Ret));
            initMethod.Body.OptimizeMacros();
            typeDef.Methods.Add(initMethod);
            return true;
        }

        private static MethodReference FindBaseInitVariables(ModuleDefinition module, TypeDefinition typeDef, TypeDefinition nbBaseDef)
        {
            TypeReference cur = typeDef.BaseType;
            while (cur != null)
            {
                TypeDefinition resolved;
                try { resolved = cur.Resolve(); }
                catch { break; }
                if (resolved == null) break;

                var m = resolved.Methods.FirstOrDefault(x => x.Name == "__initializeVariables" && x.Parameters.Count == 0);
                if (m != null)
                {
                    if (cur is GenericInstanceType)
                    {
                        return new MethodReference(m.Name, module.TypeSystem.Void, module.ImportReference(cur))
                        {
                            HasThis = true,
                        };
                    }
                    return module.ImportReference(m);
                }

                if (cur is GenericInstanceType curGit && resolved.BaseType is GenericInstanceType baseGit)
                {
                    // Substitute generic arguments down the chain if needed
                    cur = SubstituteGenericType(baseGit, resolved, curGit);
                }
                else
                {
                    cur = resolved.BaseType;
                }
            }
            var rootMethod = nbBaseDef.Methods.FirstOrDefault(x => x.Name == "__initializeVariables" && x.Parameters.Count == 0);
            return rootMethod != null ? module.ImportReference(rootMethod) : null;
        }

        private static TypeReference SubstituteGenericType(GenericInstanceType target, TypeDefinition ownerDef, GenericInstanceType ownerInst)
        {
            var result = new GenericInstanceType(target.ElementType);
            for (int i = 0; i < target.GenericArguments.Count; i++)
            {
                var arg = target.GenericArguments[i];
                if (arg is GenericParameter gp && gp.Owner == ownerDef && gp.Position < ownerInst.GenericArguments.Count)
                {
                    result.GenericArguments.Add(ownerInst.GenericArguments[gp.Position]);
                }
                else
                {
                    result.GenericArguments.Add(arg);
                }
            }
            return result;
        }

        private static CustomAttribute FindRpcAttribute(MethodDefinition method, out RpcKind kind)
        {
            kind = RpcKind.None;
            if (!method.HasCustomAttributes) return null;
            for (int i = 0; i < method.CustomAttributes.Count; i++)
            {
                var ca = method.CustomAttributes[i];
                string fn = ca.AttributeType.FullName;
                if (fn == "Unity.Netcode.ServerRpcAttribute")
                {
                    kind = RpcKind.Server;
                    return ca;
                }
                if (fn == "Unity.Netcode.ClientRpcAttribute")
                {
                    kind = RpcKind.Client;
                    return ca;
                }
                if (fn == "Unity.Netcode.RpcAttribute")
                {
                    kind = RpcKind.Unified;
                    return ca;
                }
            }
            return null;
        }

        private static bool WeaveRpcMethod(
            ModuleDefinition module,
            PostProcessorAssemblyResolver resolver,
            ModuleDefinition rtModule,
            TypeDefinition nbBaseDef,
            TypeDefinition writerDef,
            TypeDefinition readerDef,
            TypeDefinition rpcParamsInternalDef,
            TypeDefinition typeDef,
            MethodDefinition method,
            CustomAttribute rpcAttr,
            RpcKind kind,
            List<DiagnosticMessage> diagnostics,
            out RpcRegistration registration)
        {
            registration = default;

            if (method.ReturnType.FullName != "System.Void")
            {
                diagnostics.Add(CodeGenHelpers.MakeError($"RPC method '{typeDef.FullName}.{method.Name}' must return void.", method));
                return false;
            }

            if (kind == RpcKind.Server && !method.Name.EndsWith("ServerRpc", StringComparison.OrdinalIgnoreCase))
            {
                diagnostics.Add(CodeGenHelpers.MakeError($"[ServerRpc] method '{typeDef.FullName}.{method.Name}' must end with 'ServerRpc'.", method));
                return false;
            }
            if (kind == RpcKind.Client && !method.Name.EndsWith("ClientRpc", StringComparison.OrdinalIgnoreCase))
            {
                diagnostics.Add(CodeGenHelpers.MakeError($"[ClientRpc] method '{typeDef.FullName}.{method.Name}' must end with 'ClientRpc'.", method));
                return false;
            }
            if (kind == RpcKind.Unified && !method.Name.EndsWith("Rpc", StringComparison.OrdinalIgnoreCase))
            {
                diagnostics.Add(CodeGenHelpers.MakeError($"[Rpc] method '{typeDef.FullName}.{method.Name}' must end with 'Rpc'.", method));
                return false;
            }

            int sendToVal = 2; // SendTo.Server
            int deliveryVal = 0; // RpcDelivery.Reliable
            int invokePermVal = 0; // RpcInvokePermission.Everyone
            bool deferLocal = false;
            bool allowTargetOverride = false;
            bool requireOwnership = kind == RpcKind.Server;
            bool hasExplicitInvokePerm = false;

            if (kind == RpcKind.Unified && rpcAttr.ConstructorArguments.Count >= 1)
            {
                sendToVal = Convert.ToInt32(rpcAttr.ConstructorArguments[0].Value);
            }
            else if (kind == RpcKind.Client)
            {
                sendToVal = 7; // ClientsAndHost
                invokePermVal = 1; // Server
            }

            if (rpcAttr.HasFields)
            {
                foreach (var f in rpcAttr.Fields)
                {
                    switch (f.Name)
                    {
                        case "Delivery": deliveryVal = Convert.ToInt32(f.Argument.Value); break;
                        case "InvokePermission": invokePermVal = Convert.ToInt32(f.Argument.Value); hasExplicitInvokePerm = true; break;
                        case "DeferLocal": deferLocal = Convert.ToBoolean(f.Argument.Value); break;
                        case "AllowTargetOverride": allowTargetOverride = Convert.ToBoolean(f.Argument.Value); break;
                        case "RequireOwnership": requireOwnership = Convert.ToBoolean(f.Argument.Value); break;
                    }
                }
            }
            if (kind == RpcKind.Unified && requireOwnership && !hasExplicitInvokePerm)
            {
                invokePermVal = 2; // RpcInvokePermission.Owner
            }

            int totalParams = method.Parameters.Count;
            bool hasTrailingRpcParams = false;
            string trailingParamType = null;
            if (totalParams > 0)
            {
                string lastType = method.Parameters[totalParams - 1].ParameterType.FullName;
                if ((kind == RpcKind.Unified && lastType == "Unity.Netcode.RpcParams")
                    || (kind == RpcKind.Server && lastType == "Unity.Netcode.ServerRpcParams")
                    || (kind == RpcKind.Client && lastType == "Unity.Netcode.ClientRpcParams"))
                {
                    hasTrailingRpcParams = true;
                    trailingParamType = lastType;
                }
            }

            if (kind == RpcKind.Unified && sendToVal == 10 && !hasTrailingRpcParams) // SendTo.SpecifiedInParams
            {
                diagnostics.Add(CodeGenHelpers.MakeError($"RPC method '{typeDef.FullName}.{method.Name}' uses SendTo.SpecifiedInParams and must have a trailing RpcParams parameter.", method));
                return false;
            }

            int userParamCount = hasTrailingRpcParams ? totalParams - 1 : totalParams;

            string methodSigOnly = $"{method.Name}({string.Join(",", method.Parameters.Select(p => p.ParameterType.FullName))})";
            string sig = $"{typeDef.FullName}::{methodSigOnly}";
            uint rpcId = CodeGenHelpers.Hash32(sig);

            var execStageFieldRef = module.ImportReference(nbBaseDef.Fields.First(f => f.Name == "__rpc_exec_stage"));
            var beginSendRef = module.ImportReference(nbBaseDef.Methods.First(m => m.Name == "__rpc_begin_send"));
            var writerDisposeRef = module.ImportReference(writerDef.Methods.First(m => m.Name == "Dispose" && m.Parameters.Count == 0));
            var writerTypeRef = module.ImportReference(writerDef);
            var readerTypeRef = module.ImportReference(readerDef);
            var rpcParamsInternalRef = module.ImportReference(rpcParamsInternalDef);
            var nbBaseRef = module.ImportReference(nbBaseDef);
            var selfTypeRef = MakeSelfTypeReference(typeDef);

            FieldDefinition genericRpcIdFieldDef = null;
            FieldReference genericRpcIdFieldRef = null;
            if (typeDef.HasGenericParameters)
            {
                genericRpcIdFieldDef = new FieldDefinition(
                    $"__rpc_id_{rpcId}",
                    FieldAttributes.Private | FieldAttributes.Static | FieldAttributes.InitOnly,
                    module.TypeSystem.UInt32);
                typeDef.Fields.Add(genericRpcIdFieldDef);
                genericRpcIdFieldRef = new FieldReference(genericRpcIdFieldDef.Name, genericRpcIdFieldDef.FieldType, selfTypeRef);
            }

            // ---- 1. Rewrite RPC Method Prolog (with immediate exec-stage reset & try/finally writer disposal) ----
            method.Body.SimplifyMacros();
            var origFirst = method.Body.Instructions[0];
            var il = method.Body.GetILProcessor();

            Instruction LoadRpcId()
            {
                return genericRpcIdFieldRef != null
                    ? il.Create(OpCodes.Ldsfld, genericRpcIdFieldRef)
                    : il.Create(OpCodes.Ldc_I4, unchecked((int)rpcId));
            }

            var prolog = new List<Instruction>();

            // Label entered when __rpc_exec_stage == 1: immediately reset __rpc_exec_stage = 0
            // so nested RPC calls from inside this RPC body send normally over the network!
            var execResetLabel = il.Create(OpCodes.Ldarg_0);

            // if (this.__rpc_exec_stage == 1) goto execResetLabel;
            prolog.Add(il.Create(OpCodes.Ldarg_0));
            prolog.Add(il.Create(OpCodes.Ldfld, execStageFieldRef));
            prolog.Add(il.Create(OpCodes.Ldc_I4_1));
            prolog.Add(il.Create(OpCodes.Beq, execResetLabel));

            VariableDefinition rpcParamsLocal = null;
            if (kind == RpcKind.Unified && !hasTrailingRpcParams)
            {
                var rpcParamsTypeDef = rtModule.GetType("Unity.Netcode.RpcParams");
                rpcParamsLocal = new VariableDefinition(module.ImportReference(rpcParamsTypeDef));
                method.Body.Variables.Add(rpcParamsLocal);
                prolog.Add(il.Create(OpCodes.Ldloca, rpcParamsLocal));
                prolog.Add(il.Create(OpCodes.Initobj, rpcParamsLocal.VariableType));
            }
            else if (kind == RpcKind.Server && !hasTrailingRpcParams)
            {
                var srvParamsTypeDef = rtModule.GetType("Unity.Netcode.ServerRpcParams");
                rpcParamsLocal = new VariableDefinition(module.ImportReference(srvParamsTypeDef));
                method.Body.Variables.Add(rpcParamsLocal);
                prolog.Add(il.Create(OpCodes.Ldloca, rpcParamsLocal));
                prolog.Add(il.Create(OpCodes.Initobj, rpcParamsLocal.VariableType));
            }
            else if (kind == RpcKind.Client && !hasTrailingRpcParams)
            {
                var cliParamsTypeDef = rtModule.GetType("Unity.Netcode.ClientRpcParams");
                rpcParamsLocal = new VariableDefinition(module.ImportReference(cliParamsTypeDef));
                method.Body.Variables.Add(rpcParamsLocal);
                prolog.Add(il.Create(OpCodes.Ldloca, rpcParamsLocal));
                prolog.Add(il.Create(OpCodes.Initobj, rpcParamsLocal.VariableType));
            }

            var returnEarlyLabel = il.Create(OpCodes.Ret);
            if (kind == RpcKind.Unified)
            {
                var checkRef = module.ImportReference(nbBaseDef.Methods.First(m => m.Name == "__rpc_check_can_send_unified"));
                prolog.Add(il.Create(OpCodes.Ldarg_0));
                prolog.Add(LoadRpcId());
                prolog.Add(il.Create(OpCodes.Ldc_I4, sendToVal));
                prolog.Add(il.Create(OpCodes.Ldc_I4, invokePermVal));
                prolog.Add(il.Create(allowTargetOverride ? OpCodes.Ldc_I4_1 : OpCodes.Ldc_I4_0));
                if (hasTrailingRpcParams)
                    prolog.Add(il.Create(OpCodes.Ldarga, method.Parameters[totalParams - 1]));
                else
                    prolog.Add(il.Create(OpCodes.Ldloca, rpcParamsLocal));
                prolog.Add(il.Create(OpCodes.Call, checkRef));
                prolog.Add(il.Create(OpCodes.Brfalse, returnEarlyLabel));
            }
            else if (kind == RpcKind.Server)
            {
                var checkRef = module.ImportReference(nbBaseDef.Methods.First(m => m.Name == "__rpc_check_can_send_server"));
                prolog.Add(il.Create(OpCodes.Ldarg_0));
                prolog.Add(LoadRpcId());
                prolog.Add(il.Create(requireOwnership ? OpCodes.Ldc_I4_1 : OpCodes.Ldc_I4_0));
                prolog.Add(il.Create(OpCodes.Call, checkRef));
                prolog.Add(il.Create(OpCodes.Brfalse, returnEarlyLabel));
            }
            else
            {
                var checkRef = module.ImportReference(nbBaseDef.Methods.First(m => m.Name == "__rpc_check_can_send_client"));
                prolog.Add(il.Create(OpCodes.Ldarg_0));
                prolog.Add(LoadRpcId());
                prolog.Add(il.Create(OpCodes.Call, checkRef));
                prolog.Add(il.Create(OpCodes.Brfalse, returnEarlyLabel));
            }

            // FastBufferWriter writer = this.__rpc_begin_send(128);
            var writerLocal = new VariableDefinition(writerTypeRef);
            method.Body.Variables.Add(writerLocal);
            prolog.Add(il.Create(OpCodes.Ldarg_0));
            prolog.Add(il.Create(OpCodes.Ldc_I4, 128));
            prolog.Add(il.Create(OpCodes.Call, beginSendRef));
            prolog.Add(il.Create(OpCodes.Stloc, writerLocal));

            // try { serialize params + end_send } finally { writer.Dispose(); }
            var sendTryStart = il.Create(OpCodes.Nop);
            prolog.Add(sendTryStart);

            for (int i = 0; i < userParamCount; i++)
            {
                var p = method.Parameters[i];
                if (!EmitSerializeParameter(module, rtModule, nbBaseDef, writerDef, il, prolog, writerLocal, p, method))
                {
                    diagnostics.Add(CodeGenHelpers.MakeError($"Unsupported RPC parameter type '{p.ParameterType.FullName}' in '{typeDef.FullName}.{method.Name}'.", method));
                    return false;
                }
            }

            if (kind == RpcKind.Unified)
            {
                var endRef = module.ImportReference(nbBaseDef.Methods.First(m => m.Name == "__rpc_end_send_unified"));
                prolog.Add(il.Create(OpCodes.Ldarg_0));
                prolog.Add(il.Create(OpCodes.Ldloca, writerLocal));
                prolog.Add(LoadRpcId());
                prolog.Add(il.Create(OpCodes.Ldc_I4, sendToVal));
                prolog.Add(il.Create(OpCodes.Ldc_I4, deliveryVal));
                prolog.Add(il.Create(OpCodes.Ldc_I4, invokePermVal));
                prolog.Add(il.Create(deferLocal ? OpCodes.Ldc_I4_1 : OpCodes.Ldc_I4_0));
                prolog.Add(il.Create(allowTargetOverride ? OpCodes.Ldc_I4_1 : OpCodes.Ldc_I4_0));
                if (hasTrailingRpcParams)
                    prolog.Add(il.Create(OpCodes.Ldarg, method.Parameters[totalParams - 1]));
                else
                    prolog.Add(il.Create(OpCodes.Ldloc, rpcParamsLocal));
                prolog.Add(il.Create(OpCodes.Call, endRef));
            }
            else if (kind == RpcKind.Server)
            {
                var endRef = module.ImportReference(nbBaseDef.Methods.First(m => m.Name == "__rpc_end_send_server"));
                prolog.Add(il.Create(OpCodes.Ldarg_0));
                prolog.Add(il.Create(OpCodes.Ldloca, writerLocal));
                prolog.Add(LoadRpcId());
                prolog.Add(il.Create(OpCodes.Ldc_I4, deliveryVal));
                prolog.Add(il.Create(requireOwnership ? OpCodes.Ldc_I4_1 : OpCodes.Ldc_I4_0));
                if (hasTrailingRpcParams)
                    prolog.Add(il.Create(OpCodes.Ldarg, method.Parameters[totalParams - 1]));
                else
                    prolog.Add(il.Create(OpCodes.Ldloc, rpcParamsLocal));
                prolog.Add(il.Create(OpCodes.Call, endRef));
            }
            else
            {
                var endRef = module.ImportReference(nbBaseDef.Methods.First(m => m.Name == "__rpc_end_send_client"));
                prolog.Add(il.Create(OpCodes.Ldarg_0));
                prolog.Add(il.Create(OpCodes.Ldloca, writerLocal));
                prolog.Add(LoadRpcId());
                prolog.Add(il.Create(OpCodes.Ldc_I4, deliveryVal));
                if (hasTrailingRpcParams)
                    prolog.Add(il.Create(OpCodes.Ldarg, method.Parameters[totalParams - 1]));
                else
                    prolog.Add(il.Create(OpCodes.Ldloc, rpcParamsLocal));
                prolog.Add(il.Create(OpCodes.Call, endRef));
            }

            prolog.Add(il.Create(OpCodes.Leave, returnEarlyLabel));

            var sendFinallyStart = il.Create(OpCodes.Ldloca, writerLocal);
            prolog.Add(sendFinallyStart);
            prolog.Add(il.Create(OpCodes.Call, writerDisposeRef));
            prolog.Add(il.Create(OpCodes.Endfinally));

            prolog.Add(returnEarlyLabel);

            // Reset __rpc_exec_stage = 0 right before executing the original method body
            prolog.Add(execResetLabel);
            prolog.Add(il.Create(OpCodes.Ldc_I4_0));
            prolog.Add(il.Create(OpCodes.Stfld, execStageFieldRef));

            for (int i = 0; i < prolog.Count; i++)
            {
                il.InsertBefore(origFirst, prolog[i]);
            }

            method.Body.ExceptionHandlers.Insert(0, new ExceptionHandler(ExceptionHandlerType.Finally)
            {
                TryStart = sendTryStart,
                TryEnd = sendFinallyStart,
                HandlerStart = sendFinallyStart,
                HandlerEnd = returnEarlyLabel,
            });

            method.Body.InitLocals = true;
            method.Body.OptimizeMacros();

            // ---- 2. Generate Static Receive Handler ----
            var handler = new MethodDefinition(
                $"__rpc_handler_{rpcId}",
                MethodAttributes.Assembly | MethodAttributes.Static | MethodAttributes.HideBySig,
                module.TypeSystem.Void);
            handler.Parameters.Add(new ParameterDefinition("target", ParameterAttributes.None, nbBaseRef));
            handler.Parameters.Add(new ParameterDefinition("reader", ParameterAttributes.None, readerTypeRef));
            handler.Parameters.Add(new ParameterDefinition("rpcParams", ParameterAttributes.None, rpcParamsInternalRef));
            handler.Body.InitLocals = true;

            var hil = handler.Body.GetILProcessor();
            var paramLocals = new VariableDefinition[userParamCount];
            var tempNativeArraysToDispose = new List<VariableDefinition>();

            // Start the try region before deserialization so any earlier Allocator.Temp NativeArray<T>
            // is still disposed in finally if deserializing a subsequent parameter throws.
            var tryStart = hil.Create(OpCodes.Nop);
            hil.Append(tryStart);

            for (int i = 0; i < userParamCount; i++)
            {
                var pType = method.Parameters[i].ParameterType;
                var loc = new VariableDefinition(pType);
                handler.Body.Variables.Add(loc);
                paramLocals[i] = loc;

                if (!EmitDeserializeParameter(module, rtModule, nbBaseDef, writerDef, readerDef, hil, handler.Parameters[1], loc, out bool isTempNativeArray))
                {
                    diagnostics.Add(CodeGenHelpers.MakeError($"Unsupported RPC parameter deserialization type '{pType.FullName}' in '{typeDef.FullName}.{method.Name}'.", method));
                    return false;
                }
                if (isTempNativeArray)
                {
                    tempNativeArraysToDispose.Add(loc);
                }
            }

            VariableDefinition recvParamsLocal = null;
            if (hasTrailingRpcParams)
            {
                var trailingParam = method.Parameters[totalParams - 1];
                recvParamsLocal = new VariableDefinition(trailingParam.ParameterType);
                handler.Body.Variables.Add(recvParamsLocal);

                if (trailingParamType == "Unity.Netcode.RpcParams")
                {
                    var extField = module.ImportReference(rpcParamsInternalDef.Fields.First(f => f.Name == "Ext"));
                    hil.Append(hil.Create(OpCodes.Ldarga, handler.Parameters[2]));
                    hil.Append(hil.Create(OpCodes.Ldfld, extField));
                    hil.Append(hil.Create(OpCodes.Stloc, recvParamsLocal));
                }
                else if (trailingParamType == "Unity.Netcode.ServerRpcParams")
                {
                    var srvField = module.ImportReference(rpcParamsInternalDef.Fields.First(f => f.Name == "Server"));
                    hil.Append(hil.Create(OpCodes.Ldarga, handler.Parameters[2]));
                    hil.Append(hil.Create(OpCodes.Ldfld, srvField));
                    hil.Append(hil.Create(OpCodes.Stloc, recvParamsLocal));
                }
                else
                {
                    var cliField = module.ImportReference(rpcParamsInternalDef.Fields.First(f => f.Name == "Client"));
                    hil.Append(hil.Create(OpCodes.Ldarga, handler.Parameters[2]));
                    hil.Append(hil.Create(OpCodes.Ldfld, cliField));
                    hil.Append(hil.Create(OpCodes.Stloc, recvParamsLocal));
                }
            }

            // target.__rpc_exec_stage = 1;
            hil.Append(hil.Create(OpCodes.Ldarg_0));
            hil.Append(hil.Create(OpCodes.Ldc_I4_1));
            hil.Append(hil.Create(OpCodes.Stfld, execStageFieldRef));

            MethodReference invokeTargetMethod = method;
            if (typeDef.HasGenericParameters)
            {
                var mr = new MethodReference(method.Name, method.ReturnType, selfTypeRef)
                {
                    HasThis = true,
                    CallingConvention = method.CallingConvention,
                };
                for (int i = 0; i < method.Parameters.Count; i++)
                {
                    mr.Parameters.Add(new ParameterDefinition(method.Parameters[i].ParameterType));
                }
                invokeTargetMethod = mr;
            }

            // ((TargetType)target).Method(loc0, ..., recvParams);
            hil.Append(hil.Create(OpCodes.Ldarg_0));
            hil.Append(hil.Create(OpCodes.Castclass, selfTypeRef));
            for (int i = 0; i < userParamCount; i++)
            {
                hil.Append(hil.Create(OpCodes.Ldloc, paramLocals[i]));
            }
            if (hasTrailingRpcParams)
            {
                hil.Append(hil.Create(OpCodes.Ldloc, recvParamsLocal));
            }
            hil.Append(hil.Create(OpCodes.Callvirt, invokeTargetMethod));

            var afterFinally = hil.Create(OpCodes.Ret);
            hil.Append(hil.Create(OpCodes.Leave, afterFinally));

            var finallyStart = hil.Create(OpCodes.Ldarg_0);
            hil.Append(finallyStart);
            hil.Append(hil.Create(OpCodes.Ldc_I4_0));
            hil.Append(hil.Create(OpCodes.Stfld, execStageFieldRef));

            for (int i = 0; i < tempNativeArraysToDispose.Count; i++)
            {
                var naLoc = tempNativeArraysToDispose[i];
                var naType = naLoc.VariableType as GenericInstanceType;
                var naDef = naType?.ElementType.Resolve();
                var naDispose = naDef?.Methods.FirstOrDefault(m => m.Name == "Dispose" && m.Parameters.Count == 0);
                var naIsCreated = naDef?.Properties.FirstOrDefault(p => p.Name == "IsCreated")?.GetMethod;
                if (naDispose != null && naIsCreated != null)
                {
                    var isCreatedRef = new MethodReference(naIsCreated.Name, module.TypeSystem.Boolean, naType) { HasThis = true };
                    var disposeRef = new MethodReference(naDispose.Name, module.TypeSystem.Void, naType) { HasThis = true };
                    var skipDispose = hil.Create(OpCodes.Nop);
                    hil.Append(hil.Create(OpCodes.Ldloca, naLoc));
                    hil.Append(hil.Create(OpCodes.Call, isCreatedRef));
                    hil.Append(hil.Create(OpCodes.Brfalse, skipDispose));
                    hil.Append(hil.Create(OpCodes.Ldloca, naLoc));
                    hil.Append(hil.Create(OpCodes.Call, disposeRef));
                    hil.Append(skipDispose);
                }
            }

            hil.Append(hil.Create(OpCodes.Endfinally));
            hil.Append(afterFinally);

            handler.Body.ExceptionHandlers.Add(new ExceptionHandler(ExceptionHandlerType.Finally)
            {
                TryStart = tryStart,
                TryEnd = finallyStart,
                HandlerStart = finallyStart,
                HandlerEnd = afterFinally,
            });

            handler.Body.OptimizeMacros();
            typeDef.Methods.Add(handler);

            registration = new RpcRegistration
            {
                RpcId = rpcId,
                MethodSig = methodSigOnly,
                GenericRpcIdField = genericRpcIdFieldDef,
                HandlerMethod = handler,
                DeclaringType = typeDef,
            };
            return true;
        }

        private static readonly HashSet<string> s_DirectUnityTypes = new HashSet<string>
        {
            "UnityEngine.Color", "UnityEngine.Color32", "UnityEngine.Pose",
            "UnityEngine.Quaternion", "UnityEngine.Ray", "UnityEngine.Ray2D",
            "UnityEngine.Vector2", "UnityEngine.Vector2Int",
            "UnityEngine.Vector3", "UnityEngine.Vector3Int", "UnityEngine.Vector4",
        };

        private static readonly HashSet<string> s_PrimitiveTypes = new HashSet<string>
        {
            "System.Boolean", "System.SByte", "System.Char",
            "System.Int16", "System.UInt16", "System.Int32", "System.UInt32",
            "System.Int64", "System.UInt64", "System.Single", "System.Double", "System.Decimal",
        };

        private static bool EmitSerializeParameter(
            ModuleDefinition module,
            ModuleDefinition rtModule,
            TypeDefinition nbBaseDef,
            TypeDefinition writerDef,
            ILProcessor il,
            List<Instruction> code,
            VariableDefinition writerLocal,
            ParameterDefinition param,
            MethodDefinition ownerMethod)
        {
            var pType = param.ParameterType;
            string fn = pType.FullName;

            if (fn == "System.Byte")
            {
                var m = module.ImportReference(writerDef.Methods.First(x => x.Name == "WriteByteSafe" && x.Parameters.Count == 1));
                code.Add(il.Create(OpCodes.Ldloca, writerLocal));
                code.Add(il.Create(OpCodes.Ldarg, param));
                code.Add(il.Create(OpCodes.Call, m));
                return true;
            }

            if (fn == "System.String")
            {
                var m = module.ImportReference(writerDef.Methods.First(x => x.Name == "WriteValueSafe" && x.Parameters.Count == 2 && x.Parameters[0].ParameterType.FullName == "System.String"));
                code.Add(il.Create(OpCodes.Ldloca, writerLocal));
                code.Add(il.Create(OpCodes.Ldarg, param));
                code.Add(il.Create(OpCodes.Ldc_I4_0));
                code.Add(il.Create(OpCodes.Call, m));
                return true;
            }

            if (s_DirectUnityTypes.Contains(fn))
            {
                var m = module.ImportReference(writerDef.Methods.First(x => x.Name == "WriteValueSafe" && !x.HasGenericParameters && x.Parameters.Count == 1 && x.Parameters[0].ParameterType is ByReferenceType br && br.ElementType.FullName == fn));
                code.Add(il.Create(OpCodes.Ldloca, writerLocal));
                code.Add(il.Create(OpCodes.Ldarga, param));
                code.Add(il.Create(OpCodes.Call, m));
                return true;
            }

            if (s_PrimitiveTypes.Contains(fn))
            {
                return EmitGenericWriterCall(module, writerDef, il, code, writerLocal, param, ownerMethod, pType, "ForPrimitives", byRef: true);
            }

            if (pType is ArrayType arrType)
            {
                var elem = arrType.ElementType;
                string efn = elem.FullName;
                if (efn == "System.String")
                {
                    var m = module.ImportReference(nbBaseDef.Methods.First(x => x.Name == "__rpc_write_string_array"));
                    code.Add(il.Create(OpCodes.Ldloca, writerLocal));
                    code.Add(il.Create(OpCodes.Ldarg, param));
                    code.Add(il.Create(OpCodes.Call, m));
                    return true;
                }
                if (s_DirectUnityTypes.Contains(efn))
                {
                    var m = module.ImportReference(writerDef.Methods.First(x => x.Name == "WriteValueSafe" && !x.HasGenericParameters && x.Parameters.Count == 1 && x.Parameters[0].ParameterType is ArrayType at && at.ElementType.FullName == efn));
                    code.Add(il.Create(OpCodes.Ldloca, writerLocal));
                    code.Add(il.Create(OpCodes.Ldarg, param));
                    code.Add(il.Create(OpCodes.Call, m));
                    return true;
                }
                if (efn == "System.Byte" || s_PrimitiveTypes.Contains(efn))
                {
                    return EmitGenericWriterArrayCall(module, writerDef, il, code, writerLocal, param, ownerMethod, elem, "ForPrimitives");
                }
                var elemDef = elem.Resolve();
                if (elemDef != null)
                {
                    if (elemDef.IsEnum)
                        return EmitGenericWriterArrayCall(module, writerDef, il, code, writerLocal, param, ownerMethod, elem, "ForEnums");
                    if (CodeGenHelpers.ImplementsInterface(elemDef, "Unity.Netcode.INetworkSerializable"))
                        return EmitGenericWriterArrayCall(module, writerDef, il, code, writerLocal, param, ownerMethod, elem, "ForNetworkSerializable");
                    if (CodeGenHelpers.ImplementsInterface(elemDef, "Unity.Netcode.INetworkSerializeByMemcpy"))
                        return EmitGenericWriterArrayCall(module, writerDef, il, code, writerLocal, param, ownerMethod, elem, "ForStructs");
                    if (CodeGenHelpers.ImplementsInterface(elemDef, "Unity.Collections.IUTF8Bytes"))
                        return EmitGenericWriterArrayCall(module, writerDef, il, code, writerLocal, param, ownerMethod, elem, "ForFixedStrings");
                }
                return false;
            }

            if (pType is GenericInstanceType git && git.ElementType.FullName == "Unity.Collections.NativeArray`1")
            {
                var elem = git.GenericArguments[0];
                var elemDef = elem.Resolve();
                if (elemDef != null && CodeGenHelpers.ImplementsInterface(elemDef, "Unity.Netcode.INetworkSerializable"))
                {
                    var mDef = writerDef.Methods.First(x => x.Name == "WriteNetworkSerializable" && x.HasGenericParameters && x.Parameters.Count == 3
                        && x.Parameters[0].ParameterType is GenericInstanceType pgit && pgit.ElementType.FullName == "Unity.Collections.NativeArray`1");
                    var gm = new GenericInstanceMethod(module.ImportReference(mDef));
                    gm.GenericArguments.Add(elem);
                    code.Add(il.Create(OpCodes.Ldloca, writerLocal));
                    code.Add(il.Create(OpCodes.Ldarg, param));
                    code.Add(il.Create(OpCodes.Ldc_I4_M1));
                    code.Add(il.Create(OpCodes.Ldc_I4_0));
                    code.Add(il.Create(OpCodes.Call, gm));
                    return true;
                }
                if (elemDef != null && CodeGenHelpers.ImplementsInterface(elemDef, "Unity.Collections.IUTF8Bytes"))
                {
                    var mDef = writerDef.Methods.First(x => x.Name == "WriteValueSafe" && x.HasGenericParameters && x.Parameters.Count == 1
                        && x.Parameters[0].ParameterType is ByReferenceType br && br.ElementType is GenericInstanceType pgit && pgit.ElementType.FullName == "Unity.Collections.NativeArray`1");
                    var gm = new GenericInstanceMethod(module.ImportReference(mDef));
                    gm.GenericArguments.Add(elem);
                    code.Add(il.Create(OpCodes.Ldloca, writerLocal));
                    code.Add(il.Create(OpCodes.Ldarga, param));
                    code.Add(il.Create(OpCodes.Call, gm));
                    return true;
                }
                {
                    var mDef = writerDef.Methods.First(x => x.Name == "WriteValueSafe" && x.HasGenericParameters && x.Parameters.Count == 2
                        && x.Parameters[0].ParameterType is GenericInstanceType pgit && pgit.ElementType.FullName == "Unity.Collections.NativeArray`1"
                        && x.Parameters[1].ParameterType.Name == "ForGeneric");
                    var gm = new GenericInstanceMethod(module.ImportReference(mDef));
                    gm.GenericArguments.Add(elem);
                    var tagLocal = new VariableDefinition(module.ImportReference(mDef.Parameters[1].ParameterType));
                    ownerMethod.Body.Variables.Add(tagLocal);
                    code.Add(il.Create(OpCodes.Ldloca, tagLocal));
                    code.Add(il.Create(OpCodes.Initobj, tagLocal.VariableType));
                    code.Add(il.Create(OpCodes.Ldloca, writerLocal));
                    code.Add(il.Create(OpCodes.Ldarg, param));
                    code.Add(il.Create(OpCodes.Ldloc, tagLocal));
                    code.Add(il.Create(OpCodes.Call, gm));
                    return true;
                }
            }

            var resolved = pType.Resolve();
            if (resolved != null)
            {
                if (resolved.IsEnum)
                    return EmitGenericWriterCall(module, writerDef, il, code, writerLocal, param, ownerMethod, pType, "ForEnums", byRef: true);
                if (CodeGenHelpers.ImplementsInterface(resolved, "Unity.Netcode.INetworkSerializable"))
                {
                    var mDef = writerDef.Methods.First(x => x.Name == "WriteNetworkSerializable" && x.HasGenericParameters && x.Parameters.Count == 1 && x.Parameters[0].ParameterType is ByReferenceType);
                    var gm = new GenericInstanceMethod(module.ImportReference(mDef));
                    gm.GenericArguments.Add(pType);
                    code.Add(il.Create(OpCodes.Ldloca, writerLocal));
                    code.Add(il.Create(OpCodes.Ldarga, param));
                    code.Add(il.Create(OpCodes.Call, gm));
                    return true;
                }
                if (CodeGenHelpers.ImplementsInterface(resolved, "Unity.Collections.IUTF8Bytes"))
                    return EmitGenericWriterCall(module, writerDef, il, code, writerLocal, param, ownerMethod, pType, "ForFixedStrings", byRef: true);
                if (CodeGenHelpers.ImplementsInterface(resolved, "Unity.Netcode.INetworkSerializeByMemcpy"))
                    return EmitGenericWriterCall(module, writerDef, il, code, writerLocal, param, ownerMethod, pType, "ForStructs", byRef: true);
            }

            return false;
        }

        private static bool EmitGenericWriterCall(
            ModuleDefinition module, TypeDefinition writerDef, ILProcessor il, List<Instruction> code,
            VariableDefinition writerLocal, ParameterDefinition param, MethodDefinition ownerMethod,
            TypeReference genericArg, string tagTypeName, bool byRef)
        {
            var mDef = writerDef.Methods.First(x => x.Name == "WriteValueSafe" && x.HasGenericParameters && x.Parameters.Count == 2
                && (x.Parameters[0].ParameterType is ByReferenceType) == byRef
                && x.Parameters[1].ParameterType.Name == tagTypeName);
            var gm = new GenericInstanceMethod(module.ImportReference(mDef));
            gm.GenericArguments.Add(genericArg);

            var tagLocal = new VariableDefinition(module.ImportReference(mDef.Parameters[1].ParameterType));
            ownerMethod.Body.Variables.Add(tagLocal);
            code.Add(il.Create(OpCodes.Ldloca, tagLocal));
            code.Add(il.Create(OpCodes.Initobj, tagLocal.VariableType));

            code.Add(il.Create(OpCodes.Ldloca, writerLocal));
            code.Add(il.Create(byRef ? OpCodes.Ldarga : OpCodes.Ldarg, param));
            code.Add(il.Create(OpCodes.Ldloc, tagLocal));
            code.Add(il.Create(OpCodes.Call, gm));
            return true;
        }

        private static bool EmitGenericWriterArrayCall(
            ModuleDefinition module, TypeDefinition writerDef, ILProcessor il, List<Instruction> code,
            VariableDefinition writerLocal, ParameterDefinition param, MethodDefinition ownerMethod,
            TypeReference elemType, string tagTypeName)
        {
            var mDef = writerDef.Methods.First(x => x.Name == "WriteValueSafe" && x.HasGenericParameters && x.Parameters.Count == 2
                && x.Parameters[0].ParameterType is ArrayType
                && x.Parameters[1].ParameterType.Name == tagTypeName);
            var gm = new GenericInstanceMethod(module.ImportReference(mDef));
            gm.GenericArguments.Add(elemType);

            var tagLocal = new VariableDefinition(module.ImportReference(mDef.Parameters[1].ParameterType));
            ownerMethod.Body.Variables.Add(tagLocal);
            code.Add(il.Create(OpCodes.Ldloca, tagLocal));
            code.Add(il.Create(OpCodes.Initobj, tagLocal.VariableType));

            code.Add(il.Create(OpCodes.Ldloca, writerLocal));
            code.Add(il.Create(OpCodes.Ldarg, param));
            code.Add(il.Create(OpCodes.Ldloc, tagLocal));
            code.Add(il.Create(OpCodes.Call, gm));
            return true;
        }

        private static bool EmitDeserializeParameter(
            ModuleDefinition module,
            ModuleDefinition rtModule,
            TypeDefinition nbBaseDef,
            TypeDefinition writerDef,
            TypeDefinition readerDef,
            ILProcessor il,
            ParameterDefinition readerParam,
            VariableDefinition targetLocal,
            out bool isTempNativeArray)
        {
            isTempNativeArray = false;
            var pType = targetLocal.VariableType;
            string fn = pType.FullName;

            if (fn == "System.Byte")
            {
                var m = module.ImportReference(readerDef.Methods.First(x => x.Name == "ReadByteSafe" && x.Parameters.Count == 1));
                il.Append(il.Create(OpCodes.Ldarga, readerParam));
                il.Append(il.Create(OpCodes.Ldloca, targetLocal));
                il.Append(il.Create(OpCodes.Call, m));
                return true;
            }

            if (fn == "System.String")
            {
                var m = module.ImportReference(readerDef.Methods.First(x => x.Name == "ReadValueSafe" && x.Parameters.Count == 2 && x.Parameters[0].ParameterType is ByReferenceType br && br.ElementType.FullName == "System.String"));
                il.Append(il.Create(OpCodes.Ldarga, readerParam));
                il.Append(il.Create(OpCodes.Ldloca, targetLocal));
                il.Append(il.Create(OpCodes.Ldc_I4_0));
                il.Append(il.Create(OpCodes.Call, m));
                return true;
            }

            if (s_DirectUnityTypes.Contains(fn))
            {
                var m = module.ImportReference(readerDef.Methods.First(x => x.Name == "ReadValueSafe" && !x.HasGenericParameters && x.Parameters.Count == 1 && x.Parameters[0].ParameterType is ByReferenceType br && br.ElementType.FullName == fn));
                il.Append(il.Create(OpCodes.Ldarga, readerParam));
                il.Append(il.Create(OpCodes.Ldloca, targetLocal));
                il.Append(il.Create(OpCodes.Call, m));
                return true;
            }

            if (s_PrimitiveTypes.Contains(fn))
            {
                return EmitGenericReaderCall(module, readerDef, il, readerParam, targetLocal, pType, "ForPrimitives", isArray: false);
            }

            if (pType is ArrayType arrType)
            {
                var elem = arrType.ElementType;
                string efn = elem.FullName;
                if (efn == "System.String")
                {
                    var m = module.ImportReference(nbBaseDef.Methods.First(x => x.Name == "__rpc_read_string_array"));
                    il.Append(il.Create(OpCodes.Ldarga, readerParam));
                    il.Append(il.Create(OpCodes.Ldloca, targetLocal));
                    il.Append(il.Create(OpCodes.Call, m));
                    return true;
                }
                if (s_DirectUnityTypes.Contains(efn))
                {
                    var m = module.ImportReference(readerDef.Methods.First(x => x.Name == "ReadValueSafe" && !x.HasGenericParameters && x.Parameters.Count == 1 && x.Parameters[0].ParameterType is ByReferenceType br && br.ElementType is ArrayType at && at.ElementType.FullName == efn));
                    il.Append(il.Create(OpCodes.Ldarga, readerParam));
                    il.Append(il.Create(OpCodes.Ldloca, targetLocal));
                    il.Append(il.Create(OpCodes.Call, m));
                    return true;
                }
                if (efn == "System.Byte" || s_PrimitiveTypes.Contains(efn))
                    return EmitGenericReaderCall(module, readerDef, il, readerParam, targetLocal, elem, "ForPrimitives", isArray: true);
                var elemDef = elem.Resolve();
                if (elemDef != null)
                {
                    if (elemDef.IsEnum)
                        return EmitGenericReaderCall(module, readerDef, il, readerParam, targetLocal, elem, "ForEnums", isArray: true);
                    if (CodeGenHelpers.ImplementsInterface(elemDef, "Unity.Netcode.INetworkSerializable"))
                        return EmitGenericReaderCall(module, readerDef, il, readerParam, targetLocal, elem, "ForNetworkSerializable", isArray: true);
                    if (CodeGenHelpers.ImplementsInterface(elemDef, "Unity.Netcode.INetworkSerializeByMemcpy"))
                        return EmitGenericReaderCall(module, readerDef, il, readerParam, targetLocal, elem, "ForStructs", isArray: true);
                    if (CodeGenHelpers.ImplementsInterface(elemDef, "Unity.Collections.IUTF8Bytes"))
                        return EmitGenericReaderCall(module, readerDef, il, readerParam, targetLocal, elem, "ForFixedStrings", isArray: true);
                }
                return false;
            }

            if (pType is GenericInstanceType git && git.ElementType.FullName == "Unity.Collections.NativeArray`1")
            {
                isTempNativeArray = true;
                var elem = git.GenericArguments[0];
                var elemDef = elem.Resolve();
                if (elemDef != null && CodeGenHelpers.ImplementsInterface(elemDef, "Unity.Netcode.INetworkSerializable"))
                {
                    var mDef = readerDef.Methods.First(x => x.Name == "ReadNetworkSerializable" && x.HasGenericParameters && x.Parameters.Count == 2
                        && x.Parameters[0].ParameterType is ByReferenceType br && br.ElementType is GenericInstanceType pgit && pgit.ElementType.FullName == "Unity.Collections.NativeArray`1");
                    var gm = new GenericInstanceMethod(module.ImportReference(mDef));
                    gm.GenericArguments.Add(elem);
                    il.Append(il.Create(OpCodes.Ldarga, readerParam));
                    il.Append(il.Create(OpCodes.Ldloca, targetLocal));
                    il.Append(il.Create(OpCodes.Ldc_I4_2)); // Allocator.Temp = 2
                    il.Append(il.Create(OpCodes.Call, gm));
                    return true;
                }
                if (elemDef != null && CodeGenHelpers.ImplementsInterface(elemDef, "Unity.Collections.IUTF8Bytes"))
                {
                    var mDef = readerDef.Methods.First(x => x.Name == "ReadValueSafeTemp" && x.HasGenericParameters && x.Parameters.Count == 1);
                    var gm = new GenericInstanceMethod(module.ImportReference(mDef));
                    gm.GenericArguments.Add(elem);
                    il.Append(il.Create(OpCodes.Ldarga, readerParam));
                    il.Append(il.Create(OpCodes.Ldloca, targetLocal));
                    il.Append(il.Create(OpCodes.Call, gm));
                    return true;
                }
                {
                    var mDef = readerDef.Methods.First(x => x.Name == "ReadValueSafeTemp" && x.HasGenericParameters && x.Parameters.Count == 2 && x.Parameters[1].ParameterType.Name == "ForGeneric");
                    var gm = new GenericInstanceMethod(module.ImportReference(mDef));
                    gm.GenericArguments.Add(elem);
                    var tagLocal = new VariableDefinition(module.ImportReference(mDef.Parameters[1].ParameterType));
                    il.Body.Variables.Add(tagLocal);
                    il.Append(il.Create(OpCodes.Ldloca, tagLocal));
                    il.Append(il.Create(OpCodes.Initobj, tagLocal.VariableType));
                    il.Append(il.Create(OpCodes.Ldarga, readerParam));
                    il.Append(il.Create(OpCodes.Ldloca, targetLocal));
                    il.Append(il.Create(OpCodes.Ldloc, tagLocal));
                    il.Append(il.Create(OpCodes.Call, gm));
                    return true;
                }
            }

            var resolved = pType.Resolve();
            if (resolved != null)
            {
                if (resolved.IsEnum)
                    return EmitGenericReaderCall(module, readerDef, il, readerParam, targetLocal, pType, "ForEnums", isArray: false);
                if (CodeGenHelpers.ImplementsInterface(resolved, "Unity.Netcode.INetworkSerializable"))
                {
                    var mDef = readerDef.Methods.First(x => x.Name == "ReadNetworkSerializable" && x.HasGenericParameters && x.Parameters.Count == 1 && x.Parameters[0].ParameterType is ByReferenceType br && !(br.ElementType is ArrayType));
                    var gm = new GenericInstanceMethod(module.ImportReference(mDef));
                    gm.GenericArguments.Add(pType);
                    il.Append(il.Create(OpCodes.Ldarga, readerParam));
                    il.Append(il.Create(OpCodes.Ldloca, targetLocal));
                    il.Append(il.Create(OpCodes.Call, gm));
                    return true;
                }
                if (CodeGenHelpers.ImplementsInterface(resolved, "Unity.Collections.IUTF8Bytes"))
                    return EmitGenericReaderCall(module, readerDef, il, readerParam, targetLocal, pType, "ForFixedStrings", isArray: false);
                if (CodeGenHelpers.ImplementsInterface(resolved, "Unity.Netcode.INetworkSerializeByMemcpy"))
                    return EmitGenericReaderCall(module, readerDef, il, readerParam, targetLocal, pType, "ForStructs", isArray: false);
            }

            return false;
        }

        private static bool EmitGenericReaderCall(
            ModuleDefinition module, TypeDefinition readerDef, ILProcessor il,
            ParameterDefinition readerParam, VariableDefinition targetLocal,
            TypeReference genericArg, string tagTypeName, bool isArray)
        {
            var mDef = readerDef.Methods.First(x => x.Name == "ReadValueSafe" && x.HasGenericParameters && x.Parameters.Count == 2
                && x.Parameters[0].ParameterType is ByReferenceType br
                && (br.ElementType is ArrayType) == isArray
                && x.Parameters[1].ParameterType.Name == tagTypeName);
            var gm = new GenericInstanceMethod(module.ImportReference(mDef));
            gm.GenericArguments.Add(genericArg);

            var tagLocal = new VariableDefinition(module.ImportReference(mDef.Parameters[1].ParameterType));
            il.Body.Variables.Add(tagLocal);
            il.Append(il.Create(OpCodes.Ldloca, tagLocal));
            il.Append(il.Create(OpCodes.Initobj, tagLocal.VariableType));

            il.Append(il.Create(OpCodes.Ldarga, readerParam));
            il.Append(il.Create(OpCodes.Ldloca, targetLocal));
            il.Append(il.Create(OpCodes.Ldloc, tagLocal));
            il.Append(il.Create(OpCodes.Call, gm));
            return true;
        }

        private static void EmitGenericTypeCctorRegistration(
            ModuleDefinition module,
            PostProcessorAssemblyResolver resolver,
            TypeDefinition nmDef,
            TypeDefinition typeDef,
            List<RpcRegistration> registrations)
        {
            var handlerDelegateDef = nmDef.NestedTypes.FirstOrDefault(nt => nt.Name == "RpcReceiveHandler");
            var handlerDelegateCtorDef = handlerDelegateDef?.Methods.FirstOrDefault(m => m.IsConstructor);
            var registerMethodDef = nmDef.Methods.FirstOrDefault(m => m.Name == "__rpc_register");
            var computeIdMethodDef = nmDef.Methods.FirstOrDefault(m => m.Name == "__rpc_compute_generic_id");
            if (handlerDelegateCtorDef == null || registerMethodDef == null || computeIdMethodDef == null) return;

            var systemTypeDef = module.TypeSystem.Object.Resolve()?.Module.GetType("System.Type")
                ?? resolver.ResolveByName("netstandard")?.MainModule.GetType("System.Type")
                ?? resolver.ResolveByName("mscorlib")?.MainModule.GetType("System.Type");
            var getTypeFromHandleDef = systemTypeDef?.Methods.FirstOrDefault(m => m.Name == "GetTypeFromHandle" && m.Parameters.Count == 1);
            if (getTypeFromHandleDef == null) return;

            var handlerCtorRef = module.ImportReference(handlerDelegateCtorDef);
            var registerRef = module.ImportReference(registerMethodDef);
            var computeIdRef = module.ImportReference(computeIdMethodDef);
            var getTypeFromHandleRef = module.ImportReference(getTypeFromHandleDef);
            var selfTypeRef = MakeSelfTypeReference(typeDef);

            // Clear BeforeFieldInit so ECMA-335/CoreCLR guarantees .cctor runs before any instance creation or method call
            typeDef.IsBeforeFieldInit = false;

            var cctor = typeDef.Methods.FirstOrDefault(m => m.IsConstructor && m.IsStatic);
            if (cctor == null)
            {
                cctor = new MethodDefinition(
                    ".cctor",
                    MethodAttributes.Private | MethodAttributes.Static | MethodAttributes.HideBySig | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName,
                    module.TypeSystem.Void);
                cctor.Body.GetILProcessor().Append(Instruction.Create(OpCodes.Ret));
                typeDef.Methods.Add(cctor);
            }

            cctor.Body.SimplifyMacros();
            var il = cctor.Body.GetILProcessor();
            var first = cctor.Body.Instructions[0];
            for (int i = 0; i < registrations.Count; i++)
            {
                var r = registrations[i];
                var handlerRef = new MethodReference(r.HandlerMethod.Name, r.HandlerMethod.ReturnType, selfTypeRef)
                {
                    HasThis = false,
                };
                for (int p = 0; p < r.HandlerMethod.Parameters.Count; p++)
                {
                    handlerRef.Parameters.Add(new ParameterDefinition(r.HandlerMethod.Parameters[p].ParameterType));
                }

                // Compute per-closed-type RPC ID: __rpc_id_X = NetworkManager.__rpc_compute_generic_id(typeof(Self<T>), methodSig)
                var idFieldRef = new FieldReference(r.GenericRpcIdField.Name, r.GenericRpcIdField.FieldType, selfTypeRef);
                il.InsertBefore(first, il.Create(OpCodes.Ldtoken, selfTypeRef));
                il.InsertBefore(first, il.Create(OpCodes.Call, getTypeFromHandleRef));
                il.InsertBefore(first, il.Create(OpCodes.Ldstr, r.MethodSig));
                il.InsertBefore(first, il.Create(OpCodes.Call, computeIdRef));
                il.InsertBefore(first, il.Create(OpCodes.Dup));
                il.InsertBefore(first, il.Create(OpCodes.Stsfld, idFieldRef));

                // NetworkManager.__rpc_register(__rpc_id_X, new RpcReceiveHandler(__rpc_handler_X))
                il.InsertBefore(first, il.Create(OpCodes.Ldnull));
                il.InsertBefore(first, il.Create(OpCodes.Ldftn, handlerRef));
                il.InsertBefore(first, il.Create(OpCodes.Newobj, handlerCtorRef));
                il.InsertBefore(first, il.Create(OpCodes.Call, registerRef));
            }
            cctor.Body.OptimizeMacros();
        }

        private static void EmitRpcRegistrationInitializer(
            ModuleDefinition module,
            PostProcessorAssemblyResolver resolver,
            TypeDefinition nmDef,
            List<RpcRegistration> registrations)
        {
            var handlerDelegateDef = nmDef.NestedTypes.FirstOrDefault(nt => nt.Name == "RpcReceiveHandler");
            var handlerDelegateCtorDef = handlerDelegateDef?.Methods.FirstOrDefault(m => m.IsConstructor);
            var registerMethodDef = nmDef.Methods.FirstOrDefault(m => m.Name == "__rpc_register");
            var initAttrCtorDef = CodeGenHelpers.FindRuntimeInitAttrCtor(resolver, out var loadTypeEnumDef);
            if (handlerDelegateCtorDef == null || registerMethodDef == null || initAttrCtorDef == null)
            {
                return;
            }

            var handlerCtorRef = module.ImportReference(handlerDelegateCtorDef);
            var registerRef = module.ImportReference(registerMethodDef);
            var initAttrCtorRef = module.ImportReference(initAttrCtorDef);
            var loadTypeEnumRef = module.ImportReference(loadTypeEnumDef);

            var initType = new TypeDefinition(
                "__UnboundNetcodeGenerated",
                "__RpcTableInitializer",
                TypeAttributes.NotPublic | TypeAttributes.Abstract | TypeAttributes.Sealed | TypeAttributes.BeforeFieldInit,
                module.TypeSystem.Object);

            var initMethod = new MethodDefinition(
                "InitializeRPCS",
                MethodAttributes.Assembly | MethodAttributes.Static | MethodAttributes.HideBySig,
                module.TypeSystem.Void);

            // [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded = 2)]
            var attr = new CustomAttribute(initAttrCtorRef);
            attr.ConstructorArguments.Add(new CustomAttributeArgument(loadTypeEnumRef, 2));
            initMethod.CustomAttributes.Add(attr);

            var il = initMethod.Body.GetILProcessor();
            for (int i = 0; i < registrations.Count; i++)
            {
                var r = registrations[i];
                il.Append(il.Create(OpCodes.Ldc_I4, unchecked((int)r.RpcId)));
                il.Append(il.Create(OpCodes.Ldnull));
                il.Append(il.Create(OpCodes.Ldftn, r.HandlerMethod));
                il.Append(il.Create(OpCodes.Newobj, handlerCtorRef));
                il.Append(il.Create(OpCodes.Call, registerRef));
            }
            il.Append(il.Create(OpCodes.Ret));

            initType.Methods.Add(initMethod);
            module.Types.Add(initType);
        }
    }
}
