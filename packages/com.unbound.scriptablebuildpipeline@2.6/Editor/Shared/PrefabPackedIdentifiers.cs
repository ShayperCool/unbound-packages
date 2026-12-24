using System;
using UnityEditor.Build.Content;
using UnityEditor.Build.Pipeline.Interfaces;
using UnityEditor.Build.Pipeline.Utilities;

namespace UnityEditor.Build.Pipeline
{
    public class PrefabPackedIdentifiers : IDeterministicIdentifiers
    {
        public virtual string GenerateInternalFileName(string name)
        {
            return "CAB-" + HashingMethods.Calculate(name);
        }

        public virtual long SerializationIndexFromObjectIdentifier(ObjectIdentifier objectID)
        {
            if (objectID.filePath == null)
                throw new NullReferenceException("ObjectIdentifier.filePath cannot be null.");

            RawHash hash = HashingMethods.Calculate(
                objectID.guid,
                objectID.fileType,
                objectID.filePath,
                objectID.localIdentifierInFile,
                ScriptableBuildPipeline.fileIDHashSeed);
            byte[] bytes = hash.ToBytes();
            return BitConverter.ToInt64(bytes, 0);
        }
    }
}
