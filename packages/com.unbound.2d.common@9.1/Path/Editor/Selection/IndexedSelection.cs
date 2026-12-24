using System;

namespace UnityEditor.U2D.Common.Path
{
    [Serializable]
    internal class IndexedSelection : SerializableSelection<int>
    {
        protected override int GetInvalidElement()
        {
            return -1;
        }
    }
}
