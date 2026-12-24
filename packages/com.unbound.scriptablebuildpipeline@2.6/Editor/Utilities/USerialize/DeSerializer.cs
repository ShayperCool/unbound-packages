using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using UnityEditor.Build.Content;
using UnityEngine;

namespace UnityEditor.Build.Pipeline.Utilities.USerialize
{
    internal sealed class DeSerializer
    {
        private readonly BinaryReader m_Reader;

        public DeSerializer(Stream stream)
        {
            m_Reader = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true);
        }

        internal static Type ResolveType(string typeName)
        {
            if (string.IsNullOrEmpty(typeName))
                return null;

            Type direct = Type.GetType(typeName, throwOnError: false);
            if (direct != null)
                return direct;

            string fullNameOnly = typeName;
            int commaIdx = typeName.IndexOf(',');
            if (commaIdx > 0)
                fullNameOnly = typeName.Substring(0, commaIdx).Trim();

            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                Type found = assemblies[i].GetType(fullNameOnly, throwOnError: false);
                if (found != null)
                    return found;
            }

            return null;
        }

        public object ReadObject()
        {
            byte tag = m_Reader.ReadByte();
            switch (tag)
            {
                case Serializer.TagNull: return null;
                case Serializer.TagBool: return m_Reader.ReadBoolean();
                case Serializer.TagByte: return m_Reader.ReadByte();
                case Serializer.TagSByte: return m_Reader.ReadSByte();
                case Serializer.TagChar: return m_Reader.ReadChar();
                case Serializer.TagInt16: return m_Reader.ReadInt16();
                case Serializer.TagUInt16: return m_Reader.ReadUInt16();
                case Serializer.TagInt32: return m_Reader.ReadInt32();
                case Serializer.TagUInt32: return m_Reader.ReadUInt32();
                case Serializer.TagInt64: return m_Reader.ReadInt64();
                case Serializer.TagUInt64: return m_Reader.ReadUInt64();
                case Serializer.TagSingle: return m_Reader.ReadSingle();
                case Serializer.TagDouble: return m_Reader.ReadDouble();
                case Serializer.TagString: return m_Reader.ReadString();
                case Serializer.TagHash128: return Hash128.Parse(m_Reader.ReadString());
                case Serializer.TagGuid: return new GUID(m_Reader.ReadString());
                case Serializer.TagCacheEntry: return ReadCacheEntry();
                case Serializer.TagCachedInfo:
                    return new CachedInfo
                    {
                        Asset = ReadCacheEntry(),
                        Dependencies = (CacheEntry[])ReadObject(),
                        Data = (object[])ReadObject()
                    };
                case Serializer.TagObjectIdentifier:
                {
                    string guidStr = m_Reader.ReadString();
                    long localId = m_Reader.ReadInt64();
                    FileType fileType = (FileType)m_Reader.ReadInt32();
                    bool hasFilePath = m_Reader.ReadBoolean();
                    string filePath = m_Reader.ReadString();
                    return CreateObjectIdentifier(new GUID(guidStr), localId, fileType, hasFilePath ? filePath : null);
                }
                case Serializer.TagType:
                    return ResolveType(m_Reader.ReadString());
                case Serializer.TagEnum:
                {
                    Type enumType = ResolveType(m_Reader.ReadString());
                    long raw = m_Reader.ReadInt64();
                    if (enumType == null)
                        return raw;
                    return Enum.GetUnderlyingType(enumType) == typeof(ulong)
                        ? Enum.ToObject(enumType, unchecked((ulong)raw))
                        : Enum.ToObject(enumType, raw);
                }
                case Serializer.TagArray:
                {
                    Type elemType = ResolveType(m_Reader.ReadString()) ?? typeof(object);
                    int len = m_Reader.ReadInt32();
                    Array arr = Array.CreateInstance(elemType, len);
                    for (int i = 0; i < len; i++)
                        arr.SetValue(ReadObject(), i);
                    return arr;
                }
                case Serializer.TagGenericObject:
                {
                    Type type = ResolveType(m_Reader.ReadString());
                    int fieldCount = m_Reader.ReadInt32();
                    object instance = type != null ? RuntimeHelpers.GetUninitializedObject(type) : null;
                    for (int i = 0; i < fieldCount; i++)
                    {
                        string declaringTypeName = m_Reader.ReadString();
                        string name = m_Reader.ReadString();
                        object fieldVal = ReadObject();
                        if (instance != null)
                        {
                            Type declType = ResolveType(declaringTypeName) ?? type;
                            FieldInfo f = FindField(declType, type, name);
                            f?.SetValue(instance, fieldVal);
                        }
                    }
                    return instance;
                }
                default:
                    throw new InvalidDataException($"Unknown USerialize type tag: {tag}");
            }
        }

        private static FieldInfo FindField(Type declaringType, Type instanceType, string name)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            if (declaringType != null)
            {
                var f = declaringType.GetField(name, flags);
                if (f != null)
                    return f;
            }

            Type cur = instanceType;
            while (cur != null && cur != typeof(object))
            {
                var f = cur.GetField(name, flags);
                if (f != null)
                    return f;
                cur = cur.BaseType;
            }
            return null;
        }

        private CacheEntry ReadCacheEntry()
        {
            var entryType = (CacheEntry.EntryType)m_Reader.ReadInt32();
            var guid = new GUID(m_Reader.ReadString());
            string fileVal = m_Reader.ReadString();
            bool hasFile = m_Reader.ReadBoolean();
            string scriptTypeVal = m_Reader.ReadString();
            bool hasScriptType = m_Reader.ReadBoolean();
            int version = m_Reader.ReadInt32();
            var hash = Hash128.Parse(m_Reader.ReadString());
            return new CacheEntry(entryType, guid, hasFile ? fileVal : null, hasScriptType ? scriptTypeVal : null, version, hash);
        }

        private static ObjectIdentifier CreateObjectIdentifier(GUID guid, long localId, FileType fileType, string filePath)
        {
            object boxed = default(ObjectIdentifier);
            Type t = typeof(ObjectIdentifier);
            t.GetField("m_GUID", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(boxed, guid);
            t.GetField("m_LocalIdentifierInFile", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(boxed, localId);
            t.GetField("m_FileType", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(boxed, fileType);
            t.GetField("m_FilePath", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(boxed, filePath);
            return (ObjectIdentifier)boxed;
        }
    }
}
