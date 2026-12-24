using System;
using UnityEditor.Build.Content;
using UnityEditor.Build.Pipeline.Interfaces;

namespace UnityEditor.Build.Pipeline.Utilities
{
    public class ContentFileIdentifiers : PrefabPackedIdentifiers, IDeterministicIdentifiers
    {
        public ContentFileIdentifiers()
        {
        }

        public override long SerializationIndexFromObjectIdentifier(ObjectIdentifier objectID)
        {
            if (objectID.filePath == null)
                throw new NullReferenceException("ObjectIdentifier.filePath cannot be null.");

            RawHash hash = HashingMethods.Calculate(
                objectID.guid,
                objectID.fileType,
                objectID.filePath,
                objectID.localIdentifierInFile);
            byte[] bytes = hash.ToBytes();
            return BitConverter.ToInt64(bytes, 0);
        }
    }
}
