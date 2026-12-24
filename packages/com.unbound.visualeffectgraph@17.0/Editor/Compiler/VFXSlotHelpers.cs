using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using UnityEngine;
using UnityEngine.VFX;

namespace UnityEditor.VFX
{
    internal static class VFXSlotHelpers
    {
        private static readonly FieldInfo s_ParentField = typeof(VFXModel).GetField("m_Parent", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        private static readonly FieldInfo s_ChildrenField = typeof(VFXModel).GetField("m_Children", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        private static readonly FieldInfo s_InputSlotsField = typeof(VFXContext).BaseType?.GetField("m_InputSlots", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        private static readonly FieldInfo s_OutputSlotsField = typeof(VFXContext).BaseType?.GetField("m_OutputSlots", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

        public static VFXModel GetParent(VFXModel model)
        {
            if (model == null) return null;
            return s_ParentField?.GetValue(model) as VFXModel;
        }

        public static List<VFXModel> GetChildren(VFXModel model)
        {
            if (model == null) return null;
            return s_ChildrenField?.GetValue(model) as List<VFXModel>;
        }

        public static List<VFXSlot> GetInputSlots(VFXModel model)
        {
            if (model == null) return null;
            var f = FindField(model.GetType(), "m_InputSlots");
            return f?.GetValue(model) as List<VFXSlot>;
        }

        public static List<VFXSlot> GetOutputSlots(VFXModel model)
        {
            if (model == null) return null;
            var f = FindField(model.GetType(), "m_OutputSlots");
            return f?.GetValue(model) as List<VFXSlot>;
        }

        public static object GetFieldValue(object obj, string name)
        {
            if (obj == null) return null;
            var f = FindField(obj.GetType(), name);
            return f?.GetValue(obj);
        }

        public static T GetFieldValue<T>(object obj, string name, T fallback = default)
        {
            object v = GetFieldValue(obj, name);
            if (v is T tv) return tv;
            return fallback;
        }

        private static readonly Dictionary<(Type, string), FieldInfo> s_FieldCache = new Dictionary<(Type, string), FieldInfo>();

        public static FieldInfo FindField(Type type, string name)
        {
            var key = (type, name);
            if (s_FieldCache.TryGetValue(key, out var cached))
                return cached;

            FieldInfo found = null;
            for (var cur = type; cur != null; cur = cur.BaseType)
            {
                found = cur.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly);
                if (found != null)
                    break;
            }
            s_FieldCache[key] = found;
            return found;
        }

        public static string GetSlotPropertyName(VFXSlot slot)
        {
            if (slot == null) return string.Empty;
            var prop = GetFieldValue(slot, "m_Property");
            return GetFieldValue<string>(prop, "name", string.Empty) ?? string.Empty;
        }

        public static Type GetSlotPropertyType(VFXSlot slot)
        {
            if (slot == null) return null;
            var prop = GetFieldValue(slot, "m_Property");
            var serType = GetFieldValue(prop, "m_serializedType") as SerializableType;
            if (serType?.Type != null)
                return serType.Type;
            var masterData = GetFieldValue(slot, "m_MasterData");
            var valObj = GetFieldValue(masterData, "m_Value") as VFXSerializableObject;
            return valObj?.type;
        }

        public static VFXSpace GetSlotSpace(VFXSlot slot)
        {
            if (slot == null) return VFXSpace.None;
            var master = GetFieldValue(slot, "m_MasterSlot") as VFXSlot ?? slot;
            var masterData = GetFieldValue(master, "m_MasterData");
            return GetFieldValue(masterData, "m_Space", VFXSpace.None);
        }

        public static object GetSlotMasterValue(VFXSlot slot)
        {
            if (slot == null) return null;
            var masterData = GetFieldValue(slot, "m_MasterData");
            var valObj = GetFieldValue(masterData, "m_Value") as VFXSerializableObject;
            return valObj?.Get();
        }

        public static List<VFXSlot> GetLinkedSlots(VFXSlot slot)
        {
            if (slot == null) return null;
            return GetFieldValue(slot, "m_LinkedSlots") as List<VFXSlot>;
        }

        public static VFXModel GetSlotOwner(VFXSlot slot)
        {
            if (slot == null) return null;
            var master = GetFieldValue(slot, "m_MasterSlot") as VFXSlot ?? slot;
            var masterData = GetFieldValue(master, "m_MasterData");
            return GetFieldValue(masterData, "m_Owner") as VFXModel;
        }

        public static VFXSlot GetActivationSlot(VFXBlock block)
        {
            return block != null ? GetFieldValue<VFXSlot>(block, "m_ActivationSlot") : null;
        }

        public static bool IsBlockEnabled(VFXBlock block, out VFXSlot dynamicActivationSlot)
        {
            dynamicActivationSlot = null;
            if (block == null) return false;
            if (GetFieldValue(block, "m_Disabled", false))
                return false;
            var actSlot = GetActivationSlot(block);
            if (actSlot == null)
                return true;
            var linked = GetLinkedSlots(actSlot);
            if (linked != null && linked.Count > 0 && linked[0] != null)
            {
                dynamicActivationSlot = actSlot;
                return true;
            }
            object val = ExtractSlotValue(actSlot);
            if (val is bool b)
                return b;
            return true;
        }

        public static VFXSlot FindSlotByName(List<VFXSlot> slots, string name)
        {
            if (slots == null) return null;
            for (int i = 0; i < slots.Count; i++)
            {
                if (string.Equals(GetSlotPropertyName(slots[i]), name, StringComparison.Ordinal))
                    return slots[i];
            }
            return null;
        }

        public static VFXValueType ClrTypeToVFXValueType(Type t)
        {
            if (t == null) return VFXValueType.None;
            if (t == typeof(float)) return VFXValueType.Float;
            if (t == typeof(Vector2)) return VFXValueType.Float2;
            if (t == typeof(Vector3)) return VFXValueType.Float3;
            if (t == typeof(Vector4) || t == typeof(Color)) return VFXValueType.Float4;
            if (t == typeof(int)) return VFXValueType.Int32;
            if (t == typeof(uint)) return VFXValueType.Uint32;
            if (t == typeof(bool)) return VFXValueType.Boolean;
            if (t == typeof(Matrix4x4)) return VFXValueType.Matrix4x4;
            if (t == typeof(Texture2D) || t == typeof(Texture)) return VFXValueType.Texture2D;
            if (t == typeof(Texture2DArray)) return VFXValueType.Texture2DArray;
            if (t == typeof(Texture3D)) return VFXValueType.Texture3D;
            if (t == typeof(Cubemap)) return VFXValueType.TextureCube;
            if (t == typeof(CubemapArray)) return VFXValueType.TextureCubeArray;
            if (t == typeof(AnimationCurve)) return VFXValueType.Curve;
            if (t == typeof(Gradient)) return VFXValueType.ColorGradient;
            if (t == typeof(Mesh)) return VFXValueType.Mesh;
            if (t == typeof(GraphicsBuffer)) return VFXValueType.Buffer;
            if (t == typeof(SkinnedMeshRenderer)) return VFXValueType.SkinnedMeshRenderer;
            return VFXValueType.None;
        }

        public static float ReadFloat(VFXSlot slot, float fallback = 0f)
        {
            object val = ResolveValue(slot);
            if (val is float f) return f;
            if (val is int i) return i;
            if (val is uint u) return u;
            if (val is double d) return (float)d;
            if (val is bool b) return b ? 1f : 0f;
            return fallback;
        }

        public static int ReadInt(VFXSlot slot, int fallback = 0)
        {
            object val = ResolveValue(slot);
            if (val is int i) return i;
            if (val is uint u) return (int)u;
            if (val is float f) return Mathf.RoundToInt(f);
            return fallback;
        }

        public static uint ReadUInt(VFXSlot slot, uint fallback = 0u)
        {
            object val = ResolveValue(slot);
            if (val is uint u) return u;
            if (val is int i) return (uint)Math.Max(0, i);
            if (val is float f) return (uint)Math.Max(0, Mathf.RoundToInt(f));
            return fallback;
        }

        public static Vector2 ReadVector2(VFXSlot slot, Vector2 fallback = default)
        {
            object val = ResolveValue(slot);
            if (val is Vector2 v2) return v2;
            if (val is Vector3 v3) return new Vector2(v3.x, v3.y);
            if (val is Vector4 v4) return new Vector2(v4.x, v4.y);
            if (val is float f) return new Vector2(f, f);
            if (val is FlipBook fb) return new Vector2(fb.x, fb.y);
            return fallback;
        }

        public static Vector3 ReadVector3(VFXSlot slot, Vector3 fallback = default)
        {
            object val = ResolveValue(slot);
            if (val is Vector3 v3) return v3;
            if (val is Position p) return p.position;
            if (val is Vector vec) return vec.vector;
            if (val is DirectionType dir) return dir.direction;
            if (val is Color c) return new Vector3(c.r, c.g, c.b);
            if (val is Vector4 v4) return new Vector3(v4.x, v4.y, v4.z);
            if (val is Vector2 v2) return new Vector3(v2.x, v2.y, 0f);
            if (val is float f) return new Vector3(f, f, f);
            return fallback;
        }

        public static Vector4 ReadVector4(VFXSlot slot, Vector4 fallback = default)
        {
            object val = ResolveValue(slot);
            if (val is Vector4 v4) return v4;
            if (val is Color c) return new Vector4(c.r, c.g, c.b, c.a);
            if (val is Vector3 v3) return new Vector4(v3.x, v3.y, v3.z, 1f);
            if (val is Position p) return new Vector4(p.position.x, p.position.y, p.position.z, 1f);
            if (val is Vector vec) return new Vector4(vec.vector.x, vec.vector.y, vec.vector.z, 1f);
            if (val is float f) return new Vector4(f, f, f, f);
            return fallback;
        }

        public static Texture ReadTexture(VFXSlot slot)
        {
            return ResolveValue(slot) as Texture;
        }

        public static Mesh ReadMesh(VFXSlot slot)
        {
            return ResolveValue(slot) as Mesh;
        }

        public static AnimationCurve ReadCurve(VFXSlot slot)
        {
            return ResolveValue(slot) as AnimationCurve;
        }

        public static Gradient ReadGradient(VFXSlot slot)
        {
            return ResolveValue(slot) as Gradient;
        }

        public static bool IsOutputSlot(VFXSlot slot)
        {
            if (slot == null) return false;
            object dir = GetFieldValue(slot, "m_Direction");
            if (dir != null)
            {
                try { return Convert.ToInt32(dir) != 0; } catch { }
            }
            return false;
        }

        public static object ResolveValue(VFXSlot slot, int depth = 0)
        {
            if (slot == null || depth > 12) return null;
            if (!IsOutputSlot(slot))
            {
                var linked = GetLinkedSlots(slot);
                if (linked != null && linked.Count > 0 && linked[0] != null)
                {
                    var srcSlot = linked[0];
                    var owner = GetSlotOwner(srcSlot);
                    if (owner is VFXParameter)
                    {
                        var v = ExtractSlotValue(srcSlot);
                        if (v != null) return v;
                    }
                    else if (owner is VFXOperator op)
                    {
                        var eval = TryEvaluateOperatorConstant(op, srcSlot, depth + 1);
                        if (eval != null) return eval;
                    }
                    else
                    {
                        var v = ExtractSlotValue(srcSlot);
                        if (v != null) return v;
                    }
                }
            }
            return ExtractSlotValue(slot);
        }

        public static object ExtractSlotValue(VFXSlot slot)
        {
            if (slot == null) return null;
            var master = GetFieldValue(slot, "m_MasterSlot") as VFXSlot;
            if (master == null || ReferenceEquals(master, slot))
                return GetSlotMasterValue(slot);

            object parentVal = ExtractSlotValue(GetParent(slot) as VFXSlot);
            if (parentVal == null)
                return null;

            string propName = GetSlotPropertyName(slot);
            if (string.IsNullOrEmpty(propName))
                return parentVal;

            var f = FindField(parentVal.GetType(), propName);
            if (f != null)
                return f.GetValue(parentVal);
            var p = parentVal.GetType().GetProperty(propName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (p != null)
                return p.GetValue(parentVal);
            return null;
        }

        private static bool TryAsNumericVector(object val, out Vector4 vec, out int dim)
        {
            if (val is float f) { vec = new Vector4(f, f, f, f); dim = 1; return true; }
            if (val is int iv) { float fv = iv; vec = new Vector4(fv, fv, fv, fv); dim = 1; return true; }
            if (val is uint uv) { float fv = uv; vec = new Vector4(fv, fv, fv, fv); dim = 1; return true; }
            if (val is double dv) { float fv = (float)dv; vec = new Vector4(fv, fv, fv, fv); dim = 1; return true; }
            if (val is bool bv) { float fv = bv ? 1f : 0f; vec = new Vector4(fv, fv, fv, fv); dim = 1; return true; }
            if (val is Vector2 v2) { vec = new Vector4(v2.x, v2.y, 0f, 0f); dim = 2; return true; }
            if (val is Vector3 v3) { vec = new Vector4(v3.x, v3.y, v3.z, 0f); dim = 3; return true; }
            if (val is Position pos) { vec = new Vector4(pos.position.x, pos.position.y, pos.position.z, 0f); dim = 3; return true; }
            if (val is Vector vwrap) { vec = new Vector4(vwrap.vector.x, vwrap.vector.y, vwrap.vector.z, 0f); dim = 3; return true; }
            if (val is DirectionType dir) { vec = new Vector4(dir.direction.x, dir.direction.y, dir.direction.z, 0f); dim = 3; return true; }
            if (val is Vector4 v4) { vec = v4; dim = 4; return true; }
            if (val is Color c) { vec = new Vector4(c.r, c.g, c.b, c.a); dim = 4; return true; }
            vec = default;
            dim = 0;
            return false;
        }

        private static object BoxVector(Vector4 vec, int dim)
        {
            switch (dim)
            {
                case 1: return vec.x;
                case 2: return new Vector2(vec.x, vec.y);
                case 3: return new Vector3(vec.x, vec.y, vec.z);
                default: return vec;
            }
        }

        private static object ExtractSubPathValue(object val, VFXSlot outSlot)
        {
            if (val == null || outSlot == null) return val;
            var master = GetFieldValue(outSlot, "m_MasterSlot") as VFXSlot;
            if (master == null || ReferenceEquals(master, outSlot))
                return val;

            var path = new List<string>();
            var cur = outSlot;
            while (cur != null && !ReferenceEquals(cur, master))
            {
                string pn = GetSlotPropertyName(cur);
                if (!string.IsNullOrEmpty(pn))
                    path.Add(pn);
                cur = GetParent(cur) as VFXSlot;
            }
            object curVal = val;
            for (int i = path.Count - 1; i >= 0 && curVal != null; i--)
            {
                string pn = path[i];
                var f = FindField(curVal.GetType(), pn);
                if (f != null) { curVal = f.GetValue(curVal); continue; }
                var p = curVal.GetType().GetProperty(pn, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (p != null) { curVal = p.GetValue(curVal); continue; }
                return null;
            }
            return curVal;
        }

        private static object TryEvaluateOperatorConstant(VFXOperator op, VFXSlot outSlot, int depth)
        {
            var inputs = GetInputSlots(op);
            if (inputs == null || inputs.Count == 0)
                return ExtractSlotValue(outSlot);

            string typeName = op.GetType().Name;
            object result = null;
            if (typeName == "VFXInlineOperator")
            {
                result = ResolveValue(inputs[0], depth);
            }
            else if ((typeName == "Add" || typeName == "Subtract" || typeName == "Multiply" || typeName == "Divide"
                || typeName == "Minimum" || typeName == "Maximum" || typeName == "Power") && inputs.Count >= 2)
            {
                int count = (typeName == "Add" || typeName == "Multiply") ? inputs.Count : 2;
                var vals = new Vector4[count];
                var dims = new int[count];
                int maxDim = 1;
                bool ok = true;
                for (int i = 0; i < count; i++)
                {
                    object vi = ResolveValue(inputs[i], depth);
                    if (!TryAsNumericVector(vi, out vals[i], out dims[i])) { ok = false; break; }
                    if (dims[i] > maxDim) maxDim = dims[i];
                }
                if (ok)
                {
                    Vector4 acc = dims[0] == 1 && maxDim > 1
                        ? new Vector4(vals[0].x, vals[0].x, vals[0].x, vals[0].x)
                        : vals[0];
                    for (int c = maxDim; c < 4; c++)
                        acc[c] = 0f;
                    for (int i = 1; i < count; i++)
                    {
                        Vector4 rhs = dims[i] == 1 && maxDim > 1
                            ? new Vector4(vals[i].x, vals[i].x, vals[i].x, vals[i].x)
                            : vals[i];
                        for (int c = 0; c < maxDim; c++)
                        {
                            float a = acc[c], b = rhs[c];
                            switch (typeName)
                            {
                                case "Add": acc[c] = a + b; break;
                                case "Subtract": acc[c] = a - b; break;
                                case "Multiply": acc[c] = a * b; break;
                                case "Divide": acc[c] = Mathf.Abs(b) > 1e-6f ? a / b : 0f; break;
                                case "Minimum": acc[c] = Mathf.Min(a, b); break;
                                case "Maximum": acc[c] = Mathf.Max(a, b); break;
                                case "Power": acc[c] = Mathf.Pow(a, b); break;
                            }
                        }
                    }
                    result = BoxVector(acc, maxDim);
                }
            }
            else if (typeName == "Negate" || typeName == "Absolute" || typeName == "Sine" || typeName == "Cosine"
                || typeName == "Tangent" || typeName == "Floor" || typeName == "Ceiling" || typeName == "Round"
                || typeName == "Fractional" || typeName == "Saturate" || typeName == "SquareRoot" || typeName == "OneMinus")
            {
                object v0 = ResolveValue(inputs[0], depth);
                if (TryAsNumericVector(v0, out Vector4 acc, out int dim))
                {
                    for (int c = 0; c < 4; c++)
                    {
                        float a = acc[c];
                        switch (typeName)
                        {
                            case "Negate": acc[c] = -a; break;
                            case "Absolute": acc[c] = Mathf.Abs(a); break;
                            case "Sine": acc[c] = Mathf.Sin(a); break;
                            case "Cosine": acc[c] = Mathf.Cos(a); break;
                            case "Tangent": acc[c] = Mathf.Tan(a); break;
                            case "Floor": acc[c] = Mathf.Floor(a); break;
                            case "Ceiling": acc[c] = Mathf.Ceil(a); break;
                            case "Round": acc[c] = Mathf.Round(a); break;
                            case "Fractional": acc[c] = a - Mathf.Floor(a); break;
                            case "Saturate": acc[c] = Mathf.Clamp01(a); break;
                            case "SquareRoot": acc[c] = Mathf.Sqrt(Mathf.Max(0f, a)); break;
                            case "OneMinus": acc[c] = 1f - a; break;
                        }
                    }
                    result = BoxVector(acc, dim);
                }
            }
            else if (typeName == "Lerp" && inputs.Count >= 3)
            {
                if (TryAsNumericVector(ResolveValue(inputs[0], depth), out Vector4 va, out int da)
                    && TryAsNumericVector(ResolveValue(inputs[1], depth), out Vector4 vb, out int db)
                    && TryAsNumericVector(ResolveValue(inputs[2], depth), out Vector4 vs, out int ds))
                {
                    int dim = Math.Max(Math.Max(da, db), ds);
                    Vector4 r = new Vector4(
                        Mathf.LerpUnclamped(va.x, vb.x, vs.x),
                        Mathf.LerpUnclamped(va.y, vb.y, vs.y),
                        Mathf.LerpUnclamped(va.z, vb.z, vs.z),
                        Mathf.LerpUnclamped(va.w, vb.w, vs.w));
                    result = BoxVector(r, dim);
                }
            }
            else if (typeName == "Clamp" && inputs.Count >= 3)
            {
                if (TryAsNumericVector(ResolveValue(inputs[0], depth), out Vector4 vx, out int dx)
                    && TryAsNumericVector(ResolveValue(inputs[1], depth), out Vector4 vmin, out int dmin)
                    && TryAsNumericVector(ResolveValue(inputs[2], depth), out Vector4 vmax, out int dmax))
                {
                    int dim = Math.Max(Math.Max(dx, dmin), dmax);
                    Vector4 r = new Vector4(
                        Mathf.Clamp(vx.x, vmin.x, vmax.x),
                        Mathf.Clamp(vx.y, vmin.y, vmax.y),
                        Mathf.Clamp(vx.z, vmin.z, vmax.z),
                        Mathf.Clamp(vx.w, vmin.w, vmax.w));
                    result = BoxVector(r, dim);
                }
            }
            else if (typeName == "Length")
            {
                if (TryAsNumericVector(ResolveValue(inputs[0], depth), out Vector4 v, out int dim))
                {
                    float sumSq = 0f;
                    for (int c = 0; c < dim; c++)
                        sumSq += v[c] * v[c];
                    result = Mathf.Sqrt(sumSq);
                }
            }
            else if (typeName == "Normalize")
            {
                if (TryAsNumericVector(ResolveValue(inputs[0], depth), out Vector4 v, out int dim))
                {
                    float sumSq = 0f;
                    for (int c = 0; c < dim; c++)
                        sumSq += v[c] * v[c];
                    float len = Mathf.Sqrt(sumSq);
                    Vector4 norm = Vector4.zero;
                    if (len > 1e-6f)
                    {
                        for (int c = 0; c < dim; c++)
                            norm[c] = v[c] / len;
                    }
                    result = BoxVector(norm, dim);
                }
            }

            if (result != null)
                return ExtractSubPathValue(result, outSlot) ?? result;
            return ExtractSlotValue(outSlot);
        }

        public static string Fmt(float v)
        {
            if (float.IsNaN(v) || float.IsInfinity(v)) v = 0f;
            string s = v.ToString("R", CultureInfo.InvariantCulture);
            if (s.IndexOf('.') < 0 && s.IndexOf('E') < 0 && s.IndexOf('e') < 0)
                s += ".0";
            return s + "f";
        }

        public static string Fmt3(Vector3 v) => $"float3({Fmt(v.x)}, {Fmt(v.y)}, {Fmt(v.z)})";
        public static string Fmt4(Vector4 v) => $"float4({Fmt(v.x)}, {Fmt(v.y)}, {Fmt(v.z)}, {Fmt(v.w)})";
    }
}
