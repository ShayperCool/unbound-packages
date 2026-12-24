using System;
using System.IO;

namespace UnityEditor.Build.Pipeline.Utilities.USerialize
{
    internal static class USerialize
    {
        public static void Serialize(Stream stream, object obj)
        {
            var serializer = new Serializer(stream);
            serializer.WriteObject(obj);
        }

        public static T Deserialize<T>(Stream stream)
        {
            var deserializer = new DeSerializer(stream);
            return (T)deserializer.ReadObject();
        }
    }
}
