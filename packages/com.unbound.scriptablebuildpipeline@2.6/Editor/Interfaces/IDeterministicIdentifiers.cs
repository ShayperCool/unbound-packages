using UnityEditor.Build.Content;

namespace UnityEditor.Build.Pipeline.Interfaces
{
    public interface IDeterministicIdentifiers : IContextObject
    {
        string GenerateInternalFileName(string name);
        long SerializationIndexFromObjectIdentifier(ObjectIdentifier objectID);
    }
}
