using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Xml;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Audio;

namespace UnityEditor.Build.Pipeline.Utilities
{
    public class LinkXmlGenerator
    {
        private readonly Dictionary<Type, Type> m_TypeConversion = new Dictionary<Type, Type>();
        private readonly Dictionary<string, HashSet<string>> m_TypesByAssembly = new Dictionary<string, HashSet<string>>();
        private readonly HashSet<string> m_FullAssemblies = new HashSet<string>();

        [Obsolete]
        protected Dictionary<string, HashSet<string>> serializedClassesPerAssembly = new Dictionary<string, HashSet<string>>();

        public LinkXmlGenerator()
        {
        }

        public static KeyValuePair<Type, Type>[] GetEditorTypeConversions()
        {
            var list = new List<KeyValuePair<Type, Type>>(4)
            {
                new KeyValuePair<Type, Type>(typeof(AnimatorController), typeof(RuntimeAnimatorController)),
                new KeyValuePair<Type, Type>(typeof(MonoScript), typeof(UnityEngine.Object))
            };

            Assembly editorAsm = typeof(UnityEditor.Editor).Assembly;
            Type mixerController = editorAsm.GetType("UnityEditor.Audio.AudioMixerController");
            if (mixerController != null)
                list.Add(new KeyValuePair<Type, Type>(mixerController, typeof(AudioMixer)));

            Type mixerGroupController = editorAsm.GetType("UnityEditor.Audio.AudioMixerGroupController");
            if (mixerGroupController != null)
                list.Add(new KeyValuePair<Type, Type>(mixerGroupController, typeof(AudioMixerGroup)));

            return list.ToArray();
        }

        public static LinkXmlGenerator CreateDefault()
        {
            var gen = new LinkXmlGenerator();
            var defaults = GetEditorTypeConversions();
            for (int i = 0; i < defaults.Length; i++)
                gen.SetTypeConversion(defaults[i].Key, defaults[i].Value);
            return gen;
        }

        public void SetTypeConversion(Type a, Type b)
        {
            if (a == null || b == null)
                return;
            m_TypeConversion[a] = b;
        }

        public void AddTypes(IEnumerable<Type> types)
        {
            if (types == null)
                return;

            foreach (var type in types)
            {
                if (type == null)
                    continue;
                AddSingleType(type);
            }
        }

        public void AddTypes(params Type[] types)
        {
            AddTypes((IEnumerable<Type>)types);
        }

        public void AddAssemblies(IEnumerable<Assembly> assemblies)
        {
            if (assemblies == null)
                return;

            foreach (var asm in assemblies)
            {
                if (asm == null)
                    continue;
                string name = asm.GetName().Name;
                if (!string.IsNullOrEmpty(name))
                    m_FullAssemblies.Add(name);
            }
        }

        public void AddAssemblies(params Assembly[] assemblies)
        {
            AddAssemblies((IEnumerable<Assembly>)assemblies);
        }

        public void AddSerializedClass(IEnumerable<string> serializedRefTypes)
        {
            if (serializedRefTypes == null)
                return;

#pragma warning disable CS0612
            foreach (var entry in serializedRefTypes)
            {
                if (string.IsNullOrEmpty(entry))
                    continue;

                int sep = entry.IndexOf(':');
                if (sep <= 0 || sep >= entry.Length - 1)
                    continue;

                string asmName = entry.Substring(0, sep).Trim();
                string typeName = entry.Substring(sep + 1).Trim();
                if (string.IsNullOrEmpty(asmName) || string.IsNullOrEmpty(typeName))
                    continue;

                if (!serializedClassesPerAssembly.TryGetValue(asmName, out var set))
                {
                    set = new HashSet<string>();
                    serializedClassesPerAssembly[asmName] = set;
                }
                set.Add(typeName);
            }
#pragma warning restore CS0612
        }

        public void Save(string path)
        {
            if (string.IsNullOrEmpty(path))
                throw new ArgumentException("Path cannot be null or empty.", nameof(path));

            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            var allAssemblies = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var a in m_FullAssemblies)
                allAssemblies.Add(a);
            foreach (var a in m_TypesByAssembly.Keys)
                allAssemblies.Add(a);
#pragma warning disable CS0612
            foreach (var a in serializedClassesPerAssembly.Keys)
                allAssemblies.Add(a);
#pragma warning restore CS0612

            var settings = new XmlWriterSettings
            {
                Indent = true,
                OmitXmlDeclaration = true,
                NewLineChars = "\n"
            };

            using (var writer = XmlWriter.Create(path, settings))
            {
                writer.WriteStartElement("linker");
                foreach (var asmName in allAssemblies)
                {
                    writer.WriteStartElement("assembly");
                    writer.WriteAttributeString("fullname", asmName);
                    if (m_FullAssemblies.Contains(asmName))
                        writer.WriteAttributeString("preserve", "all");

                    if (m_TypesByAssembly.TryGetValue(asmName, out var types))
                    {
                        var sorted = new List<string>(types);
                        sorted.Sort(StringComparer.Ordinal);
                        for (int i = 0; i < sorted.Count; i++)
                        {
                            writer.WriteStartElement("type");
                            writer.WriteAttributeString("fullname", sorted[i]);
                            writer.WriteAttributeString("preserve", "all");
                            writer.WriteEndElement();
                        }
                    }

#pragma warning disable CS0612
                    if (serializedClassesPerAssembly.TryGetValue(asmName, out var serTypes))
                    {
                        var sorted = new List<string>(serTypes);
                        sorted.Sort(StringComparer.Ordinal);
                        for (int i = 0; i < sorted.Count; i++)
                        {
                            writer.WriteStartElement("type");
                            writer.WriteAttributeString("fullname", sorted[i]);
                            writer.WriteAttributeString("preserve", "nothing");
                            writer.WriteAttributeString("serialized", "true");
                            writer.WriteEndElement();
                        }
                    }
#pragma warning restore CS0612

                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
        }

        private void AddSingleType(Type type)
        {
            if (m_TypeConversion.TryGetValue(type, out var converted))
                type = converted;

            if (type.IsGenericType && !type.IsGenericTypeDefinition)
            {
                var args = type.GetGenericArguments();
                for (int i = 0; i < args.Length; i++)
                    AddSingleType(args[i]);
                type = type.GetGenericTypeDefinition();
            }

            if (type.IsArray || type.IsByRef || type.IsPointer)
            {
                Type elem = type.GetElementType();
                if (elem != null)
                    AddSingleType(elem);
                return;
            }

            string asmName = type.Assembly.GetName().Name;
            string fullName = type.FullName;
            if (string.IsNullOrEmpty(asmName) || string.IsNullOrEmpty(fullName))
                return;

            if (!m_TypesByAssembly.TryGetValue(asmName, out var set))
            {
                set = new HashSet<string>();
                m_TypesByAssembly[asmName] = set;
            }
            set.Add(fullName);
        }
    }
}
