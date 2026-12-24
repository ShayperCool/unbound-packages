using UnityEditor.Build.Content;
using UnityEditor.Build.Pipeline.Interfaces;
using UnityEditor.Build.Pipeline.Utilities;

namespace UnityEditor.Build.Pipeline
{
    public class LinearPackedIdentifiers : IDeterministicIdentifiers
    {
        public long Index { get; set; }

        public LinearPackedIdentifiers(long index)
        {
            Index = index;
        }

        public virtual string GenerateInternalFileName(string name)
        {
            return "CAB-" + HashingMethods.Calculate(name);
        }

        public virtual long SerializationIndexFromObjectIdentifier(ObjectIdentifier objectID)
        {
            return Index++;
        }
    }
}
