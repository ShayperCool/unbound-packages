using System;
using UnityEngine;

namespace Unity.Services.Core.Configuration
{
    [Serializable]
    internal struct SerializableProjectConfiguration
    {
        [SerializeField]
        internal string[] Keys;

        [SerializeField]
        internal ConfigurationEntry[] Values;

        public static SerializableProjectConfiguration Empty => new SerializableProjectConfiguration
        {
            Keys = Array.Empty<string>(),
            Values = Array.Empty<ConfigurationEntry>()
        };
    }
}
