using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor.Build.Content;
using UnityEngine;

namespace UnityEditor.Build.Pipeline.Utilities.USerialize
{
    internal sealed class Serializer
    {
        internal const byte TagNull = 0;
        internal const byte TagBool = 1;
        internal const byte TagByte = 2;
        internal const byte TagSByte = 3;
        internal const byte TagChar = 4;
        internal const byte TagInt16 = 5;
        internal const byte TagUInt16 = 6;
        internal const byte TagInt32 = 7;
        internal const byte TagUInt32 = 8;
        internal const byte TagInt64 = 9;
        internal const byte TagUInt64 = 10;
        internal const byte TagSingle = 11;
        internal const byte TagDouble = 12;
        internal const byte TagString = 13;
        internal const byte TagHash128 = 14;
        internal const byte TagGuid = 15;
        internal const byte TagCacheEntry = 16;
        internal const byte TagCachedInfo = 17;
        internal const byte TagObjectIdentifier = 18;
        internal const byte TagType = 19;
        internal const byte TagArray = 20;
        internal const byte TagEnum = 21;
        internal const byte TagGenericObject = 22;

        private readonly BinaryWriter m_Writer;

        public Serializer(Stream stream)
        {
            m_Writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);
        }

        public void WriteObject(object value)
        {
            if (value == null)
            {
                m_Writer.Write(TagNull);
                return;
            }

            switch (value)
            {
                case bool b:
                    m_Writer.Write(TagBool);
                    m_Writer.Write(b);
                    return;
                case byte by:
                    m_Writer.Write(TagByte);
                    m_Writer.Write(by);
                    return;
                case sbyte sb:
                    m_Writer.Write(TagSByte);
                    m_Writer.Write(sb);
                    return;
                case char c:
                    m_Writer.Write(TagChar);
                    m_Writer.Write(c);
                    return;
                case short i16:
                    m_Writer.Write(TagInt16);
                    m_Writer.Write(i16);
                    return;
                case ushort u16:
                    m_Writer.Write(TagUInt16);
                    m_Writer.Write(u16);
                    return;
                case int i32:
                    m_Writer.Write(TagInt32);
                    m_Writer.Write(i32);
                    return;
                case uint u32:
                    m_Writer.Write(TagUInt32);
                    m_Writer.Write(u32);
                    return;
                case long i64:
                    m_Writer.Write(TagInt64);
                    m_Writer.Write(i64);
                    return;
                case ulong u64:
                    m_Writer.Write(TagUInt64);
                    m_Writer.Write(u64);
                    return;
                case float f32:
                    m_Writer.Write(TagSingle);
                    m_Writer.Write(f32);
                    return;
                case double f64:
                    m_Writer.Write(TagDouble);
                    m_Writer.Write(f64);
                    return;
                case string s:
                    m_Writer.Write(TagString);
                    m_Writer.Write(s);
                    return;
                case Hash128 h:
                    m_Writer.Write(TagHash128);
                    m_Writer.Write(h.ToString());
                    return;
                case GUID g:
                    m_Writer.Write(TagGuid);
                    m_Writer.Write(g.ToString());
                    return;
                case CacheEntry ce:
                    m_Writer.Write(TagCacheEntry);
                    WriteCacheEntry(ce);
                    return;
                case CachedInfo ci:
                    m_Writer.Write(TagCachedInfo);
                    WriteCacheEntry(ci.Asset);
                    WriteObject(ci.Dependencies);
                    WriteObject(ci.Data);
                    return;
                case ObjectIdentifier oid:
                    m_Writer.Write(TagObjectIdentifier);
                    m_Writer.Write(oid.guid.ToString());
                    m_Writer.Write(oid.localIdentifierInFile);
                    m_Writer.Write((int)oid.fileType);
                    m_Writer.Write(oid.filePath != null);
                    m_Writer.Write(oid.filePath ?? string.Empty);
                    return;
                case Type t:
                    m_Writer.Write(TagType);
                    m_Writer.Write(t.AssemblyQualifiedName ?? t.FullName ?? string.Empty);
                    return;
                case Enum e:
                    m_Writer.Write(TagEnum);
                    m_Writer.Write(e.GetType().AssemblyQualifiedName ?? string.Empty);
                    m_Writer.Write(Enum.GetUnderlyingType(e.GetType()) == typeof(ulong)
                        ? unchecked((long)Convert.ToUInt64(e))
                        : Convert.ToInt64(e));
                    return;
                case Array arr:
                    m_Writer.Write(TagArray);
                    m_Writer.Write(arr.GetType().GetElementType().AssemblyQualifiedName ?? string.Empty);
                    m_Writer.Write(arr.Length);
                    for (int i = 0; i < arr.Length; i++)
                        WriteObject(arr.GetValue(i));
                    return;
                default:
                    m_Writer.Write(TagGenericObject);
                    Type type = value.GetType();
                    m_Writer.Write(type.AssemblyQualifiedName ?? string.Empty);
                    var fields = GetAllSerializableInstanceFields(type);
                    m_Writer.Write(fields.Count);
                    for (int i = 0; i < fields.Count; i++)
                    {
                        m_Writer.Write(fields[i].DeclaringType?.AssemblyQualifiedName ?? string.Empty);
                        m_Writer.Write(fields[i].Name);
                        WriteObject(fields[i].GetValue(value));
                    }
                    return;
            }
        }

        internal static List<FieldInfo> GetAllSerializableInstanceFields(Type type)
        {
            var result = new List<FieldInfo>();
            Type cur = type;
            while (cur != null && cur != typeof(object))
            {
                var fields = cur.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                for (int i = 0; i < fields.Length; i++)
                {
                    if (!fields[i].IsNotSerialized && !fields[i].IsStatic)
                        result.Add(fields[i]);
                }
                cur = cur.BaseType;
            }
            return result;
        }

        private void WriteCacheEntry(CacheEntry ce)
        {
            m_Writer.Write((int)ce.Type);
            m_Writer.Write(ce.Guid.ToString());
            m_Writer.Write(ce.File ?? string.Empty);
            m_Writer.Write(ce.File != null);
            m_Writer.Write(ce.ScriptType ?? string.Empty);
            m_Writer.Write(ce.ScriptType != null);
            m_Writer.Write(ce.Version);
            m_Writer.Write(ce.Hash.ToString());
        }
    }
}
