// Copyright (c) Unbound Contributors. Licensed under the MIT License.
// Clean-room Editor-only contract assembly for Burst CodeGen compatibility.
#pragma warning disable CS0108, CS0114, CS0067, CS0618, CS0660, CS0661, CS0649, CS0169, CS0809, CS8632, SYSLIB0050

namespace Mono.Cecil.Rocks
{
    public class DocCommentId
    {
        internal DocCommentId() { }
        public static string GetDocCommentId(Mono.Cecil.IMemberDefinition member) => throw new global::System.NotSupportedException();
        public override string ToString() => throw new global::System.NotSupportedException();
    }

    public interface IILVisitor
    {
        void OnInlineArgument(Mono.Cecil.Cil.OpCode opcode, Mono.Cecil.ParameterDefinition parameter);
        void OnInlineBranch(Mono.Cecil.Cil.OpCode opcode, int offset);
        void OnInlineByte(Mono.Cecil.Cil.OpCode opcode, byte value);
        void OnInlineDouble(Mono.Cecil.Cil.OpCode opcode, double value);
        void OnInlineField(Mono.Cecil.Cil.OpCode opcode, Mono.Cecil.FieldReference field);
        void OnInlineInt32(Mono.Cecil.Cil.OpCode opcode, int value);
        void OnInlineInt64(Mono.Cecil.Cil.OpCode opcode, long value);
        void OnInlineMethod(Mono.Cecil.Cil.OpCode opcode, Mono.Cecil.MethodReference method);
        void OnInlineNone(Mono.Cecil.Cil.OpCode opcode);
        void OnInlineSByte(Mono.Cecil.Cil.OpCode opcode, sbyte value);
        void OnInlineSignature(Mono.Cecil.Cil.OpCode opcode, Mono.Cecil.CallSite callSite);
        void OnInlineSingle(Mono.Cecil.Cil.OpCode opcode, float value);
        void OnInlineString(Mono.Cecil.Cil.OpCode opcode, string value);
        void OnInlineSwitch(Mono.Cecil.Cil.OpCode opcode, System.Int32[] offsets);
        void OnInlineType(Mono.Cecil.Cil.OpCode opcode, Mono.Cecil.TypeReference type);
        void OnInlineVariable(Mono.Cecil.Cil.OpCode opcode, Mono.Cecil.Cil.VariableDefinition variable);
    }

    public static class ILParser
    {
        public static void Parse(Mono.Cecil.MethodDefinition method, Mono.Cecil.Rocks.IILVisitor visitor) => throw new global::System.NotSupportedException();
    }

    public static class MethodBodyRocks
    {
        public static void OptimizeMacros(this Mono.Cecil.Cil.MethodBody self) => throw new global::System.NotSupportedException();
        public static void Optimize(this Mono.Cecil.Cil.MethodBody self) => throw new global::System.NotSupportedException();
        public static void SimplifyMacros(this Mono.Cecil.Cil.MethodBody self) => throw new global::System.NotSupportedException();
    }

    public static class MethodDefinitionRocks
    {
        public static Mono.Cecil.MethodDefinition GetBaseMethod(this Mono.Cecil.MethodDefinition self) => throw new global::System.NotSupportedException();
        public static Mono.Cecil.MethodDefinition GetOriginalBaseMethod(this Mono.Cecil.MethodDefinition self) => throw new global::System.NotSupportedException();
    }

    public static class ModuleDefinitionRocks
    {
        public static System.Collections.Generic.IEnumerable<Mono.Cecil.TypeDefinition> GetAllTypes(this Mono.Cecil.ModuleDefinition self) => throw new global::System.NotSupportedException();
    }

    public static class ParameterReferenceRocks
    {
        public static int GetSequence(this Mono.Cecil.ParameterReference self) => throw new global::System.NotSupportedException();
    }

    public static class SecurityDeclarationRocks
    {
        public static System.Security.PermissionSet ToPermissionSet(this Mono.Cecil.SecurityDeclaration self) => throw new global::System.NotSupportedException();
        public static Mono.Cecil.SecurityDeclaration ToSecurityDeclaration(this System.Security.PermissionSet self, Mono.Cecil.SecurityAction action, Mono.Cecil.ModuleDefinition module) => throw new global::System.NotSupportedException();
    }

    public static class TypeDefinitionRocks
    {
        public static System.Collections.Generic.IEnumerable<Mono.Cecil.MethodDefinition> GetConstructors(this Mono.Cecil.TypeDefinition self) => throw new global::System.NotSupportedException();
        public static Mono.Cecil.TypeReference GetEnumUnderlyingType(this Mono.Cecil.TypeDefinition self) => throw new global::System.NotSupportedException();
        public static System.Collections.Generic.IEnumerable<Mono.Cecil.MethodDefinition> GetMethods(this Mono.Cecil.TypeDefinition self) => throw new global::System.NotSupportedException();
        public static Mono.Cecil.MethodDefinition GetStaticConstructor(this Mono.Cecil.TypeDefinition self) => throw new global::System.NotSupportedException();
    }

    public static class TypeReferenceRocks
    {
        public static Mono.Cecil.ArrayType MakeArrayType(this Mono.Cecil.TypeReference self) => throw new global::System.NotSupportedException();
        public static Mono.Cecil.ArrayType MakeArrayType(this Mono.Cecil.TypeReference self, int rank) => throw new global::System.NotSupportedException();
        public static Mono.Cecil.ByReferenceType MakeByReferenceType(this Mono.Cecil.TypeReference self) => throw new global::System.NotSupportedException();
        public static Mono.Cecil.GenericInstanceType MakeGenericInstanceType(this Mono.Cecil.TypeReference self, params Mono.Cecil.TypeReference[] arguments) => throw new global::System.NotSupportedException();
        public static Mono.Cecil.OptionalModifierType MakeOptionalModifierType(this Mono.Cecil.TypeReference self, Mono.Cecil.TypeReference modifierType) => throw new global::System.NotSupportedException();
        public static Mono.Cecil.PinnedType MakePinnedType(this Mono.Cecil.TypeReference self) => throw new global::System.NotSupportedException();
        public static Mono.Cecil.PointerType MakePointerType(this Mono.Cecil.TypeReference self) => throw new global::System.NotSupportedException();
        public static Mono.Cecil.RequiredModifierType MakeRequiredModifierType(this Mono.Cecil.TypeReference self, Mono.Cecil.TypeReference modifierType) => throw new global::System.NotSupportedException();
        public static Mono.Cecil.SentinelType MakeSentinelType(this Mono.Cecil.TypeReference self) => throw new global::System.NotSupportedException();
    }

}
